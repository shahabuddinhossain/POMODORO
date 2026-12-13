using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class ImportExportSmokeTest
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            try
            {
                RunTests();
            }
            catch (Exception ex)
            {
                Console.WriteLine("FATAL: " + ex);
                _failed++;
            }

            Console.WriteLine();
            Console.WriteLine(string.Format("RESULT: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTests()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string dataDir = Path.Combine(baseDir, "data");
            string dbPath = Path.Combine(dataDir, "local_user.db");
            string exportDir = Path.Combine(baseDir, "exports_test");

            if (File.Exists(dbPath))
                File.Delete(dbPath);
            if (Directory.Exists(exportDir))
                Directory.Delete(exportDir, true);
            Directory.CreateDirectory(exportDir);

            DatabaseService.Initialize();

            // 1. Migration 004 checks
            Check("Migration 004 applied",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM SchemaVersion WHERE Version = 4") == 1);

            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Logistics", "Admin One", "admin", "Director", "01700000000", "admin@acme.com", "AdminPass123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-500", "Nadia", "Islam", "nadia@acme.com", "", null, "Executive", DateTime.Today, "");

            var holidaySvc = new HolidayService(DatabaseService.ConnectionString);
            holidaySvc.AddHoliday(new DateTime(2026, 12, 16), "Victory Day", false, true);

            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            int tplId = tplSvc.CreateTemplate("Sea LCL Import", "LCL standard flow", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "DO Collection", StandardTimeMinutes = 20, SortOrder = 1 }
            });

            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            int taskId = taskSvc.CreateTaskFromTemplate(tplId, empId, "LCL-900", false);
            taskSvc.CompleteTask(taskId, empId, 20, false);

            var ieSvc = new ImportExportService(DatabaseService.ConnectionString, dataDir);
            int adjId = ieSvc.RecordRewardAdjustment(empId, 50, "Annual starter bonus", adminUserId);
            Check("Reward adjustment recorded", adjId > 0);

            string masterPass = "SuperSecretMaster!99";
            string adminFile = Path.Combine(exportDir, "admin_pkg.ppme");
            string empFile = Path.Combine(exportDir, "emp_pkg.ppme");
            string backupFile = Path.Combine(exportDir, "full_backup.ppme");

            // 2. Export Admin & Employee packages
            string pkgId = ieSvc.ExportAdminPackage(adminFile, masterPass, new AdminExportOptions(), adminUserId);
            Check("Admin encrypted package created", !string.IsNullOrEmpty(pkgId) && File.Exists(adminFile));

            string empPkgId = ieSvc.ExportEmployeePackage(empFile, masterPass, empId, adminUserId);
            Check("Employee encrypted package created", !string.IsNullOrEmpty(empPkgId) && File.Exists(empFile));

            // 3. Encryption security: wrong password & tampered file rejected
            CheckThrows<CryptographicException>("Wrong master password rejected on inspect", delegate
            {
                ieSvc.InspectImportPackage(adminFile, "WrongMasterPassword");
            });

            string tamperedFile = Path.Combine(exportDir, "tampered.ppme");
            byte[] raw = File.ReadAllBytes(adminFile);
            raw[raw.Length - 1] = (byte)(raw[raw.Length - 1] ^ 0xFF);
            File.WriteAllBytes(tamperedFile, raw);

            CheckThrows<CryptographicException>("Tampered encrypted package rejected (HMAC-SHA256)", delegate
            {
                ieSvc.InspectImportPackage(tamperedFile, masterPass);
            });

            // Master password must never appear in AuditLog
            long leakedPwd = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                "SELECT COUNT(*) FROM AuditLog WHERE NewValues LIKE @p OR OldValues LIKE @p",
                new { p = "%" + masterPass + "%" });
            Check("Master password never logged in AuditLog", leakedPwd == 0);

            // 4. Create local conflicts and test Abort / Skip / Merge + No duplicate rewards
            holidaySvc.AddHoliday(new DateTime(2026, 12, 16), "Local Modified Holiday", false, false);
            DbHelper.Execute(DatabaseService.ConnectionString,
                "UPDATE Configuration SET Value = '90' WHERE Key = 'LowPerformanceThreshold'");
            tplSvc.UpdateTemplate(tplId, "Sea LCL Import", "Changed locally", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "DO Collection", StandardTimeMinutes = 20, SortOrder = 1 },
                new StandardSubTask { SubTaskName = "Port Release", StandardTimeMinutes = 25, SortOrder = 2 }
            });

            ImportPreviewResult preview = ieSvc.InspectImportPackage(adminFile, masterPass);
            Check("InspectImportPackage detects Holiday, Configuration, and Template conflicts",
                preview.Conflicts.Count >= 3);

            ImportExecutionResult abortResult = ieSvc.ExecuteImportPackage(
                adminFile, masterPass, ImportConflictResolution.Abort, adminUserId);
            Check("Abort policy halts import with zero changes",
                abortResult.Status == "Aborted"
                && Convert.ToString(DbHelper.ExecuteScalar(DatabaseService.ConnectionString,
                    "SELECT Value FROM Configuration WHERE Key = 'LowPerformanceThreshold'")) == "90");

            // Remove ImportedTransactions for reward check or test first-time import vs repeat import:
            // First import with Skip: reward adjustment is NEW in ImportedTransactions so it gets applied once; conflicts are skipped.
            ImportExecutionResult skipResult = ieSvc.ExecuteImportPackage(
                adminFile, masterPass, ImportConflictResolution.Skip, adminUserId);
            Check("Skip policy preserves local conflicting values",
                skipResult.Status == "Success"
                && skipResult.ConflictsSkipped >= 3
                && Convert.ToString(DbHelper.ExecuteScalar(DatabaseService.ConnectionString,
                    "SELECT Value FROM Configuration WHERE Key = 'LowPerformanceThreshold'")) == "90");

            long rewardCountAfterFirstImport = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                "SELECT COUNT(*) FROM RewardPointAdjustments WHERE EmployeeId = @empId", new { empId = empId });

            // Re-import with Merge: conflicts merge, AND reward adjustment is NOT duplicated!
            ImportExecutionResult mergeResult = ieSvc.ExecuteImportPackage(
                adminFile, masterPass, ImportConflictResolution.Merge, adminUserId);
            long rewardCountAfterSecondImport = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                "SELECT COUNT(*) FROM RewardPointAdjustments WHERE EmployeeId = @empId", new { empId = empId });

            Check("Merge policy updates conflicting config/holiday/template",
                mergeResult.Status == "Success"
                && mergeResult.ConflictsMerged >= 3
                && Convert.ToString(DbHelper.ExecuteScalar(DatabaseService.ConnectionString,
                    "SELECT Value FROM Configuration WHERE Key = 'LowPerformanceThreshold'")) == "60");
            Check("Repeated import never duplicates reward adjustments",
                rewardCountAfterFirstImport == rewardCountAfterSecondImport && mergeResult.DuplicatesSkipped >= 1);

            // 5. Employee package import idempotency (never duplicates task completions or ledger rows)
            ImportExecutionResult empImport1 = ieSvc.ExecuteImportPackage(
                empFile, masterPass, ImportConflictResolution.Skip, adminUserId);
            long compCount1 = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                "SELECT COUNT(*) FROM TaskCompletions WHERE EmployeeId = @empId", new { empId = empId });

            ImportExecutionResult empImport2 = ieSvc.ExecuteImportPackage(
                empFile, masterPass, ImportConflictResolution.Skip, adminUserId);
            long compCount2 = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                "SELECT COUNT(*) FROM TaskCompletions WHERE EmployeeId = @empId", new { empId = empId });

            Check("Employee package repeat import skips duplicate transactions",
                compCount1 == compCount2 && empImport2.DuplicatesSkipped >= 2 && empImport1.Status == "Success");

            // 6. Full encrypted backup & restore
            Check("Encrypted DB backup succeeds", ieSvc.ExportDatabase(backupFile, masterPass, adminUserId));
            Check("BackupFiles metadata recorded",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM BackupFiles") == 1);

            byte[] backupRaw = File.ReadAllBytes(backupFile);
            backupRaw[backupRaw.Length - 1] = (byte)(backupRaw[backupRaw.Length - 1] ^ 0xFF);
            string tamperedBackup = Path.Combine(exportDir, "tampered_backup.ppme");
            File.WriteAllBytes(tamperedBackup, backupRaw);

            CheckThrows<CryptographicException>("Tampered DB backup rejected before restore", delegate
            {
                ieSvc.ImportDatabase(tamperedBackup, masterPass, adminUserId);
            });

            Check("Valid DB backup restore succeeds with pre-restore safety copy",
                ieSvc.ImportDatabase(backupFile, masterPass, adminUserId)
                && Directory.GetFiles(dataDir, "local_user.pre_restore_*.db").Length >= 1);

            Check("ImportExportHistory recorded exports and imports",
                ieSvc.GetImportExportHistory(20).Count >= 4);
        }

        private static void CheckThrows<TException>(string name, Action action) where TException : Exception
        {
            try
            {
                action();
                Check(name, false);
            }
            catch (TException)
            {
                Check(name, true);
            }
        }

        private static void Check(string name, bool condition)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine("PASS: " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("FAIL: " + name);
            }
        }
    }
}
