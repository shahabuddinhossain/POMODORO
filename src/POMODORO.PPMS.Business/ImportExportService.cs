using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Handles authenticated encrypted export/import (AES-256-CBC + HMAC-SHA256),
    /// payload integrity validation, conflict detection (Abort / Skip / Merge),
    /// idempotent transaction deduplication, and ImportExportHistory / AuditLog tracking.
    /// Never logs or persists master passwords or encryption keys.
    /// </summary>
    public class ImportExportService
    {
        private const int EncryptionIterations = 100000;
        private const int CurrentSchemaVersion = 4;

        private readonly string _connectionString;
        private readonly EncryptionManager _encryption;
        private readonly string _dataFolder;

        public ImportExportService(string connectionString, string dataFolder)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            if (string.IsNullOrEmpty(dataFolder))
                throw new ArgumentException("Data folder is required.", "dataFolder");

            _connectionString = connectionString;
            _dataFolder = dataFolder;
            _encryption = new EncryptionManager();
        }

        public bool ExportDatabase(string outputFilePath, string masterPassword)
        {
            return ExportDatabase(outputFilePath, masterPassword, null);
        }

        public bool ExportDatabase(string outputFilePath, string masterPassword, int? userId)
        {
            ValidateFilePathAndPassword(outputFilePath, masterPassword);

            string dbPath = Path.Combine(_dataFolder, "local_user.db");
            if (!File.Exists(dbPath))
                throw new FileNotFoundException("Local database file was not found.", dbPath);

            byte[] dbBytes = File.ReadAllBytes(dbPath);
            if (!HasSqliteHeader(dbBytes))
                throw new InvalidDataException("Local database does not have a valid SQLite header.");

            string packageId = Guid.NewGuid().ToString("N");
            string sha256 = ComputeSha256Hex(dbBytes);
            string payload = string.Format("BACKUP|{0}|{1}|{2}", packageId, sha256, Convert.ToBase64String(dbBytes));

            byte[] encrypted = _encryption.Encrypt(payload, masterPassword, EncryptionIterations);
            EnsureParentDirectory(outputFilePath);
            File.WriteAllBytes(outputFilePath, encrypted);

            RecordBackupAndHistory(outputFilePath, packageId, dbBytes.LongLength, sha256, userId);
            return true;
        }

        public bool ImportDatabase(string inputFilePath, string masterPassword)
        {
            return ImportDatabase(inputFilePath, masterPassword, null);
        }

        public bool ImportDatabase(string inputFilePath, string masterPassword, int? userId)
        {
            if (string.IsNullOrEmpty(inputFilePath) || !File.Exists(inputFilePath))
                throw new FileNotFoundException("Encrypted backup file was not found.", inputFilePath);
            if (string.IsNullOrEmpty(masterPassword))
                throw new ArgumentException("Master password is required.", "masterPassword");

            byte[] encrypted = File.ReadAllBytes(inputFilePath);
            string decrypted = _encryption.Decrypt(encrypted, masterPassword, EncryptionIterations);

            string[] parts = decrypted.Split('|');
            if (parts.Length != 4 || parts[0] != "BACKUP")
                throw new InvalidDataException("Decrypted file is not a valid database backup package.");

            string packageId = parts[1];
            string expectedSha = parts[2];
            byte[] dbBytes = Convert.FromBase64String(parts[3]);

            if (!HasSqliteHeader(dbBytes))
                throw new InvalidDataException("Backup payload is not a valid SQLite 3 database.");

            string actualSha = ComputeSha256Hex(dbBytes);
            if (!string.Equals(expectedSha, actualSha, StringComparison.OrdinalIgnoreCase))
                throw new CryptographicException("Backup checksum verification failed.");

            if (!Directory.Exists(_dataFolder))
                Directory.CreateDirectory(_dataFolder);

            string dbPath = Path.Combine(_dataFolder, "local_user.db");
            if (File.Exists(dbPath))
            {
                string safetyBackup = Path.Combine(_dataFolder,
                    string.Format("local_user.pre_restore_{0}.db", DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")));
                File.Copy(dbPath, safetyBackup, true);
            }

            File.WriteAllBytes(dbPath, dbBytes);
            RecordHistoryAndAudit("Import", Path.GetFileName(inputFilePath), userId, 1, "Success", packageId, "FullRestore");
            return true;
        }

        public string ExportAdminPackage(string outputFilePath, string masterPassword, int? userId)
        {
            return ExportAdminPackage(outputFilePath, masterPassword, new AdminExportOptions(), userId);
        }

        public string ExportAdminPackage(string outputFilePath, string masterPassword, AdminExportOptions options, int? userId)
        {
            ValidateFilePathAndPassword(outputFilePath, masterPassword);
            AdminExportOptions effectiveOptions = options ?? new AdminExportOptions();

            ExchangePackage pkg = BuildAdminPackage(effectiveOptions);
            string xml = SerializePackage(pkg);
            byte[] encrypted = _encryption.Encrypt(xml, masterPassword, EncryptionIterations);

            EnsureParentDirectory(outputFilePath);
            File.WriteAllBytes(outputFilePath, encrypted);

            int itemCount = pkg.AdminAccounts.Count + pkg.Configurations.Count + pkg.Holidays.Count
                + pkg.WeekdaySchedules.Count + pkg.Templates.Count + pkg.RewardAdjustments.Count;
            RecordHistoryAndAudit("Export", Path.GetFileName(outputFilePath), userId, itemCount, "Success", pkg.PackageId, "AdminPackage");
            return pkg.PackageId;
        }

        public string ExportEmployeePackage(string outputFilePath, string masterPassword, int employeeId, int? userId)
        {
            ValidateFilePathAndPassword(outputFilePath, masterPassword);
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");

            ExchangePackage pkg = BuildEmployeePackage(employeeId);
            string xml = SerializePackage(pkg);
            byte[] encrypted = _encryption.Encrypt(xml, masterPassword, EncryptionIterations);

            EnsureParentDirectory(outputFilePath);
            File.WriteAllBytes(outputFilePath, encrypted);

            int itemCount = pkg.TaskCompletions.Count + pkg.PointLedgerEntries.Count
                + pkg.Achievements.Count + pkg.DailyPerformances.Count;
            RecordHistoryAndAudit("Export", Path.GetFileName(outputFilePath), userId, itemCount, "Success", pkg.PackageId, "EmployeePackage");
            return pkg.PackageId;
        }

        public bool ExportAdminData(string outputFilePath, string masterPassword)
        {
            ExportAdminPackage(outputFilePath, masterPassword, null);
            return true;
        }

        public int RecordRewardAdjustment(int employeeId, int points, string reason, int adjustedByUserId)
        {
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");
            if (points == 0)
                throw new ArgumentException("Reward points adjustment cannot be zero.", "points");
            if (string.IsNullOrEmpty(reason) || string.IsNullOrEmpty(reason.Trim()))
                throw new ArgumentException("Reason is required for reward point adjustments.", "reason");

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    long adjId;
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO RewardPointAdjustments (EmployeeId, Points, Reason, AdjustedByUserId, CreatedAt)
                        VALUES (@empId, @pts, @reason, @userId, @now)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            empId = employeeId,
                            pts = points,
                            reason = reason.Trim(),
                            userId = adjustedByUserId,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        adjId = cmd.LastInsertRowId();
                    }

                    ExecuteNonQuery(connection, @"
                        INSERT INTO PointLedger (EmployeeId, PointType, Points, Reason, ReferenceId, ReferenceType, CreatedAt)
                        VALUES (@empId, 'Reward', @pts, @reason, @refId, 'RewardAdjustment', @now)",
                        new
                        {
                            empId = employeeId,
                            pts = points,
                            reason = reason.Trim(),
                            refId = (int)adjId,
                            now = now
                        });

                    ExecuteNonQuery(connection, @"
                        INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                        VALUES (@userId, 'REWARD_ADJUSTMENT', 'RewardPointAdjustments', '', @newValues, @machine)",
                        new
                        {
                            userId = adjustedByUserId,
                            newValues = string.Format("EmployeeId={0};Points={1};Reason={2}", employeeId, points, reason.Trim()),
                            machine = Environment.MachineName
                        });

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return (int)adjId;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public ImportPreviewResult InspectImportPackage(string inputFilePath, string masterPassword)
        {
            ExchangePackage pkg = DecryptAndValidatePackage(inputFilePath, masterPassword);
            var preview = new ImportPreviewResult();
            preview.PackageId = pkg.PackageId;
            preview.PackageType = pkg.PackageType;
            preview.SourceLabel = pkg.SourceLabel;
            preview.ExportedAt = pkg.ExportedAt;
            preview.SchemaVersion = pkg.SchemaVersion;

            foreach (ExchangeAdminAccountItem adm in pkg.AdminAccounts)
            {
                preview.TotalIncomingItems++;
                dynamic existing = DbHelper.QueryFirstOrDefault(_connectionString,
                    "SELECT PasswordHash FROM Users WHERE Username = @u COLLATE NOCASE AND IsDeleted = 0 LIMIT 1",
                    new { u = adm.Username });
                if (existing == null)
                    preview.NewRecordsCount++;
                else if (!string.Equals(Convert.ToString(existing.PasswordHash), adm.PasswordHash ?? string.Empty, StringComparison.Ordinal))
                    preview.Conflicts.Add(CreateConflict("AdminAccount", adm.Username, "Existing password hash", "Incoming password hash"));
            }

            foreach (ExchangeConfigItem cfg in pkg.Configurations)
            {
                preview.TotalIncomingItems++;
                dynamic existing = DbHelper.QueryFirstOrDefault(_connectionString,
                    "SELECT Value FROM Configuration WHERE Key = @key AND IsDeleted = 0 LIMIT 1",
                    new { key = cfg.Key });

                if (existing == null)
                    preview.NewRecordsCount++;
                else if (!string.Equals(Convert.ToString(existing.Value), cfg.Value ?? string.Empty, StringComparison.Ordinal))
                    preview.Conflicts.Add(CreateConflict("Configuration", cfg.Key, Convert.ToString(existing.Value), cfg.Value));
            }

            foreach (ExchangeHolidayItem h in pkg.Holidays)
            {
                preview.TotalIncomingItems++;
                dynamic existing = DbHelper.QueryFirstOrDefault(_connectionString,
                    "SELECT Title, IsHalfDay, IsClosed FROM Holidays WHERE HolidayDate = @d LIMIT 1",
                    new { d = h.HolidayDate });

                if (existing == null)
                {
                    preview.NewRecordsCount++;
                }
                else
                {
                    bool same = string.Equals(Convert.ToString(existing.Title), h.Title ?? string.Empty, StringComparison.Ordinal)
                        && (Convert.ToInt32(existing.IsHalfDay) == 1) == h.IsHalfDay
                        && (Convert.ToInt32(existing.IsClosed) == 1) == h.IsClosed;

                    if (!same)
                    {
                        preview.Conflicts.Add(CreateConflict("Holiday", h.HolidayDate,
                            Convert.ToString(existing.Title), h.Title));
                    }
                }
            }

            foreach (ExchangeWeekdayScheduleItem sched in pkg.WeekdaySchedules)
            {
                preview.TotalIncomingItems++;
                dynamic existing = DbHelper.QueryFirstOrDefault(_connectionString,
                    "SELECT DailyTaskTargetMinutes, IsWorkingDay FROM WeekdaySchedules WHERE DayOfWeek = @dow AND IsDeleted = 0 LIMIT 1",
                    new { dow = sched.DayOfWeek });

                if (existing == null)
                {
                    preview.NewRecordsCount++;
                }
                else
                {
                    bool sameDay = Convert.ToInt32(existing.DailyTaskTargetMinutes) == sched.DailyTaskTargetMinutes
                        && (Convert.ToInt32(existing.IsWorkingDay) == 1) == sched.IsWorkingDay;
                    if (!sameDay)
                    {
                        preview.Conflicts.Add(CreateConflict("WeekdaySchedule", WeekdayScheduleService.GetDayName(sched.DayOfWeek),
                            string.Format("Target={0}m", existing.DailyTaskTargetMinutes),
                            string.Format("Target={0}m", sched.DailyTaskTargetMinutes)));
                    }
                }
            }

            foreach (ExchangeTemplateItem tpl in pkg.Templates)
            {
                preview.TotalIncomingItems++;
                dynamic existing = DbHelper.QueryFirstOrDefault(_connectionString,
                    "SELECT Id, COALESCE(Description, '') as Description FROM StandardTemplates WHERE TemplateName = @name COLLATE NOCASE AND IsDeleted = 0 LIMIT 1",
                    new { name = tpl.TemplateName });

                if (existing == null)
                {
                    preview.NewRecordsCount++;
                }
                else
                {
                    long existingSubCount = DbHelper.ExecuteScalarLong(_connectionString,
                        "SELECT COUNT(*) FROM StandardSubTasks WHERE TemplateId = @id AND IsDeleted = 0",
                        new { id = Convert.ToInt32(existing.Id) });

                    if ((int)existingSubCount != tpl.SubTasks.Count ||
                        !string.Equals(Convert.ToString(existing.Description), tpl.Description ?? string.Empty, StringComparison.Ordinal))
                    {
                        preview.Conflicts.Add(CreateConflict("StandardTemplate", tpl.TemplateName,
                            string.Format("{0} sub-tasks", existingSubCount),
                            string.Format("{0} sub-tasks", tpl.SubTasks.Count)));
                    }
                }
            }

            foreach (ExchangeRewardAdjustmentItem adj in pkg.RewardAdjustments)
            {
                preview.TotalIncomingItems++;
                if (IsTransactionImported(adj.ExternalTransactionId))
                    preview.DuplicateTransactionsSkipped++;
                else
                    preview.NewRecordsCount++;
            }

            foreach (ExchangeTaskCompletionItem tc in pkg.TaskCompletions)
            {
                preview.TotalIncomingItems++;
                if (IsTransactionImported(tc.ExternalTransactionId))
                {
                    preview.DuplicateTransactionsSkipped++;
                    continue;
                }

                if (!tc.IsRework && !string.IsNullOrEmpty(tc.FileReferenceNumber))
                {
                    long dupStandard = DbHelper.ExecuteScalarLong(_connectionString, @"
                        SELECT COUNT(*)
                        FROM Tasks t
                        INNER JOIN TaskCompletions c ON c.TaskId = t.Id
                        INNER JOIN Employees e ON t.AssignedToEmployeeId = e.Id
                        INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                        WHERE e.EmployeeCode = @code
                          AND tt.Name = @typeName
                          AND t.IsRework = 0
                          AND c.IsRework = 0
                          AND t.IsDeleted = 0
                          AND LOWER(TRIM(t.FileReferenceNumber)) = LOWER(TRIM(@fileRef))",
                        new { code = tc.EmployeeCode, typeName = tc.TaskTypeName, fileRef = tc.FileReferenceNumber });

                    if (dupStandard > 0)
                    {
                        preview.Conflicts.Add(CreateConflict("TaskCompletion", tc.FileReferenceNumber + " / " + tc.TaskTypeName,
                            "Already completed", string.Format("Incoming {0} ({1} pts)", tc.CompletedAt, tc.PointsEarned)));
                        continue;
                    }
                }

                preview.NewRecordsCount++;
            }

            foreach (ExchangePointLedgerItem pl in pkg.PointLedgerEntries)
            {
                preview.TotalIncomingItems++;
                if (IsTransactionImported(pl.ExternalTransactionId))
                    preview.DuplicateTransactionsSkipped++;
                else
                    preview.NewRecordsCount++;
            }

            foreach (ExchangeAchievementItem ach in pkg.Achievements)
            {
                preview.TotalIncomingItems++;
                if (IsTransactionImported(ach.ExternalTransactionId))
                    preview.DuplicateTransactionsSkipped++;
                else
                    preview.NewRecordsCount++;
            }

            foreach (ExchangeDailyPerformanceItem dp in pkg.DailyPerformances)
            {
                preview.TotalIncomingItems++;
                if (IsTransactionImported(dp.ExternalTransactionId))
                    preview.DuplicateTransactionsSkipped++;
                else
                    preview.NewRecordsCount++;
            }

            return preview;
        }

        public ImportExecutionResult ExecuteImportPackage(
            string inputFilePath,
            string masterPassword,
            ImportConflictResolution resolution,
            int? userId)
        {
            ExchangePackage pkg = DecryptAndValidatePackage(inputFilePath, masterPassword);
            ImportPreviewResult preview = InspectImportPackage(inputFilePath, masterPassword);

            var result = new ImportExecutionResult();
            string fileName = Path.GetFileName(inputFilePath);

            if (resolution == ImportConflictResolution.Abort && preview.Conflicts.Count > 0)
            {
                result.Status = "Aborted";
                result.DuplicatesSkipped = preview.DuplicateTransactionsSkipped;
                result.ConflictsSkipped = preview.Conflicts.Count;
                result.Message = string.Format("Import aborted: {0} conflict(s) detected and no changes were written.", preview.Conflicts.Count);
                RecordHistoryAndAudit("Import", fileName, userId, 0, "Aborted", pkg.PackageId, "Abort");
                return result;
            }

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    ApplyAdminAccounts(connection, pkg.AdminAccounts, resolution, now, result);
                    ApplyConfigurations(connection, pkg.Configurations, resolution, now, result);
                    ApplyHolidays(connection, pkg.Holidays, resolution, now, result);
                    ApplyWeekdaySchedules(connection, pkg.WeekdaySchedules, resolution, now, result);
                    ApplyTemplates(connection, pkg.Templates, resolution, userId, now, result);
                    ApplyRewardAdjustments(connection, pkg.RewardAdjustments, pkg.PackageId, now, result);
                    ApplyTaskCompletions(connection, pkg.TaskCompletions, pkg.PackageId, now, result);
                    ApplyPointLedgerEntries(connection, pkg.PointLedgerEntries, pkg.PackageId, now, result);
                    ApplyAchievements(connection, pkg.Achievements, pkg.PackageId, now, result);
                    ApplyDailyPerformances(connection, pkg.DailyPerformances, pkg.PackageId, resolution, now, result);

                    int? resolvedUserId = ResolveAuditUserId(connection, userId);
                    if (resolvedUserId.HasValue)
                    {
                        ExecuteNonQuery(connection, @"
                            INSERT INTO ImportExportHistory (ActionType, FileName, UserId, RecordsAffected, Status, PackageId, ConflictPolicy, CreatedAt)
                            VALUES ('Import', @fileName, @userId, @records, 'Success', @pkgId, @policy, @now)",
                            new
                            {
                                fileName = fileName,
                                userId = resolvedUserId.Value,
                                records = result.RecordsApplied,
                                pkgId = pkg.PackageId,
                                policy = resolution.ToString(),
                                now = now
                            });
                    }

                    ExecuteNonQuery(connection, @"
                        INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                        VALUES (@userId, 'IMPORT_PACKAGE', 'ImportExportHistory', '', @newValues, @machine)",
                        new
                        {
                            userId = resolvedUserId,
                            newValues = string.Format("File={0};PackageId={1};Policy={2};Applied={3};DupsSkipped={4}",
                                fileName, pkg.PackageId, resolution, result.RecordsApplied, result.DuplicatesSkipped),
                            machine = Environment.MachineName
                        });

                    ExecuteNonQuery(connection, "COMMIT", null);
                    result.Status = "Success";
                    result.Message = string.Format(
                        "Import complete: {0} applied, {1} duplicate tx skipped, {2} conflicts skipped, {3} conflicts merged.",
                        result.RecordsApplied, result.DuplicatesSkipped, result.ConflictsSkipped, result.ConflictsMerged);
                    return result;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public List<dynamic> GetImportExportHistory(int limit)
        {
            return DbHelper.Query(_connectionString, @"
                SELECT h.Id, h.ActionType, h.FileName, COALESCE(u.Username, '-') as Username,
                       h.RecordsAffected, h.Status, COALESCE(h.ConflictPolicy, '') as ConflictPolicy, h.CreatedAt
                FROM ImportExportHistory h
                LEFT JOIN Users u ON h.UserId = u.Id
                ORDER BY h.Id DESC
                LIMIT @limit",
                new { limit = limit });
        }

        private ExchangePackage BuildAdminPackage(AdminExportOptions options)
        {
            var pkg = new ExchangePackage();
            pkg.PackageId = Guid.NewGuid().ToString("N");
            pkg.PackageType = "AdminPackage";
            pkg.SchemaVersion = CurrentSchemaVersion;
            pkg.ExportedAt = DateTime.UtcNow.ToString("o");

            object company = DbHelper.ExecuteScalar(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = 'CompanyName' AND IsDeleted = 0");
            pkg.SourceLabel = company != null ? Convert.ToString(company) : Environment.MachineName;

            if (options.IncludeAdminAuth)
            {
                List<dynamic> admins = DbHelper.Query(_connectionString, @"
                    SELECT u.Username, u.PasswordHash, u.Salt, u.IterationCount,
                           e.EmployeeCode, e.FirstName, e.LastName,
                           COALESCE(e.Designation, '') as Designation,
                           COALESCE(e.Email, '') as Email,
                           COALESCE(e.Mobile, '') as Mobile
                    FROM Users u
                    INNER JOIN Roles r ON u.RoleId = r.Id
                    INNER JOIN Employees e ON u.EmployeeId = e.Id
                    WHERE r.Name = 'Administrator' AND u.IsDeleted = 0 AND e.IsDeleted = 0");

                foreach (dynamic adm in admins)
                {
                    pkg.AdminAccounts.Add(new ExchangeAdminAccountItem
                    {
                        Username = Convert.ToString(adm.Username),
                        PasswordHash = Convert.ToString(adm.PasswordHash),
                        Salt = Convert.ToString(adm.Salt),
                        IterationCount = Convert.ToInt32(adm.IterationCount),
                        EmployeeCode = Convert.ToString(adm.EmployeeCode),
                        FirstName = Convert.ToString(adm.FirstName),
                        LastName = Convert.ToString(adm.LastName),
                        Designation = Convert.ToString(adm.Designation),
                        Email = Convert.ToString(adm.Email),
                        Mobile = Convert.ToString(adm.Mobile)
                    });
                }
            }

            if (options.IncludeConfiguration)
            {
                List<dynamic> configs = DbHelper.Query(_connectionString,
                    "SELECT Key, Value, COALESCE(Description, '') as Description FROM Configuration WHERE IsDeleted = 0 ORDER BY Key");
                foreach (dynamic c in configs)
                {
                    pkg.Configurations.Add(new ExchangeConfigItem
                    {
                        Key = Convert.ToString(c.Key),
                        Value = Convert.ToString(c.Value),
                        Description = Convert.ToString(c.Description)
                    });
                }
            }

            if (options.IncludeHolidays)
            {
                List<dynamic> holidays = DbHelper.Query(_connectionString,
                    "SELECT HolidayDate, Title, IsHalfDay, IsClosed FROM Holidays ORDER BY HolidayDate");
                foreach (dynamic h in holidays)
                {
                    pkg.Holidays.Add(new ExchangeHolidayItem
                    {
                        HolidayDate = Convert.ToString(h.HolidayDate),
                        Title = Convert.ToString(h.Title),
                        IsHalfDay = Convert.ToInt32(h.IsHalfDay) == 1,
                        IsClosed = Convert.ToInt32(h.IsClosed) == 1
                    });
                }
            }

            if (options.IncludeWeekdaySchedules)
            {
                var schedSvc = new WeekdayScheduleService(_connectionString);
                for (int dow = 0; dow <= 6; dow++)
                {
                    DayScheduleConfig day = schedSvc.GetFullDaySchedule(dow);
                    var item = new ExchangeWeekdayScheduleItem();
                    item.DayOfWeek = day.DayOfWeek;
                    item.DailyTaskTargetMinutes = day.DailyTaskTargetMinutes;
                    item.IsWorkingDay = day.IsWorkingDay;
                    foreach (ShiftBreakSlot s in day.Shifts)
                    {
                        if (s.Enabled)
                            item.Shifts.Add(new ExchangeShiftBreakItem { ShiftNumber = s.ShiftNumber, StartTime = s.StartTime, EndTime = s.EndTime });
                    }
                    foreach (ShiftBreakSlot b in day.Breaks)
                    {
                        if (b.Enabled)
                            item.Breaks.Add(new ExchangeShiftBreakItem { ShiftNumber = b.ShiftNumber, StartTime = b.StartTime, EndTime = b.EndTime });
                    }
                    pkg.WeekdaySchedules.Add(item);
                }
            }

            if (options.IncludeTemplates)
            {
                var tplSvc = new StandardTemplateService(_connectionString);
                List<dynamic> templates = tplSvc.GetAllTemplates();
                foreach (dynamic t in templates)
                {
                    StandardTemplate full = tplSvc.GetTemplateWithSubTasks(Convert.ToInt32(t.Id));
                    if (full == null)
                        continue;

                    var tplItem = new ExchangeTemplateItem();
                    tplItem.TemplateName = full.TemplateName;
                    tplItem.Description = full.Description;
                    tplItem.TaskTypeName = Convert.ToString(t.TaskTypeName);
                    foreach (StandardSubTask sub in full.SubTasks)
                    {
                        tplItem.SubTasks.Add(new ExchangeSubTaskItem
                        {
                            SubTaskName = sub.SubTaskName,
                            StandardTimeMinutes = sub.StandardTimeMinutes,
                            SortOrder = sub.SortOrder
                        });
                    }
                    pkg.Templates.Add(tplItem);
                }
            }

            if (options.IncludeRewardPoints)
            {
                List<dynamic> rewards = DbHelper.Query(_connectionString, @"
                    SELECT r.Id, r.Points, r.Reason, r.CreatedAt,
                           e.EmployeeCode, e.FirstName, e.LastName, COALESCE(e.Designation, '') as Designation
                    FROM RewardPointAdjustments r
                    INNER JOIN Employees e ON r.EmployeeId = e.Id
                    ORDER BY r.Id");
                foreach (dynamic r in rewards)
                {
                    pkg.RewardAdjustments.Add(new ExchangeRewardAdjustmentItem
                    {
                        ExternalTransactionId = string.Format("REWARD:{0}:{1}:{2}", r.EmployeeCode, r.Id, r.CreatedAt),
                        EmployeeCode = Convert.ToString(r.EmployeeCode),
                        EmployeeFirstName = Convert.ToString(r.FirstName),
                        EmployeeLastName = Convert.ToString(r.LastName),
                        Designation = Convert.ToString(r.Designation),
                        Points = Convert.ToInt32(r.Points),
                        Reason = Convert.ToString(r.Reason),
                        CreatedAt = Convert.ToString(r.CreatedAt)
                    });
                }
            }

            return pkg;
        }

        private ExchangePackage BuildEmployeePackage(int employeeId)
        {
            dynamic emp = DbHelper.QueryFirstOrDefault(_connectionString,
                "SELECT EmployeeCode, FirstName, LastName FROM Employees WHERE Id = @id AND IsDeleted = 0",
                new { id = employeeId });
            if (emp == null)
                throw new InvalidOperationException("Employee was not found.");

            var pkg = new ExchangePackage();
            pkg.PackageId = Guid.NewGuid().ToString("N");
            pkg.PackageType = "EmployeePackage";
            pkg.SchemaVersion = CurrentSchemaVersion;
            pkg.SourceLabel = string.Format("{0} {1} ({2})", emp.FirstName, emp.LastName, emp.EmployeeCode).Trim();
            pkg.ExportedAt = DateTime.UtcNow.ToString("o");

            List<dynamic> completions = DbHelper.Query(_connectionString, @"
                SELECT tc.Id, tc.CompletedAt, tc.ActualTimeMinutes, tc.PointsEarned, tc.IsRework,
                       COALESCE(t.FileReferenceNumber, '') as FileReferenceNumber,
                       COALESCE(NULLIF(t.Title, ''), tt.Name) as TaskTitle,
                       tt.Name as TaskTypeName,
                       t.StandardTimeMinutes
                FROM TaskCompletions tc
                INNER JOIN Tasks t ON tc.TaskId = t.Id
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE tc.EmployeeId = @empId AND t.IsDeleted = 0
                ORDER BY tc.Id",
                new { empId = employeeId });

            foreach (dynamic tc in completions)
            {
                pkg.TaskCompletions.Add(new ExchangeTaskCompletionItem
                {
                    ExternalTransactionId = string.Format("TASKCOMP:{0}:{1}:{2}", emp.EmployeeCode, tc.Id, tc.CompletedAt),
                    EmployeeCode = Convert.ToString(emp.EmployeeCode),
                    EmployeeFirstName = Convert.ToString(emp.FirstName),
                    EmployeeLastName = Convert.ToString(emp.LastName),
                    FileReferenceNumber = Convert.ToString(tc.FileReferenceNumber),
                    TaskTitle = Convert.ToString(tc.TaskTitle),
                    TaskTypeName = Convert.ToString(tc.TaskTypeName),
                    StandardTimeMinutes = Convert.ToInt32(tc.StandardTimeMinutes),
                    ActualTimeMinutes = Convert.ToInt32(tc.ActualTimeMinutes),
                    PointsEarned = Convert.ToInt32(tc.PointsEarned),
                    IsRework = Convert.ToInt32(tc.IsRework) == 1,
                    CompletedAt = Convert.ToString(tc.CompletedAt)
                });
            }

            List<dynamic> ledger = DbHelper.Query(_connectionString, @"
                SELECT Id, PointType, Points, COALESCE(Reason, '') as Reason, COALESCE(ReferenceType, '') as ReferenceType, CreatedAt
                FROM PointLedger
                WHERE EmployeeId = @empId
                ORDER BY Id",
                new { empId = employeeId });

            foreach (dynamic pl in ledger)
            {
                pkg.PointLedgerEntries.Add(new ExchangePointLedgerItem
                {
                    ExternalTransactionId = string.Format("LEDGER:{0}:{1}:{2}", emp.EmployeeCode, pl.Id, pl.CreatedAt),
                    EmployeeCode = Convert.ToString(emp.EmployeeCode),
                    PointType = Convert.ToString(pl.PointType),
                    Points = Convert.ToInt32(pl.Points),
                    Reason = Convert.ToString(pl.Reason),
                    ReferenceType = Convert.ToString(pl.ReferenceType),
                    CreatedAt = Convert.ToString(pl.CreatedAt)
                });
            }

            List<dynamic> achievements = DbHelper.Query(_connectionString, @"
                SELECT ah.Id, a.AchievementName, a.BadgeType, a.EarlyCompletionPercent, ah.EarnedAt
                FROM AchievementHistory ah
                INNER JOIN Achievements a ON ah.AchievementId = a.Id
                WHERE ah.EmployeeId = @empId
                ORDER BY ah.Id",
                new { empId = employeeId });

            foreach (dynamic a in achievements)
            {
                pkg.Achievements.Add(new ExchangeAchievementItem
                {
                    ExternalTransactionId = string.Format("ACH:{0}:{1}:{2}", emp.EmployeeCode, a.AchievementName, a.EarlyCompletionPercent),
                    EmployeeCode = Convert.ToString(emp.EmployeeCode),
                    AchievementName = Convert.ToString(a.AchievementName),
                    BadgeType = Convert.ToString(a.BadgeType),
                    EarlyCompletionPercent = Convert.ToInt32(a.EarlyCompletionPercent),
                    EarnedAt = Convert.ToString(a.EarnedAt)
                });
            }

            List<dynamic> dailyPerfs = DbHelper.Query(_connectionString, @"
                SELECT dps.PerformanceDate, dps.WorkHours, dps.WastedHours, dps.PerformanceScore,
                       COALESCE(ar.RankName, '') as AnimalRankName
                FROM DailyPerformanceSummary dps
                LEFT JOIN AnimalRanks ar ON dps.AnimalRankId = ar.Id
                WHERE dps.EmployeeId = @empId
                ORDER BY dps.PerformanceDate",
                new { empId = employeeId });

            foreach (dynamic dp in dailyPerfs)
            {
                pkg.DailyPerformances.Add(new ExchangeDailyPerformanceItem
                {
                    ExternalTransactionId = string.Format("DAILYPERF:{0}:{1}", emp.EmployeeCode, dp.PerformanceDate),
                    EmployeeCode = Convert.ToString(emp.EmployeeCode),
                    PerformanceDate = Convert.ToString(dp.PerformanceDate),
                    WorkHours = Convert.ToDouble(dp.WorkHours),
                    WastedHours = Convert.ToDouble(dp.WastedHours),
                    PerformanceScore = Convert.ToDouble(dp.PerformanceScore),
                    AnimalRankName = Convert.ToString(dp.AnimalRankName)
                });
            }

            return pkg;
        }

        private ExchangePackage DecryptAndValidatePackage(string inputFilePath, string masterPassword)
        {
            if (string.IsNullOrEmpty(inputFilePath) || !File.Exists(inputFilePath))
                throw new FileNotFoundException("Encrypted import file was not found.", inputFilePath);
            if (string.IsNullOrEmpty(masterPassword))
                throw new ArgumentException("Master password is required.", "masterPassword");

            byte[] encrypted = File.ReadAllBytes(inputFilePath);
            string decryptedXml = _encryption.Decrypt(encrypted, masterPassword, EncryptionIterations);

            ExchangePackage pkg = DeserializePackage(decryptedXml);
            if (pkg == null || string.IsNullOrEmpty(pkg.PackageId))
                throw new InvalidDataException("Import file payload is missing a valid package identifier.");
            if (pkg.PackageType != "AdminPackage" && pkg.PackageType != "EmployeePackage")
                throw new InvalidDataException("Unsupported exchange package type.");
            if (pkg.SchemaVersion <= 0)
                throw new InvalidDataException("Invalid package schema version.");

            return pkg;
        }

        private static string SerializePackage(ExchangePackage pkg)
        {
            var serializer = new XmlSerializer(typeof(ExchangePackage));
            using (var sw = new StringWriter())
            {
                serializer.Serialize(sw, pkg);
                return sw.ToString();
            }
        }

        private static ExchangePackage DeserializePackage(string xml)
        {
            var settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;

            var serializer = new XmlSerializer(typeof(ExchangePackage));
            using (var sr = new StringReader(xml))
            using (var reader = XmlReader.Create(sr, settings))
            {
                return serializer.Deserialize(reader) as ExchangePackage;
            }
        }

        private void ApplyAdminAccounts(SQLiteConnection connection, List<ExchangeAdminAccountItem> items, ImportConflictResolution resolution, string now, ImportExecutionResult result)
        {
            if (items.Count == 0)
                return;

            object adminRoleObj = ExecuteScalar(connection,
                "SELECT Id FROM Roles WHERE Name = 'Administrator' AND IsDeleted = 0 LIMIT 1", null);
            if (adminRoleObj == null)
                throw new InvalidOperationException("Administrator role is missing.");
            int adminRoleId = Convert.ToInt32(adminRoleObj);

            foreach (ExchangeAdminAccountItem adm in items)
            {
                if (string.IsNullOrEmpty(adm.Username) || string.IsNullOrEmpty(adm.PasswordHash))
                    continue;

                object existingUserId = ExecuteScalar(connection,
                    "SELECT Id FROM Users WHERE Username = @u COLLATE NOCASE AND IsDeleted = 0 LIMIT 1",
                    new { u = adm.Username });

                if (existingUserId == null)
                {
                    int empId = EnsureEmployeeByCode(connection, adm.EmployeeCode, adm.FirstName, adm.LastName, adm.Designation, now);
                    ExecuteNonQuery(connection, @"
                        UPDATE Employees SET Email = @email, Mobile = @mobile, UpdatedAt = @now WHERE Id = @id",
                        new { email = adm.Email ?? string.Empty, mobile = adm.Mobile ?? string.Empty, now = now, id = empId });

                    ExecuteNonQuery(connection, @"
                        INSERT INTO Users (Username, PasswordHash, Salt, IterationCount, EmployeeId, RoleId, IsLockedOut, FailedLoginAttempts, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES (@u, @hash, @salt, @iter, @empId, @roleId, 0, 0, @now, @now, 0)",
                        new
                        {
                            u = adm.Username.Trim(),
                            hash = adm.PasswordHash,
                            salt = adm.Salt ?? string.Empty,
                            iter = adm.IterationCount > 0 ? adm.IterationCount : EncryptionIterations,
                            empId = empId,
                            roleId = adminRoleId,
                            now = now
                        });
                    result.RecordsApplied++;
                }
                else
                {
                    string existingHash = Convert.ToString(ExecuteScalar(connection,
                        "SELECT PasswordHash FROM Users WHERE Id = @id", new { id = Convert.ToInt32(existingUserId) }));

                    if (!string.Equals(existingHash, adm.PasswordHash, StringComparison.Ordinal))
                    {
                        if (resolution == ImportConflictResolution.Merge)
                        {
                            ExecuteNonQuery(connection, @"
                                UPDATE Users SET PasswordHash = @hash, Salt = @salt, IterationCount = @iter, UpdatedAt = @now
                                WHERE Id = @id",
                                new
                                {
                                    hash = adm.PasswordHash,
                                    salt = adm.Salt ?? string.Empty,
                                    iter = adm.IterationCount > 0 ? adm.IterationCount : EncryptionIterations,
                                    now = now,
                                    id = Convert.ToInt32(existingUserId)
                                });
                            result.RecordsApplied++;
                            result.ConflictsMerged++;
                        }
                        else
                        {
                            result.ConflictsSkipped++;
                        }
                    }
                }
            }
        }

        private void ApplyConfigurations(SQLiteConnection connection, List<ExchangeConfigItem> items, ImportConflictResolution resolution, string now, ImportExecutionResult result)
        {
            foreach (ExchangeConfigItem cfg in items)
            {
                if (string.IsNullOrEmpty(cfg.Key))
                    continue;

                object existingVal = ExecuteScalar(connection,
                    "SELECT Value FROM Configuration WHERE Key = @key AND IsDeleted = 0 LIMIT 1",
                    new { key = cfg.Key });

                if (existingVal == null)
                {
                    ExecuteNonQuery(connection, @"
                        INSERT INTO Configuration (Key, Value, Description, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES (@key, @val, @desc, @now, @now, 0)",
                        new { key = cfg.Key, val = cfg.Value ?? string.Empty, desc = cfg.Description ?? string.Empty, now = now });
                    result.RecordsApplied++;
                }
                else if (!string.Equals(Convert.ToString(existingVal), cfg.Value ?? string.Empty, StringComparison.Ordinal))
                {
                    if (resolution == ImportConflictResolution.Merge)
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE Configuration SET Value = @val, Description = @desc, UpdatedAt = @now
                            WHERE Key = @key AND IsDeleted = 0",
                            new { val = cfg.Value ?? string.Empty, desc = cfg.Description ?? string.Empty, now = now, key = cfg.Key });
                        result.RecordsApplied++;
                        result.ConflictsMerged++;
                    }
                    else
                    {
                        result.ConflictsSkipped++;
                    }
                }
            }
        }

        private void ApplyHolidays(SQLiteConnection connection, List<ExchangeHolidayItem> items, ImportConflictResolution resolution, string now, ImportExecutionResult result)
        {
            foreach (ExchangeHolidayItem h in items)
            {
                if (string.IsNullOrEmpty(h.HolidayDate))
                    continue;

                object existingId = ExecuteScalar(connection,
                    "SELECT Id FROM Holidays WHERE HolidayDate = @d LIMIT 1",
                    new { d = h.HolidayDate });

                if (existingId == null)
                {
                    ExecuteNonQuery(connection, @"
                        INSERT INTO Holidays (HolidayDate, Title, IsHalfDay, IsClosed, CreatedAt)
                        VALUES (@d, @title, @half, @closed, @now)",
                        new
                        {
                            d = h.HolidayDate,
                            title = h.Title ?? string.Empty,
                            half = h.IsHalfDay ? 1 : 0,
                            closed = h.IsClosed ? 1 : 0,
                            now = now
                        });
                    result.RecordsApplied++;
                }
                else
                {
                    string existingTitle = Convert.ToString(ExecuteScalar(connection, "SELECT Title FROM Holidays WHERE Id = @id", new { id = Convert.ToInt32(existingId) }));
                    int existingHalf = Convert.ToInt32(ExecuteScalar(connection, "SELECT IsHalfDay FROM Holidays WHERE Id = @id", new { id = Convert.ToInt32(existingId) }));
                    int existingClosed = Convert.ToInt32(ExecuteScalar(connection, "SELECT IsClosed FROM Holidays WHERE Id = @id", new { id = Convert.ToInt32(existingId) }));

                    bool same = string.Equals(existingTitle, h.Title ?? string.Empty, StringComparison.Ordinal)
                        && (existingHalf == 1) == h.IsHalfDay
                        && (existingClosed == 1) == h.IsClosed;

                    if (!same)
                    {
                        if (resolution == ImportConflictResolution.Merge)
                        {
                            ExecuteNonQuery(connection, @"
                                UPDATE Holidays SET Title = @title, IsHalfDay = @half, IsClosed = @closed
                                WHERE Id = @id",
                                new
                                {
                                    title = h.Title ?? string.Empty,
                                    half = h.IsHalfDay ? 1 : 0,
                                    closed = h.IsClosed ? 1 : 0,
                                    id = Convert.ToInt32(existingId)
                                });
                            result.RecordsApplied++;
                            result.ConflictsMerged++;
                        }
                        else
                        {
                            result.ConflictsSkipped++;
                        }
                    }
                }
            }
        }

        private void ApplyWeekdaySchedules(SQLiteConnection connection, List<ExchangeWeekdayScheduleItem> items, ImportConflictResolution resolution, string now, ImportExecutionResult result)
        {
            foreach (ExchangeWeekdayScheduleItem sched in items)
            {
                object existingId = ExecuteScalar(connection,
                    "SELECT Id FROM WeekdaySchedules WHERE DayOfWeek = @dow AND IsDeleted = 0 LIMIT 1",
                    new { dow = sched.DayOfWeek });

                bool isNew = existingId == null;
                bool hasDiff = false;
                if (!isNew)
                {
                    int existingTarget = Convert.ToInt32(ExecuteScalar(connection, "SELECT DailyTaskTargetMinutes FROM WeekdaySchedules WHERE Id = @id", new { id = Convert.ToInt32(existingId) }));
                    int existingWorking = Convert.ToInt32(ExecuteScalar(connection, "SELECT IsWorkingDay FROM WeekdaySchedules WHERE Id = @id", new { id = Convert.ToInt32(existingId) }));
                    hasDiff = existingTarget != sched.DailyTaskTargetMinutes || (existingWorking == 1) != sched.IsWorkingDay;
                }

                if (isNew)
                {
                    ExecuteNonQuery(connection, @"
                        INSERT INTO WeekdaySchedules (DayOfWeek, DailyTaskTargetMinutes, IsWorkingDay, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES (@dow, @target, @working, @now, @now, 0)",
                        new { dow = sched.DayOfWeek, target = sched.DailyTaskTargetMinutes, working = sched.IsWorkingDay ? 1 : 0, now = now });
                    ReplaceDaySlots(connection, "ShiftConfigs", sched.DayOfWeek, sched.Shifts, now);
                    ReplaceDaySlots(connection, "BreakConfigs", sched.DayOfWeek, sched.Breaks, now);
                    result.RecordsApplied++;
                }
                else if (hasDiff)
                {
                    if (resolution == ImportConflictResolution.Merge)
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE WeekdaySchedules SET DailyTaskTargetMinutes = @target, IsWorkingDay = @working, UpdatedAt = @now
                            WHERE Id = @id",
                            new { target = sched.DailyTaskTargetMinutes, working = sched.IsWorkingDay ? 1 : 0, now = now, id = Convert.ToInt32(existingId) });
                        ReplaceDaySlots(connection, "ShiftConfigs", sched.DayOfWeek, sched.Shifts, now);
                        ReplaceDaySlots(connection, "BreakConfigs", sched.DayOfWeek, sched.Breaks, now);
                        result.RecordsApplied++;
                        result.ConflictsMerged++;
                    }
                    else
                    {
                        result.ConflictsSkipped++;
                    }
                }
            }
        }

        private static void ReplaceDaySlots(SQLiteConnection connection, string tableName, int dayOfWeek, List<ExchangeShiftBreakItem> slots, string now)
        {
            ExecuteNonQuery(connection,
                string.Format("UPDATE {0} SET IsDeleted = 1, UpdatedAt = @now WHERE DayOfWeek = @dow AND IsDeleted = 0", tableName),
                new { now = now, dow = dayOfWeek });

            foreach (ExchangeShiftBreakItem slot in slots)
            {
                ExecuteNonQuery(connection,
                    string.Format("INSERT INTO {0} (DayOfWeek, ShiftNumber, StartTime, EndTime, CreatedAt, UpdatedAt, IsDeleted) VALUES (@dow, @sn, @start, @end, @now, @now, 0)", tableName),
                    new { dow = dayOfWeek, sn = slot.ShiftNumber, start = slot.StartTime, end = slot.EndTime, now = now });
            }
        }

        private void ApplyTemplates(SQLiteConnection connection, List<ExchangeTemplateItem> items, ImportConflictResolution resolution, int? userId, string now, ImportExecutionResult result)
        {
            foreach (ExchangeTemplateItem tpl in items)
            {
                if (string.IsNullOrEmpty(tpl.TemplateName))
                    continue;

                object existingId = ExecuteScalar(connection,
                    "SELECT Id FROM StandardTemplates WHERE TemplateName = @name COLLATE NOCASE AND IsDeleted = 0 LIMIT 1",
                    new { name = tpl.TemplateName });

                int taskTypeId = ResolveTaskTypeId(connection, tpl.TaskTypeName, true);

                if (existingId == null)
                {
                    long newTplId;
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO StandardTemplates (TemplateName, Description, TaskTypeId, CreatedByUserId, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES (@name, @desc, @taskTypeId, @userId, @now, @now, 0)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            name = tpl.TemplateName,
                            desc = tpl.Description ?? string.Empty,
                            taskTypeId = taskTypeId,
                            userId = ResolveAuditUserId(connection, userId),
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        newTplId = cmd.LastInsertRowId();
                    }

                    InsertTemplateSubTasks(connection, (int)newTplId, tpl.SubTasks, now);
                    result.RecordsApplied++;
                }
                else
                {
                    int tplId = Convert.ToInt32(existingId);
                    string existingDesc = Convert.ToString(ExecuteScalar(connection, "SELECT COALESCE(Description, '') FROM StandardTemplates WHERE Id = @id", new { id = tplId }));
                    long existingSubCount = Convert.ToInt64(ExecuteScalar(connection, "SELECT COUNT(*) FROM StandardSubTasks WHERE TemplateId = @id AND IsDeleted = 0", new { id = tplId }));

                    bool same = (int)existingSubCount == tpl.SubTasks.Count
                        && string.Equals(existingDesc, tpl.Description ?? string.Empty, StringComparison.Ordinal);

                    if (!same)
                    {
                        if (resolution == ImportConflictResolution.Merge)
                        {
                            ExecuteNonQuery(connection,
                                "UPDATE StandardTemplates SET Description = @desc, TaskTypeId = @taskTypeId, UpdatedAt = @now WHERE Id = @id",
                                new { desc = tpl.Description ?? string.Empty, taskTypeId = taskTypeId, now = now, id = tplId });
                            ExecuteNonQuery(connection,
                                "UPDATE StandardSubTasks SET IsDeleted = 1, UpdatedAt = @now WHERE TemplateId = @id AND IsDeleted = 0",
                                new { now = now, id = tplId });
                            InsertTemplateSubTasks(connection, tplId, tpl.SubTasks, now);
                            result.RecordsApplied++;
                            result.ConflictsMerged++;
                        }
                        else
                        {
                            result.ConflictsSkipped++;
                        }
                    }
                }
            }
        }

        private static void InsertTemplateSubTasks(SQLiteConnection connection, int templateId, List<ExchangeSubTaskItem> subTasks, string now)
        {
            foreach (ExchangeSubTaskItem sub in subTasks)
            {
                ExecuteNonQuery(connection, @"
                    INSERT INTO StandardSubTasks (TemplateId, SubTaskName, StandardTimeMinutes, SortOrder, CreatedAt, UpdatedAt, IsDeleted)
                    VALUES (@tplId, @name, @mins, @sort, @now, @now, 0)",
                    new { tplId = templateId, name = sub.SubTaskName, mins = sub.StandardTimeMinutes, sort = sub.SortOrder, now = now });
            }
        }

        private void ApplyRewardAdjustments(SQLiteConnection connection, List<ExchangeRewardAdjustmentItem> items, string packageId, string now, ImportExecutionResult result)
        {
            foreach (ExchangeRewardAdjustmentItem adj in items)
            {
                if (IsTransactionImported(connection, adj.ExternalTransactionId))
                {
                    result.DuplicatesSkipped++;
                    continue;
                }

                int empId = EnsureEmployeeByCode(connection, adj.EmployeeCode, adj.EmployeeFirstName, adj.EmployeeLastName, adj.Designation, now);
                int? adjustedBy = ResolveAuditUserId(connection, null);
                if (!adjustedBy.HasValue)
                    throw new InvalidOperationException("At least one user account must exist before importing reward adjustments.");

                long adjId;
                using (var cmd = new SQLiteCommand(connection, @"
                    INSERT INTO RewardPointAdjustments (EmployeeId, Points, Reason, AdjustedByUserId, CreatedAt)
                    VALUES (@empId, @pts, @reason, @userId, @created)"))
                {
                    DbHelper.BindParameters(cmd, new
                    {
                        empId = empId,
                        pts = adj.Points,
                        reason = adj.Reason ?? "Imported reward adjustment",
                        userId = adjustedBy.Value,
                        created = string.IsNullOrEmpty(adj.CreatedAt) ? now : adj.CreatedAt
                    });
                    cmd.ExecuteNonQuery();
                    adjId = cmd.LastInsertRowId();
                }

                ExecuteNonQuery(connection, @"
                    INSERT INTO PointLedger (EmployeeId, PointType, Points, Reason, ReferenceId, ReferenceType, CreatedAt)
                    VALUES (@empId, 'Reward', @pts, @reason, @refId, 'ImportedReward', @created)",
                    new
                    {
                        empId = empId,
                        pts = adj.Points,
                        reason = adj.Reason ?? "Imported reward adjustment",
                        refId = (int)adjId,
                        created = string.IsNullOrEmpty(adj.CreatedAt) ? now : adj.CreatedAt
                    });

                if (!string.IsNullOrEmpty(adj.Designation))
                {
                    ExecuteNonQuery(connection,
                        "UPDATE Employees SET Designation = @desig, UpdatedAt = @now WHERE Id = @empId",
                        new { desig = adj.Designation, now = now, empId = empId });
                }

                RecordImportedTransaction(connection, adj.ExternalTransactionId, "RewardAdjustment", packageId, (int)adjId);
                result.RecordsApplied++;
            }
        }

        private void ApplyTaskCompletions(SQLiteConnection connection, List<ExchangeTaskCompletionItem> items, string packageId, string now, ImportExecutionResult result)
        {
            foreach (ExchangeTaskCompletionItem tc in items)
            {
                if (IsTransactionImported(connection, tc.ExternalTransactionId))
                {
                    result.DuplicatesSkipped++;
                    continue;
                }

                int empId = EnsureEmployeeByCode(connection, tc.EmployeeCode, tc.EmployeeFirstName, tc.EmployeeLastName, string.Empty, now);
                int taskTypeId = ResolveTaskTypeId(connection, tc.TaskTypeName, !string.Equals(tc.TaskTypeName, "Custom Task", StringComparison.OrdinalIgnoreCase));

                // Guard against re-importing a completion back into its originating DB.
                if (!string.IsNullOrEmpty(tc.CompletedAt))
                {
                    long sameOrigin = Convert.ToInt64(ExecuteScalar(connection, @"
                        SELECT COUNT(*)
                        FROM TaskCompletions tc
                        INNER JOIN Tasks t ON tc.TaskId = t.Id
                        WHERE tc.EmployeeId = @empId
                          AND tc.CompletedAt = @completed
                          AND tc.ActualTimeMinutes = @actMin
                          AND tc.IsRework = @rework
                          AND t.TaskTypeId = @ttId",
                        new
                        {
                            empId = empId,
                            completed = tc.CompletedAt,
                            actMin = tc.ActualTimeMinutes,
                            rework = tc.IsRework ? 1 : 0,
                            ttId = taskTypeId
                        }));

                    if (sameOrigin > 0)
                    {
                        RecordImportedTransaction(connection, tc.ExternalTransactionId, "TaskCompletion", packageId, 0);
                        result.DuplicatesSkipped++;
                        continue;
                    }
                }

                if (!tc.IsRework && !string.IsNullOrEmpty(tc.FileReferenceNumber))
                {
                    long existingStd = Convert.ToInt64(ExecuteScalar(connection, @"
                        SELECT COUNT(*)
                        FROM Tasks t
                        INNER JOIN TaskCompletions c ON c.TaskId = t.Id
                        WHERE t.TaskTypeId = @ttId
                          AND t.AssignedToEmployeeId = @empId
                          AND t.IsRework = 0
                          AND c.IsRework = 0
                          AND t.IsDeleted = 0
                          AND LOWER(TRIM(t.FileReferenceNumber)) = LOWER(TRIM(@fileRef))",
                        new { ttId = taskTypeId, empId = empId, fileRef = tc.FileReferenceNumber }));

                    if (existingStd > 0)
                    {
                        result.ConflictsSkipped++;
                        continue;
                    }
                }

                long taskId;
                using (var cmd = new SQLiteCommand(connection, @"
                    INSERT INTO Tasks (FileReferenceNumber, TaskTypeId, Title, AssignedToEmployeeId, StandardTimeMinutes, ActualTimeMinutes, Status, IsRework, CreatedAt, UpdatedAt, IsDeleted)
                    VALUES (@fileRef, @ttId, @title, @empId, @stdMin, @actMin, 'Completed', @rework, @created, @now, 0)"))
                {
                    DbHelper.BindParameters(cmd, new
                    {
                        fileRef = tc.FileReferenceNumber ?? string.Empty,
                        ttId = taskTypeId,
                        title = tc.TaskTitle ?? string.Empty,
                        empId = empId,
                        stdMin = tc.StandardTimeMinutes,
                        actMin = tc.ActualTimeMinutes,
                        rework = tc.IsRework ? 1 : 0,
                        created = string.IsNullOrEmpty(tc.CompletedAt) ? now : tc.CompletedAt,
                        now = now
                    });
                    cmd.ExecuteNonQuery();
                    taskId = cmd.LastInsertRowId();
                }

                long compId;
                using (var cmd = new SQLiteCommand(connection, @"
                    INSERT INTO TaskCompletions (TaskId, EmployeeId, CompletedAt, ActualTimeMinutes, PointsEarned, IsRework)
                    VALUES (@taskId, @empId, @completed, @actMin, @pts, @rework)"))
                {
                    DbHelper.BindParameters(cmd, new
                    {
                        taskId = (int)taskId,
                        empId = empId,
                        completed = string.IsNullOrEmpty(tc.CompletedAt) ? now : tc.CompletedAt,
                        actMin = tc.ActualTimeMinutes,
                        pts = tc.IsRework ? 0 : tc.PointsEarned,
                        rework = tc.IsRework ? 1 : 0
                    });
                    cmd.ExecuteNonQuery();
                    compId = cmd.LastInsertRowId();
                }

                RecordImportedTransaction(connection, tc.ExternalTransactionId, "TaskCompletion", packageId, (int)compId);
                result.RecordsApplied++;
            }
        }

        private void ApplyPointLedgerEntries(SQLiteConnection connection, List<ExchangePointLedgerItem> items, string packageId, string now, ImportExecutionResult result)
        {
            foreach (ExchangePointLedgerItem pl in items)
            {
                if (IsTransactionImported(connection, pl.ExternalTransactionId))
                {
                    result.DuplicatesSkipped++;
                    continue;
                }

                int empId = EnsureEmployeeByCode(connection, pl.EmployeeCode, pl.EmployeeCode, string.Empty, string.Empty, now);

                // Also guard against re-importing a ledger entry back into its originating DB.
                if (!string.IsNullOrEmpty(pl.CreatedAt))
                {
                    long sameOrigin = Convert.ToInt64(ExecuteScalar(connection, @"
                        SELECT COUNT(*)
                        FROM PointLedger
                        WHERE EmployeeId = @empId
                          AND PointType = @type
                          AND Points = @pts
                          AND CreatedAt = @created
                          AND COALESCE(Reason, '') = @reason",
                        new
                        {
                            empId = empId,
                            type = pl.PointType,
                            pts = pl.Points,
                            created = pl.CreatedAt,
                            reason = pl.Reason ?? string.Empty
                        }));

                    if (sameOrigin > 0)
                    {
                        RecordImportedTransaction(connection, pl.ExternalTransactionId, "PointLedger", packageId, 0);
                        result.DuplicatesSkipped++;
                        continue;
                    }
                }

                long ledgerId;
                using (var cmd = new SQLiteCommand(connection, @"
                    INSERT INTO PointLedger (EmployeeId, PointType, Points, Reason, ReferenceType, CreatedAt)
                    VALUES (@empId, @type, @pts, @reason, @refType, @created)"))
                {
                    DbHelper.BindParameters(cmd, new
                    {
                        empId = empId,
                        type = pl.PointType,
                        pts = pl.Points,
                        reason = pl.Reason ?? string.Empty,
                        refType = pl.ReferenceType ?? "ImportedLedger",
                        created = string.IsNullOrEmpty(pl.CreatedAt) ? now : pl.CreatedAt
                    });
                    cmd.ExecuteNonQuery();
                    ledgerId = cmd.LastInsertRowId();
                }

                RecordImportedTransaction(connection, pl.ExternalTransactionId, "PointLedger", packageId, (int)ledgerId);
                result.RecordsApplied++;
            }
        }

        private void ApplyAchievements(SQLiteConnection connection, List<ExchangeAchievementItem> items, string packageId, string now, ImportExecutionResult result)
        {
            foreach (ExchangeAchievementItem ach in items)
            {
                if (IsTransactionImported(connection, ach.ExternalTransactionId))
                {
                    result.DuplicatesSkipped++;
                    continue;
                }

                int empId = EnsureEmployeeByCode(connection, ach.EmployeeCode, ach.EmployeeCode, string.Empty, string.Empty, now);
                object achIdObj = ExecuteScalar(connection,
                    "SELECT Id FROM Achievements WHERE AchievementName = @name COLLATE NOCASE LIMIT 1",
                    new { name = ach.AchievementName });

                int achId;
                if (achIdObj == null)
                {
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description, CreatedAt)
                        VALUES (@name, @badge, @pct, '', @now)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            name = ach.AchievementName,
                            badge = ach.BadgeType ?? "Medal",
                            pct = ach.EarlyCompletionPercent,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        achId = (int)cmd.LastInsertRowId();
                    }
                }
                else
                {
                    achId = Convert.ToInt32(achIdObj);
                }

                long alreadyEarned = Convert.ToInt64(ExecuteScalar(connection,
                    "SELECT COUNT(*) FROM AchievementHistory WHERE EmployeeId = @empId AND AchievementId = @achId",
                    new { empId = empId, achId = achId }));

                int historyId = 0;
                if (alreadyEarned == 0)
                {
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO AchievementHistory (EmployeeId, AchievementId, EarnedAt)
                        VALUES (@empId, @achId, @earnedAt)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            empId = empId,
                            achId = achId,
                            earnedAt = string.IsNullOrEmpty(ach.EarnedAt) ? now : ach.EarnedAt
                        });
                        cmd.ExecuteNonQuery();
                        historyId = (int)cmd.LastInsertRowId();
                    }
                    result.RecordsApplied++;
                }
                else
                {
                    result.DuplicatesSkipped++;
                }

                RecordImportedTransaction(connection, ach.ExternalTransactionId, "AchievementHistory", packageId, historyId);
            }
        }

        private void ApplyDailyPerformances(SQLiteConnection connection, List<ExchangeDailyPerformanceItem> items, string packageId, ImportConflictResolution resolution, string now, ImportExecutionResult result)
        {
            foreach (ExchangeDailyPerformanceItem dp in items)
            {
                if (IsTransactionImported(connection, dp.ExternalTransactionId))
                {
                    result.DuplicatesSkipped++;
                    continue;
                }

                int empId = EnsureEmployeeByCode(connection, dp.EmployeeCode, dp.EmployeeCode, string.Empty, string.Empty, now);
                object animalIdObj = string.IsNullOrEmpty(dp.AnimalRankName)
                    ? null
                    : ExecuteScalar(connection, "SELECT Id FROM AnimalRanks WHERE RankName = @name LIMIT 1", new { name = dp.AnimalRankName });
                int? animalId = animalIdObj != null ? (int?)Convert.ToInt32(animalIdObj) : null;

                object existingId = ExecuteScalar(connection,
                    "SELECT Id FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate = @d LIMIT 1",
                    new { empId = empId, d = dp.PerformanceDate });

                int rowId = 0;
                if (existingId == null)
                {
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO DailyPerformanceSummary (EmployeeId, PerformanceDate, WorkHours, WastedHours, PerformanceScore, AnimalRankId, CreatedAt)
                        VALUES (@empId, @d, @work, @waste, @score, @animalId, @now)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            empId = empId,
                            d = dp.PerformanceDate,
                            work = dp.WorkHours,
                            waste = dp.WastedHours,
                            score = dp.PerformanceScore,
                            animalId = animalId,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        rowId = (int)cmd.LastInsertRowId();
                    }
                    result.RecordsApplied++;
                }
                else if (resolution == ImportConflictResolution.Merge)
                {
                    rowId = Convert.ToInt32(existingId);
                    ExecuteNonQuery(connection, @"
                        UPDATE DailyPerformanceSummary
                        SET WorkHours = @work, WastedHours = @waste, PerformanceScore = @score, AnimalRankId = @animalId
                        WHERE Id = @id",
                        new { work = dp.WorkHours, waste = dp.WastedHours, score = dp.PerformanceScore, animalId = animalId, id = rowId });
                    result.RecordsApplied++;
                    result.ConflictsMerged++;
                }
                else
                {
                    rowId = Convert.ToInt32(existingId);
                    result.ConflictsSkipped++;
                }

                RecordImportedTransaction(connection, dp.ExternalTransactionId, "DailyPerformanceSummary", packageId, rowId);
            }
        }

        private bool IsTransactionImported(string externalId)
        {
            if (string.IsNullOrEmpty(externalId))
                return false;
            return DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM ImportedTransactions WHERE ExternalTransactionId = @id",
                new { id = externalId }) > 0;
        }

        private static bool IsTransactionImported(SQLiteConnection connection, string externalId)
        {
            if (string.IsNullOrEmpty(externalId))
                return false;
            object count = ExecuteScalar(connection,
                "SELECT COUNT(*) FROM ImportedTransactions WHERE ExternalTransactionId = @id",
                new { id = externalId });
            return count != null && Convert.ToInt64(count) > 0;
        }

        private static void RecordImportedTransaction(SQLiteConnection connection, string externalId, string entityType, string packageId, int localId)
        {
            if (string.IsNullOrEmpty(externalId))
                return;

            ExecuteNonQuery(connection, @"
                INSERT INTO ImportedTransactions (ExternalTransactionId, EntityType, PackageId, LocalRecordId)
                VALUES (@extId, @entityType, @pkgId, @localId)",
                new { extId = externalId, entityType = entityType, pkgId = packageId, localId = localId });
        }

        private static int EnsureEmployeeByCode(SQLiteConnection connection, string employeeCode, string firstName, string lastName, string designation, string now)
        {
            string code = string.IsNullOrEmpty(employeeCode) ? "EMP-IMPORT" : employeeCode.Trim();
            object existingId = ExecuteScalar(connection,
                "SELECT Id FROM Employees WHERE EmployeeCode = @code AND IsDeleted = 0 LIMIT 1",
                new { code = code });

            if (existingId != null)
                return Convert.ToInt32(existingId);

            using (var cmd = new SQLiteCommand(connection, @"
                INSERT INTO Employees (EmployeeCode, FirstName, LastName, Designation, IsActive, CreatedAt, UpdatedAt, IsDeleted)
                VALUES (@code, @first, @last, @desig, 1, @now, @now, 0)"))
            {
                DbHelper.BindParameters(cmd, new
                {
                    code = code,
                    first = string.IsNullOrEmpty(firstName) ? code : firstName,
                    last = lastName ?? string.Empty,
                    desig = designation ?? string.Empty,
                    now = now
                });
                cmd.ExecuteNonQuery();
                return (int)cmd.LastInsertRowId();
            }
        }

        private static int ResolveTaskTypeId(SQLiteConnection connection, string taskTypeName, bool preferStandard)
        {
            if (!string.IsNullOrEmpty(taskTypeName))
            {
                object exact = ExecuteScalar(connection,
                    "SELECT Id FROM TaskTypes WHERE Name = @name COLLATE NOCASE AND IsDeleted = 0 LIMIT 1",
                    new { name = taskTypeName.Trim() });
                if (exact != null)
                    return Convert.ToInt32(exact);
            }

            object fallback = ExecuteScalar(connection,
                "SELECT Id FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = @std ORDER BY Id LIMIT 1",
                new { std = preferStandard ? 1 : 0 });
            if (fallback != null)
                return Convert.ToInt32(fallback);

            throw new InvalidOperationException("No matching TaskType found in database.");
        }

        private void RecordBackupAndHistory(string outputFilePath, string packageId, long sizeBytes, string sha256, int? userId)
        {
            string fileName = Path.GetFileName(outputFilePath);
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    int? resolvedUserId = ResolveAuditUserId(connection, userId);
                    ExecuteNonQuery(connection, @"
                        INSERT INTO BackupFiles (FileName, PackageId, CreatedByUserId, FileSizeBytes, ChecksumSha256)
                        VALUES (@fileName, @pkgId, @userId, @size, @sha)",
                        new { fileName = fileName, pkgId = packageId, userId = resolvedUserId, size = sizeBytes, sha = sha256 });

                    if (resolvedUserId.HasValue)
                    {
                        ExecuteNonQuery(connection, @"
                            INSERT INTO ImportExportHistory (ActionType, FileName, UserId, RecordsAffected, Status, PackageId, ConflictPolicy)
                            VALUES ('Export', @fileName, @userId, 1, 'Success', @pkgId, 'FullBackup')",
                            new { fileName = fileName, userId = resolvedUserId.Value, pkgId = packageId });
                    }

                    ExecuteNonQuery(connection, @"
                        INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                        VALUES (@userId, 'EXPORT_BACKUP', 'BackupFiles', '', @newValues, @machine)",
                        new
                        {
                            userId = resolvedUserId,
                            newValues = string.Format("File={0};PackageId={1};Bytes={2}", fileName, packageId, sizeBytes),
                            machine = Environment.MachineName
                        });

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        private void RecordHistoryAndAudit(string actionType, string fileName, int? userId, int recordsAffected, string status, string packageId, string conflictPolicy)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                int? resolvedUserId = ResolveAuditUserId(connection, userId);
                if (resolvedUserId.HasValue)
                {
                    ExecuteNonQuery(connection, @"
                        INSERT INTO ImportExportHistory (ActionType, FileName, UserId, RecordsAffected, Status, PackageId, ConflictPolicy)
                        VALUES (@actionType, @fileName, @userId, @records, @status, @pkgId, @policy)",
                        new
                        {
                            actionType = actionType,
                            fileName = fileName,
                            userId = resolvedUserId.Value,
                            records = recordsAffected,
                            status = status,
                            pkgId = packageId,
                            policy = conflictPolicy
                        });
                }

                ExecuteNonQuery(connection, @"
                    INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                    VALUES (@userId, @auditAction, 'ImportExportHistory', '', @newValues, @machine)",
                    new
                    {
                        userId = resolvedUserId,
                        auditAction = actionType.ToUpperInvariant() + "_PACKAGE",
                        newValues = string.Format("File={0};PackageId={1};Status={2};Policy={3};Records={4}",
                            fileName, packageId, status, conflictPolicy, recordsAffected),
                        machine = Environment.MachineName
                    });
            }
        }

        private static int? ResolveAuditUserId(SQLiteConnection connection, int? requestedUserId)
        {
            if (requestedUserId.HasValue && requestedUserId.Value > 0)
            {
                object valid = ExecuteScalar(connection,
                    "SELECT Id FROM Users WHERE Id = @id AND IsDeleted = 0 LIMIT 1",
                    new { id = requestedUserId.Value });
                if (valid != null)
                    return Convert.ToInt32(valid);
            }

            object firstUser = ExecuteScalar(connection,
                "SELECT Id FROM Users WHERE IsDeleted = 0 ORDER BY Id LIMIT 1",
                null);
            return firstUser != null ? (int?)Convert.ToInt32(firstUser) : null;
        }

        private static ImportConflictItem CreateConflict(string entityType, string key, string existingSummary, string incomingSummary)
        {
            var item = new ImportConflictItem();
            item.EntityType = entityType;
            item.Key = key ?? string.Empty;
            item.ExistingSummary = existingSummary ?? string.Empty;
            item.IncomingSummary = incomingSummary ?? string.Empty;
            return item;
        }

        private static void ValidateFilePathAndPassword(string filePath, string masterPassword)
        {
            if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(filePath.Trim()))
                throw new ArgumentException("File path is required.", "outputFilePath");
            if (string.IsNullOrEmpty(masterPassword))
                throw new ArgumentException("Master password is required.", "masterPassword");
        }

        private static void EnsureParentDirectory(string filePath)
        {
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        private static bool HasSqliteHeader(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 16)
                return false;
            string header = Encoding.ASCII.GetString(bytes, 0, 16);
            return header == "SQLite format 3\0";
        }

        private static string ComputeSha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static object ExecuteScalar(SQLiteConnection connection, string sql, object parameters)
        {
            using (var cmd = new SQLiteCommand(connection, sql))
            {
                DbHelper.BindParameters(cmd, parameters);
                return cmd.ExecuteScalar();
            }
        }

        private static void ExecuteNonQuery(SQLiteConnection connection, string sql, object parameters)
        {
            using (var cmd = new SQLiteCommand(connection, sql))
            {
                DbHelper.BindParameters(cmd, parameters);
                cmd.ExecuteNonQuery();
            }
        }

        private static void RollbackSafe(SQLiteConnection connection)
        {
            try
            {
                ExecuteNonQuery(connection, "ROLLBACK", null);
            }
            catch { }
        }
    }
}
