using System;
using System.Collections.Generic;
using System.Dynamic;
using POMODORO.PPMS.Data;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Centralizes RBAC-enforced administrative operations: Company Information,
    /// Master Password management and gated edits, System Configuration,
    /// Reward Points Adjustments, and Audit Log / MasterPasswordLog queries.
    /// </summary>
    public class AdminService
    {
        private readonly string _connectionString;
        private readonly AuthService _auth;
        private readonly PasswordHasher _hasher;

        public AdminService(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            _connectionString = connectionString;
            _auth = new AuthService(connectionString);
            _hasher = new PasswordHasher();
        }

        public dynamic GetCompanyInfo()
        {
            dynamic row = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT Id, CompanyName, AdminName, COALESCE(Designation, '') as Designation,
                       COALESCE(Mobile, '') as Mobile, COALESCE(Email, '') as Email,
                       COALESCE(LogoBase64, '') as LogoBase64,
                       CASE WHEN COALESCE(MasterPasswordHash, '') <> '' THEN 1 ELSE 0 END as HasMasterPassword,
                       UpdatedAt
                FROM CompanyInfo
                ORDER BY Id DESC
                LIMIT 1");

            if (row != null)
                return row;

            object cfgCompany = DbHelper.ExecuteScalar(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = 'CompanyName' AND IsDeleted = 0 LIMIT 1");
            dynamic adminEmp = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT e.FirstName, e.LastName, COALESCE(e.Designation, '') as Designation,
                       COALESCE(e.Mobile, '') as Mobile, COALESCE(e.Email, '') as Email
                FROM Users u
                INNER JOIN Roles r ON u.RoleId = r.Id
                INNER JOIN Employees e ON u.EmployeeId = e.Id
                WHERE r.Name = 'Administrator' AND u.IsDeleted = 0
                ORDER BY u.Id LIMIT 1");

            dynamic fallback = new ExpandoObject();
            fallback.Id = 0;
            fallback.CompanyName = cfgCompany != null ? Convert.ToString(cfgCompany) : string.Empty;
            fallback.AdminName = adminEmp != null
                ? string.Format("{0} {1}", adminEmp.FirstName, adminEmp.LastName).Trim()
                : string.Empty;
            fallback.Designation = adminEmp != null ? Convert.ToString(adminEmp.Designation) : string.Empty;
            fallback.Mobile = adminEmp != null ? Convert.ToString(adminEmp.Mobile) : string.Empty;
            fallback.Email = adminEmp != null ? Convert.ToString(adminEmp.Email) : string.Empty;
            fallback.LogoBase64 = string.Empty;
            fallback.HasMasterPassword = 0;
            fallback.UpdatedAt = string.Empty;
            return fallback;
        }

        public string GetCompanyLogoBase64()
        {
            object val = DbHelper.ExecuteScalar(_connectionString,
                "SELECT COALESCE(LogoBase64, '') FROM CompanyInfo ORDER BY Id DESC LIMIT 1");
            return val != null ? Convert.ToString(val) : string.Empty;
        }

        public void SaveCompanyLogo(string logoBase64, int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            string cleanBase64 = logoBase64 != null ? logoBase64.Trim() : string.Empty;
            if (!string.IsNullOrEmpty(cleanBase64))
                ValidatePng300x300(cleanBase64);

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    object existingId = ExecuteScalar(connection, "SELECT Id FROM CompanyInfo ORDER BY Id LIMIT 1", null);
                    if (existingId == null)
                    {
                        dynamic info = GetCompanyInfo();
                        ExecuteNonQuery(connection, @"
                            INSERT INTO CompanyInfo (CompanyName, AdminName, Designation, Mobile, Email, LogoBase64, CreatedAt, UpdatedAt)
                            VALUES (@company, @admin, @desig, @mobile, @email, @logo, @now, @now)",
                            new
                            {
                                company = string.IsNullOrEmpty(Convert.ToString(info.CompanyName)) ? "My Company" : Convert.ToString(info.CompanyName),
                                admin = string.IsNullOrEmpty(Convert.ToString(info.AdminName)) ? "Administrator" : Convert.ToString(info.AdminName),
                                desig = Convert.ToString(info.Designation),
                                mobile = Convert.ToString(info.Mobile),
                                email = Convert.ToString(info.Email),
                                logo = cleanBase64,
                                now = now
                            });
                    }
                    else
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE CompanyInfo SET LogoBase64 = @logo, UpdatedAt = @now WHERE Id = @id",
                            new { logo = cleanBase64, now = now, id = Convert.ToInt32(existingId) });
                    }

                    WriteAudit(connection, actingUserId,
                        string.IsNullOrEmpty(cleanBase64) ? "CLEAR_COMPANY_LOGO" : "UPDATE_COMPANY_LOGO",
                        "CompanyInfo",
                        string.Empty,
                        string.IsNullOrEmpty(cleanBase64) ? "Logo cleared" : "Logo updated (300x300 PNG)");

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public void SaveCompanyInfo(
            string companyName,
            string adminName,
            string designation,
            string mobile,
            string email,
            int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            if (string.IsNullOrEmpty(companyName) || string.IsNullOrEmpty(companyName.Trim()))
                throw new ArgumentException("Company name is required.", "companyName");
            if (string.IsNullOrEmpty(adminName) || string.IsNullOrEmpty(adminName.Trim()))
                throw new ArgumentException("Admin name is required.", "adminName");

            string cleanCompany = companyName.Trim();
            string cleanAdmin = adminName.Trim();
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    object existingId = ExecuteScalar(connection, "SELECT Id FROM CompanyInfo ORDER BY Id LIMIT 1", null);
                    if (existingId == null)
                    {
                        ExecuteNonQuery(connection, @"
                            INSERT INTO CompanyInfo (CompanyName, AdminName, Designation, Mobile, Email, CreatedAt, UpdatedAt)
                            VALUES (@company, @admin, @desig, @mobile, @email, @now, @now)",
                            new
                            {
                                company = cleanCompany,
                                admin = cleanAdmin,
                                desig = designation ?? string.Empty,
                                mobile = mobile ?? string.Empty,
                                email = email ?? string.Empty,
                                now = now
                            });
                    }
                    else
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE CompanyInfo
                            SET CompanyName = @company, AdminName = @admin, Designation = @desig,
                                Mobile = @mobile, Email = @email, UpdatedAt = @now
                            WHERE Id = @id",
                            new
                            {
                                company = cleanCompany,
                                admin = cleanAdmin,
                                desig = designation ?? string.Empty,
                                mobile = mobile ?? string.Empty,
                                email = email ?? string.Empty,
                                now = now,
                                id = Convert.ToInt32(existingId)
                            });
                    }

                    ExecuteNonQuery(connection, @"
                        INSERT OR REPLACE INTO Configuration (Key, Value, Description, UpdatedAt)
                        VALUES ('CompanyName', @company, 'Company name', @now)",
                        new { company = cleanCompany, now = now });

                    WriteAudit(connection, actingUserId, "UPDATE_COMPANY_INFO", "CompanyInfo",
                        string.Empty, string.Format("Company={0};Admin={1}", cleanCompany, cleanAdmin));

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public bool IsMasterPasswordSet()
        {
            object hash = DbHelper.ExecuteScalar(_connectionString,
                "SELECT MasterPasswordHash FROM CompanyInfo WHERE COALESCE(MasterPasswordHash, '') <> '' ORDER BY Id LIMIT 1");
            return hash != null && !string.IsNullOrEmpty(Convert.ToString(hash));
        }

        public void SetMasterPassword(string newMasterPassword, string currentMasterPassword, int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            if (string.IsNullOrEmpty(newMasterPassword) || newMasterPassword.Length < 6)
                throw new ArgumentException("Master password must be at least 6 characters long.", "newMasterPassword");

            if (IsMasterPasswordSet())
            {
                if (!VerifyMasterPasswordInternal(currentMasterPassword))
                {
                    RecordMasterPasswordAttempt(actingUserId, "CHANGE_MASTER_PASSWORD_DENIED", "CompanyInfo", null, "Invalid current master password");
                    throw new UnauthorizedAccessException("Current master password is incorrect.");
                }
            }

            int iterations = DatabaseService.GetPasswordIterations();
            string hash = _hasher.Hash(newMasterPassword, iterations);
            string salt = hash.Split(':')[0];
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    object existingId = ExecuteScalar(connection, "SELECT Id FROM CompanyInfo ORDER BY Id LIMIT 1", null);
                    if (existingId == null)
                    {
                        dynamic info = GetCompanyInfo();
                        ExecuteNonQuery(connection, @"
                            INSERT INTO CompanyInfo
                                (CompanyName, AdminName, Designation, Mobile, Email, MasterPasswordHash, MasterSalt, MasterIterationCount, CreatedAt, UpdatedAt)
                            VALUES
                                (@company, @admin, @desig, @mobile, @email, @hash, @salt, @iter, @now, @now)",
                            new
                            {
                                company = string.IsNullOrEmpty(Convert.ToString(info.CompanyName)) ? "My Company" : Convert.ToString(info.CompanyName),
                                admin = string.IsNullOrEmpty(Convert.ToString(info.AdminName)) ? "Administrator" : Convert.ToString(info.AdminName),
                                desig = Convert.ToString(info.Designation),
                                mobile = Convert.ToString(info.Mobile),
                                email = Convert.ToString(info.Email),
                                hash = hash,
                                salt = salt,
                                iter = iterations,
                                now = now
                            });
                    }
                    else
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE CompanyInfo
                            SET MasterPasswordHash = @hash, MasterSalt = @salt, MasterIterationCount = @iter, UpdatedAt = @now
                            WHERE Id = @id",
                            new { hash = hash, salt = salt, iter = iterations, now = now, id = Convert.ToInt32(existingId) });
                    }

                    ExecuteNonQuery(connection, @"
                        INSERT INTO MasterPasswordLog (UserId, Action, Entity, ReferenceId, Reason, Machine)
                        VALUES (@userId, 'SET_MASTER_PASSWORD', 'CompanyInfo', NULL, 'Master password configured', @machine)",
                        new { userId = actingUserId, machine = Environment.MachineName });

                    WriteAudit(connection, actingUserId, "SET_MASTER_PASSWORD", "CompanyInfo", string.Empty, "Master password updated");

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public bool VerifyMasterPassword(string masterPassword, int actingUserId, string action, string entity, int? referenceId, string reason)
        {
            if (!IsMasterPasswordSet())
                return false;

            bool ok = VerifyMasterPasswordInternal(masterPassword);
            RecordMasterPasswordAttempt(
                actingUserId,
                ok ? action : (action + "_DENIED"),
                entity,
                referenceId,
                ok ? (reason ?? string.Empty) : "Master password verification failed");
            return ok;
        }

        /// <summary>
        /// Edits daily work hours and wasted hours on DailyPerformanceSummary.
        /// Strictly protected by Admin RBAC and Master Password re-verification.
        /// </summary>
        public void EditDailyPerformanceWithMasterPassword(
            int employeeId,
            DateTime date,
            double workHours,
            double wastedHours,
            string reason,
            string masterPassword,
            int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");
            if (workHours < 0 || wastedHours < 0)
                throw new ArgumentOutOfRangeException("workHours", "Work and wasted hours cannot be negative.");
            if (string.IsNullOrEmpty(reason) || string.IsNullOrEmpty(reason.Trim()))
                throw new ArgumentException("A reason is required for master-password-gated log edits.", "reason");
            if (!IsMasterPasswordSet())
                throw new InvalidOperationException("Set a Master Password in Company & Security settings before editing work logs.");

            string dateStr = date.ToString("yyyy-MM-dd");
            if (!VerifyMasterPasswordInternal(masterPassword))
            {
                RecordMasterPasswordAttempt(actingUserId, "EDIT_DAILY_LOG_DENIED", "DailyPerformanceSummary", employeeId, "Invalid master password");
                throw new UnauthorizedAccessException("Master password verification failed. Daily work log was not modified.");
            }

            dynamic oldRow = DbHelper.QueryFirstOrDefault(_connectionString,
                "SELECT WorkHours, WastedHours, PerformanceScore FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate = @d LIMIT 1",
                new { empId = employeeId, d = dateStr });

            double totalHours = workHours + wastedHours;
            double score = totalHours > 0 ? Math.Round((workHours / totalHours) * 100.0, 2) : 0.0;

            var perfSvc = new PerformanceService(_connectionString);
            string emoji;
            string animalTitle;
            string tagline;
            perfSvc.GetAnimalTitle(score, out emoji, out animalTitle, out tagline);
            long animalId = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Id FROM AnimalRanks WHERE RankName = @name LIMIT 1",
                new { name = animalTitle });
            int? nullableAnimalId = animalId > 0 ? (int?)Convert.ToInt32(animalId) : null;

            perfSvc.SaveDailyPerformance(employeeId, date, workHours, wastedHours, score, nullableAnimalId);

            string oldSummary = oldRow != null
                ? string.Format("Date={0};Work={1};Waste={2};Score={3}", dateStr, oldRow.WorkHours, oldRow.WastedHours, oldRow.PerformanceScore)
                : string.Format("Date={0};None", dateStr);
            string newSummary = string.Format("Date={0};Work={1};Waste={2};Score={3};Reason={4}",
                dateStr, workHours, wastedHours, score, reason.Trim());

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, @"
                    INSERT INTO MasterPasswordLog (UserId, Action, Entity, ReferenceId, Reason, Machine)
                    VALUES (@userId, 'EDIT_DAILY_LOG', 'DailyPerformanceSummary', @refId, @reason, @machine)",
                    new { userId = actingUserId, refId = employeeId, reason = reason.Trim(), machine = Environment.MachineName });

                WriteAudit(connection, actingUserId, "EDIT_DAILY_LOG", "DailyPerformanceSummary", oldSummary, newSummary);
            }
        }

        public List<dynamic> GetAllConfiguration(int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            return DbHelper.Query(_connectionString, @"
                SELECT Id, Key, Value, COALESCE(Description, '') as Description, COALESCE(UpdatedAt, CreatedAt) as UpdatedAt
                FROM Configuration
                WHERE IsDeleted = 0
                ORDER BY Key");
        }

        public void UpdateConfiguration(string key, string value, int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(key.Trim()))
                throw new ArgumentException("Configuration key is required.", "key");

            string cleanKey = key.Trim();
            string cleanVal = value != null ? value.Trim() : string.Empty;

            ValidateConfigRule(cleanKey, cleanVal);

            object oldObj = DbHelper.ExecuteScalar(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = @key AND IsDeleted = 0 LIMIT 1",
                new { key = cleanKey });
            string oldVal = oldObj != null ? Convert.ToString(oldObj) : string.Empty;
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    if (oldObj == null)
                    {
                        ExecuteNonQuery(connection, @"
                            INSERT INTO Configuration (Key, Value, Description, CreatedAt, UpdatedAt, IsDeleted)
                            VALUES (@key, @val, '', @now, @now, 0)",
                            new { key = cleanKey, val = cleanVal, now = now });
                    }
                    else
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE Configuration SET Value = @val, UpdatedAt = @now
                            WHERE Key = @key AND IsDeleted = 0",
                            new { val = cleanVal, now = now, key = cleanKey });
                    }

                    // Keep Pomodoro 60-minute invariant synced when Work or Break duration is updated.
                    if (string.Equals(cleanKey, "PomodoroWorkMinutes", StringComparison.OrdinalIgnoreCase))
                    {
                        int work = int.Parse(cleanVal);
                        ExecuteNonQuery(connection,
                            "UPDATE Configuration SET Value = @b, UpdatedAt = @now WHERE Key = 'PomodoroBreakMinutes' AND IsDeleted = 0",
                            new { b = Convert.ToString(60 - work), now = now });
                    }
                    else if (string.Equals(cleanKey, "PomodoroBreakMinutes", StringComparison.OrdinalIgnoreCase))
                    {
                        int brk = int.Parse(cleanVal);
                        ExecuteNonQuery(connection,
                            "UPDATE Configuration SET Value = @w, UpdatedAt = @now WHERE Key = 'PomodoroWorkMinutes' AND IsDeleted = 0",
                            new { w = Convert.ToString(60 - brk), now = now });
                    }

                    WriteAudit(connection, actingUserId, "UPDATE_CONFIGURATION", "Configuration",
                        string.Format("{0}={1}", cleanKey, oldVal),
                        string.Format("{0}={1}", cleanKey, cleanVal));

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public int AdjustRewardPoints(
            int employeeId,
            int points,
            string reason,
            string masterPassword,
            int actingUserId,
            string dataDirectory)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            if (IsMasterPasswordSet())
            {
                if (!VerifyMasterPasswordInternal(masterPassword))
                {
                    RecordMasterPasswordAttempt(actingUserId, "REWARD_ADJUSTMENT_DENIED", "RewardPointAdjustments", employeeId, "Invalid master password");
                    throw new UnauthorizedAccessException("Master password verification failed.");
                }
                RecordMasterPasswordAttempt(actingUserId, "REWARD_ADJUSTMENT", "RewardPointAdjustments", employeeId, reason);
            }

            var ieSvc = new ImportExportService(_connectionString, dataDirectory);
            return ieSvc.RecordRewardAdjustment(employeeId, points, reason, actingUserId);
        }

        public List<dynamic> GetRewardAdjustmentHistory(int actingUserId, int limit)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            return DbHelper.Query(_connectionString, @"
                SELECT r.Id,
                       e.EmployeeCode,
                       e.FirstName || ' ' || e.LastName as EmployeeName,
                       r.Points,
                       r.Reason,
                       COALESCE(u.Username, '-') as AdjustedBy,
                       r.CreatedAt
                FROM RewardPointAdjustments r
                INNER JOIN Employees e ON r.EmployeeId = e.Id
                LEFT JOIN Users u ON r.AdjustedByUserId = u.Id
                ORDER BY r.Id DESC
                LIMIT @limit",
                new { limit = limit });
        }

        public List<dynamic> GetAuditLogs(int actingUserId, string actionFilter, int limit)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            if (!string.IsNullOrEmpty(actionFilter) && !string.IsNullOrEmpty(actionFilter.Trim()))
            {
                return DbHelper.Query(_connectionString, @"
                    SELECT a.Id, a.CreatedAt, COALESCE(u.Username, '-') as Username,
                           a.Action, COALESCE(a.Entity, '') as Entity,
                           COALESCE(a.OldValues, '') as OldValues,
                           COALESCE(a.NewValues, '') as NewValues,
                           COALESCE(a.Machine, '') as Machine
                    FROM AuditLog a
                    LEFT JOIN Users u ON a.UserId = u.Id
                    WHERE a.Action LIKE @filter
                    ORDER BY a.Id DESC
                    LIMIT @limit",
                    new { filter = "%" + actionFilter.Trim() + "%", limit = limit });
            }

            return DbHelper.Query(_connectionString, @"
                SELECT a.Id, a.CreatedAt, COALESCE(u.Username, '-') as Username,
                       a.Action, COALESCE(a.Entity, '') as Entity,
                       COALESCE(a.OldValues, '') as OldValues,
                       COALESCE(a.NewValues, '') as NewValues,
                       COALESCE(a.Machine, '') as Machine
                FROM AuditLog a
                LEFT JOIN Users u ON a.UserId = u.Id
                ORDER BY a.Id DESC
                LIMIT @limit",
                new { limit = limit });
        }

        public List<dynamic> GetMasterPasswordLogs(int actingUserId, int limit)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");

            return DbHelper.Query(_connectionString, @"
                SELECT m.Id, m.CreatedAt, COALESCE(u.Username, '-') as Username,
                       m.Action, m.Entity, m.ReferenceId, COALESCE(m.Reason, '') as Reason,
                       COALESCE(m.Machine, '') as Machine
                FROM MasterPasswordLog m
                LEFT JOIN Users u ON m.UserId = u.Id
                ORDER BY m.Id DESC
                LIMIT @limit",
                new { limit = limit });
        }

        public void UpdateEmployeeDesignationAndEmoji(int employeeId, string designation, string emoji, int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");

            string cleanDesig = designation != null ? designation.Trim() : string.Empty;
            string cleanEmoji = emoji != null ? emoji.Trim() : string.Empty;
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    ExecuteNonQuery(connection, @"
                        UPDATE Employees SET Designation = @desig, Emoji = @emoji, UpdatedAt = @now
                        WHERE Id = @id AND IsDeleted = 0",
                        new { desig = cleanDesig, emoji = cleanEmoji, now = now, id = employeeId });

                    WriteAudit(connection, actingUserId, "UPDATE_DESIGNATION_EMOJI", "Employees",
                        string.Format("EmployeeId={0}", employeeId),
                        string.Format("Designation={0};Emoji={1}", cleanDesig, cleanEmoji));

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public List<dynamic> GetAllAchievements(int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");
            return DbHelper.Query(_connectionString, @"
                SELECT Id, AchievementName, BadgeType, EarlyCompletionPercent, COALESCE(Description, '') as Description
                FROM Achievements
                ORDER BY EarlyCompletionPercent, Id");
        }

        public int SaveAchievementDefinition(int? achievementId, string name, string badgeType, int earlyPercent, string description, int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(name.Trim()))
                throw new ArgumentException("Medal / achievement name is required.", "name");
            if (earlyPercent < 0 || earlyPercent > 100)
                throw new ArgumentOutOfRangeException("earlyPercent", "Early completion percentage must be between 0 and 100.");

            string cleanName = name.Trim();
            string cleanBadge = string.IsNullOrEmpty(badgeType) ? "Medal" : badgeType.Trim();
            string cleanDesc = description != null ? description.Trim() : string.Empty;
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    int savedId;
                    if (achievementId.HasValue && achievementId.Value > 0)
                    {
                        savedId = achievementId.Value;
                        ExecuteNonQuery(connection, @"
                            UPDATE Achievements
                            SET AchievementName = @name, BadgeType = @badge, EarlyCompletionPercent = @pct, Description = @desc
                            WHERE Id = @id",
                            new { name = cleanName, badge = cleanBadge, pct = earlyPercent, desc = cleanDesc, id = savedId });
                    }
                    else
                    {
                        using (var cmd = new SQLiteCommand(connection, @"
                            INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description, CreatedAt)
                            VALUES (@name, @badge, @pct, @desc, @now)"))
                        {
                            DbHelper.BindParameters(cmd, new { name = cleanName, badge = cleanBadge, pct = earlyPercent, desc = cleanDesc, now = now });
                            cmd.ExecuteNonQuery();
                            savedId = (int)cmd.LastInsertRowId();
                        }
                    }

                    WriteAudit(connection, actingUserId, "SAVE_MEDAL_DEFINITION", "Achievements",
                        string.Empty, string.Format("Id={0};Name={1};Badge={2};Pct={3}", savedId, cleanName, cleanBadge, earlyPercent));

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return savedId;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public bool GrantEmployeeMedal(int employeeId, int achievementId, int actingUserId)
        {
            RequirePermission(actingUserId, "ADMIN_SETTINGS");
            if (employeeId <= 0 || achievementId <= 0)
                throw new ArgumentException("Valid employee and medal are required.");

            var achSvc = new AchievementService(_connectionString);
            bool granted = achSvc.AwardAchievement(employeeId, achievementId);
            if (granted)
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    WriteAudit(connection, actingUserId, "GRANT_MEDAL", "AchievementHistory",
                        string.Empty, string.Format("EmployeeId={0};AchievementId={1}", employeeId, achievementId));
                }
            }
            return granted;
        }

        private void RequirePermission(int userId, string permissionCode)
        {
            if (userId <= 0 || !_auth.UserHasPermission(userId, permissionCode))
                throw new UnauthorizedAccessException(string.Format("Permission '{0}' is required for this operation.", permissionCode));
        }

        private bool VerifyMasterPasswordInternal(string masterPassword)
        {
            if (string.IsNullOrEmpty(masterPassword))
                return false;

            object hashObj = DbHelper.ExecuteScalar(_connectionString,
                "SELECT MasterPasswordHash FROM CompanyInfo WHERE COALESCE(MasterPasswordHash, '') <> '' ORDER BY Id LIMIT 1");

            if (hashObj == null)
                return false;

            return _hasher.Verify(masterPassword, Convert.ToString(hashObj));
        }

        private void RecordMasterPasswordAttempt(int userId, string action, string entity, int? referenceId, string reason)
        {
            DbHelper.Execute(_connectionString, @"
                INSERT INTO MasterPasswordLog (UserId, Action, Entity, ReferenceId, Reason, Machine)
                VALUES (@userId, @action, @entity, @refId, @reason, @machine)",
                new
                {
                    userId = userId > 0 ? (object)userId : null,
                    action = action,
                    entity = entity ?? string.Empty,
                    refId = referenceId,
                    reason = reason ?? string.Empty,
                    machine = Environment.MachineName
                });
        }

        private static void ValidateConfigRule(string key, string value)
        {
            if (string.Equals(key, "PomodoroWorkMinutes", StringComparison.OrdinalIgnoreCase))
            {
                int work;
                if (!int.TryParse(value, out work) || work < 45 || work > 50)
                    throw new ArgumentOutOfRangeException("value", "PomodoroWorkMinutes must be between 45 and 50 (Work + Break = 60).");
            }
            else if (string.Equals(key, "PomodoroBreakMinutes", StringComparison.OrdinalIgnoreCase))
            {
                int brk;
                if (!int.TryParse(value, out brk) || brk < 10 || brk > 15)
                    throw new ArgumentOutOfRangeException("value", "PomodoroBreakMinutes must be between 10 and 15 (Work + Break = 60).");
            }
            else if (string.Equals(key, "PomodoroTotalMinutes", StringComparison.OrdinalIgnoreCase))
            {
                if (value != "60")
                    throw new ArgumentException("PomodoroTotalMinutes is immutable and must remain 60.", "value");
            }
            else if (string.Equals(key, "PasswordHashIterations", StringComparison.OrdinalIgnoreCase))
            {
                int iter;
                if (!int.TryParse(value, out iter) || iter < 10000)
                    throw new ArgumentOutOfRangeException("value", "PasswordHashIterations must be at least 10000.");
            }
            else if (string.Equals(key, "StandardTaskMinutesPerPoint", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(key, "FullDayWorkMinutes", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(key, "HalfDayWorkMinutes", StringComparison.OrdinalIgnoreCase))
            {
                int num;
                if (!int.TryParse(value, out num) || num <= 0)
                    throw new ArgumentOutOfRangeException("value", key + " must be a positive integer.");
            }
            else if (string.Equals(key, "IdleTimeoutMinutes", StringComparison.OrdinalIgnoreCase))
            {
                int idleMin;
                if (!int.TryParse(value, out idleMin) || idleMin < 0 || idleMin > 120)
                    throw new ArgumentOutOfRangeException("value", "IdleTimeoutMinutes must be between 0 and 120.");
            }
        }

        private static void ValidatePng300x300(string base64)
        {
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(base64);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Company logo must be a valid Base64-encoded PNG.", "logoBase64");
            }

            if (bytes.Length > 2 * 1024 * 1024)
                throw new ArgumentException("Company logo exceeds maximum allowed size (2 MB).", "logoBase64");

            // PNG signature (8 bytes) + IHDR length/type/width/height requires at least 24 bytes.
            if (bytes.Length < 24
                || bytes[0] != 0x89 || bytes[1] != 0x50 || bytes[2] != 0x4E || bytes[3] != 0x47
                || bytes[4] != 0x0D || bytes[5] != 0x0A || bytes[6] != 0x1A || bytes[7] != 0x0A)
            {
                throw new ArgumentException("Company logo must be a valid PNG image.", "logoBase64");
            }

            if (bytes[12] != (byte)'I' || bytes[13] != (byte)'H' || bytes[14] != (byte)'D' || bytes[15] != (byte)'R')
                throw new ArgumentException("Company logo PNG header is invalid.", "logoBase64");

            int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];

            if (width != 300 || height != 300)
                throw new ArgumentException(string.Format("Company logo must be exactly 300px x 300px (received {0}x{1}).", width, height), "logoBase64");
        }

        private static void WriteAudit(SQLiteConnection connection, int userId, string action, string entity, string oldValues, string newValues)
        {
            ExecuteNonQuery(connection, @"
                INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                VALUES (@userId, @action, @entity, @oldValues, @newValues, @machine)",
                new
                {
                    userId = userId > 0 ? (object)userId : null,
                    action = action,
                    entity = entity ?? string.Empty,
                    oldValues = oldValues ?? string.Empty,
                    newValues = newValues ?? string.Empty,
                    machine = Environment.MachineName
                });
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
