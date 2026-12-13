using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class AdminPanelSmokeTest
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

            if (File.Exists(dbPath))
                File.Delete(dbPath);

            DatabaseService.Initialize();

            Check("Migration 005 applied",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM SchemaVersion WHERE Version = 5") == 1);

            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Global", "Admin User", "admin", "Director", "01700000000", "admin@acme.com", "AdminPass123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-700", "Karim", "Mia", "karim@acme.com", "", null, "Executive", DateTime.Today, "");

            var userSvc = new UserService(DatabaseService.ConnectionString);
            int empUserId = userSvc.CreateUser(empId, "karim", "UserPass123", "Employee");

            var adminSvc = new AdminService(DatabaseService.ConnectionString);

            // 1. CompanyInfo populated on initial admin setup
            dynamic initCompany = adminSvc.GetCompanyInfo();
            Check("CompanyInfo populated during admin setup",
                initCompany != null && Convert.ToString(initCompany.CompanyName) == "Acme Global");

            // 2. RBAC permission violations for non-admin Employee user
            CheckThrows<UnauthorizedAccessException>("Employee blocked from SaveCompanyInfo", delegate
            {
                adminSvc.SaveCompanyInfo("Hacked Co", "Karim", "", "", "", empUserId);
            });
            CheckThrows<UnauthorizedAccessException>("Employee blocked from SetMasterPassword", delegate
            {
                adminSvc.SetMasterPassword("Master123", "", empUserId);
            });
            CheckThrows<UnauthorizedAccessException>("Employee blocked from UpdateConfiguration", delegate
            {
                adminSvc.UpdateConfiguration("PomodoroWorkMinutes", "48", empUserId);
            });
            CheckThrows<UnauthorizedAccessException>("Employee blocked from GetAuditLogs", delegate
            {
                adminSvc.GetAuditLogs(empUserId, "", 50);
            });
            CheckThrows<UnauthorizedAccessException>("Employee blocked from AdjustRewardPoints", delegate
            {
                adminSvc.AdjustRewardPoints(empId, 100, "Self reward", "", empUserId, dataDir);
            });

            // 3. Company info & Configuration updates (preserving Pomodoro 60-min rule)
            adminSvc.SaveCompanyInfo("Acme Freight Ltd", "Md. Admin", "MD", "01711111111", "info@acmefreight.com", adminUserId);
            dynamic updatedCompany = adminSvc.GetCompanyInfo();
            Check("Admin updates CompanyInfo", Convert.ToString(updatedCompany.CompanyName) == "Acme Freight Ltd");

            adminSvc.UpdateConfiguration("PomodoroWorkMinutes", "48", adminUserId);
            string breakVal = Convert.ToString(DbHelper.ExecuteScalar(DatabaseService.ConnectionString,
                "SELECT Value FROM Configuration WHERE Key = 'PomodoroBreakMinutes'"));
            Check("Updating PomodoroWorkMinutes=48 auto-syncs PomodoroBreakMinutes=12", breakVal == "12");

            CheckThrows<ArgumentOutOfRangeException>("Invalid PomodoroWorkMinutes=40 rejected", delegate
            {
                adminSvc.UpdateConfiguration("PomodoroWorkMinutes", "40", adminUserId);
            });
            CheckThrows<ArgumentException>("Modifying PomodoroTotalMinutes away from 60 rejected", delegate
            {
                adminSvc.UpdateConfiguration("PomodoroTotalMinutes", "55", adminUserId);
            });

            // 4. Master password setup, change, and gated daily work log edits
            Check("Master password initially not set", !adminSvc.IsMasterPasswordSet());
            CheckThrows<InvalidOperationException>("Daily log edit blocked before Master Password is set", delegate
            {
                adminSvc.EditDailyPerformanceWithMasterPassword(empId, DateTime.Today, 5, 0, "Adjustment", "AnyPass", adminUserId);
            });

            string master1 = "MasterKey#2026";
            string master2 = "MasterKey#2027";
            adminSvc.SetMasterPassword(master1, "", adminUserId);
            Check("Master password configured (hashed)", adminSvc.IsMasterPasswordSet());

            string storedMasterHash = Convert.ToString(DbHelper.ExecuteScalar(DatabaseService.ConnectionString,
                "SELECT MasterPasswordHash FROM CompanyInfo ORDER BY Id LIMIT 1"));
            Check("Master password is not stored in plaintext",
                !string.IsNullOrEmpty(storedMasterHash) && storedMasterHash != master1 && storedMasterHash.Split(':').Length == 3);

            CheckThrows<UnauthorizedAccessException>("Changing master password with wrong current password fails", delegate
            {
                adminSvc.SetMasterPassword(master2, "WrongCurrent", adminUserId);
            });
            adminSvc.SetMasterPassword(master2, master1, adminUserId);

            CheckThrows<UnauthorizedAccessException>("Daily log edit with wrong master password rejected", delegate
            {
                adminSvc.EditDailyPerformanceWithMasterPassword(empId, DateTime.Today, 4, 1, "Correction", master1, adminUserId);
            });

            adminSvc.EditDailyPerformanceWithMasterPassword(empId, DateTime.Today, 4.5, 0.5, "Power outage adjustment", master2, adminUserId);
            dynamic dailyRow = DbHelper.QueryFirstOrDefault(DatabaseService.ConnectionString,
                "SELECT WorkHours, WastedHours, PerformanceScore FROM DailyPerformanceSummary WHERE EmployeeId = @id AND PerformanceDate = @d",
                new { id = empId, d = DateTime.Today.ToString("yyyy-MM-dd") });
            Check("Daily work log updated with valid master password (4.5 / 5.0 = 90%)",
                dailyRow != null && Math.Abs(Convert.ToDouble(dailyRow.PerformanceScore) - 90.0) < 0.01);

            // 5. Reward points adjustment gated by Master Password (isolated from Career/File points)
            CheckThrows<UnauthorizedAccessException>("Reward adjustment with wrong master password blocked", delegate
            {
                adminSvc.AdjustRewardPoints(empId, 75, "Quarter bonus", "WrongMaster", adminUserId, dataDir);
            });

            int adjId = adminSvc.AdjustRewardPoints(empId, 75, "Quarter bonus", master2, adminUserId, dataDir);
            Check("Reward adjustment succeeded with master password", adjId > 0);

            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            dynamic pts = taskSvc.GetEmployeePointSummary(empId);
            Check("Reward points go only to RewardPoints (0 File, 0 Career)",
                Convert.ToInt32(pts.RewardPoints) == 75
                && Convert.ToInt32(pts.FilePoints) == 0
                && Convert.ToInt32(pts.CareerPoints) == 0);

            // 6. Audit logs and MasterPasswordLogs never expose master password plaintext
            List<dynamic> auditLogs = adminSvc.GetAuditLogs(adminUserId, "", 100);
            List<dynamic> masterLogs = adminSvc.GetMasterPasswordLogs(adminUserId, 100);
            Check("AuditLog and MasterPasswordLog populated", auditLogs.Count >= 4 && masterLogs.Count >= 4);

            long leaked = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, @"
                SELECT
                    (SELECT COUNT(*) FROM AuditLog WHERE NewValues LIKE @p1 OR OldValues LIKE @p1 OR NewValues LIKE @p2 OR OldValues LIKE @p2)
                    + (SELECT COUNT(*) FROM MasterPasswordLog WHERE Reason LIKE @p1 OR Reason LIKE @p2)",
                new { p1 = "%" + master1 + "%", p2 = "%" + master2 + "%" });
            Check("Master passwords never appear in AuditLog or MasterPasswordLog", leaked == 0);

            // 7. Migration 006 & 300x300 Company Logo validation and RBAC
            Check("Migration 006 applied",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM SchemaVersion WHERE Version = 6") == 1);

            string validPng300 = BuildMinimalPngHeaderBase64(300, 300);
            string wrongPng100 = BuildMinimalPngHeaderBase64(100, 100);

            CheckThrows<UnauthorizedAccessException>("Employee blocked from updating company logo", delegate
            {
                adminSvc.SaveCompanyLogo(validPng300, empUserId);
            });
            CheckThrows<ArgumentException>("Non-300x300 PNG logo rejected", delegate
            {
                adminSvc.SaveCompanyLogo(wrongPng100, adminUserId);
            });
            CheckThrows<ArgumentException>("Invalid non-PNG Base64 logo rejected", delegate
            {
                adminSvc.SaveCompanyLogo("not-valid-base64!!!", adminUserId);
            });

            adminSvc.SaveCompanyLogo(validPng300, adminUserId);
            Check("Valid 300x300 PNG logo saved and retrieved", adminSvc.GetCompanyLogoBase64() == validPng300);

            adminSvc.SaveCompanyLogo(string.Empty, adminUserId);
            Check("Company logo cleared cleanly", string.IsNullOrEmpty(adminSvc.GetCompanyLogoBase64()));
        }

        private static string BuildMinimalPngHeaderBase64(int width, int height)
        {
            byte[] header = new byte[24];
            header[0] = 0x89; header[1] = 0x50; header[2] = 0x4E; header[3] = 0x47;
            header[4] = 0x0D; header[5] = 0x0A; header[6] = 0x1A; header[7] = 0x0A;
            header[12] = (byte)'I'; header[13] = (byte)'H'; header[14] = (byte)'D'; header[15] = (byte)'R';
            header[16] = (byte)((width >> 24) & 0xFF);
            header[17] = (byte)((width >> 16) & 0xFF);
            header[18] = (byte)((width >> 8) & 0xFF);
            header[19] = (byte)(width & 0xFF);
            header[20] = (byte)((height >> 24) & 0xFF);
            header[21] = (byte)((height >> 16) & 0xFF);
            header[22] = (byte)((height >> 8) & 0xFF);
            header[23] = (byte)(height & 0xFF);
            return Convert.ToBase64String(header);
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
