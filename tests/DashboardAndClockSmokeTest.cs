using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class DashboardAndClockSmokeTest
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
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            string dbPath = Path.Combine(dataDir, "local_user.db");

            if (File.Exists(dbPath))
                File.Delete(dbPath);

            DatabaseService.Initialize();

            Check("Migration 007 applied",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM SchemaVersion WHERE Version = 7") == 1);

            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Freight", "Admin Boss", "admin", "MD", "01700000000", "admin@acme.com", "AdminPass123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-900", "Rashed", "Khan", "rashed@acme.com", "", null, "Executive", DateTime.Today, "");
            var userSvc = new UserService(DatabaseService.ConnectionString);
            int empUserId = userSvc.CreateUser(empId, "rashed", "UserPass123", "Employee");

            // 1. Clock Integrity checks (online match, mismatch misconduct, offline monotonic, rollback)
            DateTime baseUtc = new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);
            var clockOkSvc = new ClockIntegrityService(DatabaseService.ConnectionString, delegate { return (DateTime?)baseUtc.AddSeconds(10); });
            ClockCheckResult verified = clockOkSvc.VerifyClock(empUserId, baseUtc);
            Check("Clock verified when system matches online UTC", verified.Status == "Verified" && !verified.IsTampered);

            var clockMismatchSvc = new ClockIntegrityService(DatabaseService.ConnectionString, delegate { return (DateTime?)baseUtc.AddMinutes(20); });
            ClockCheckResult mismatch = clockMismatchSvc.VerifyClock(empUserId, baseUtc);
            Check("Clock mismatch detected when skew > MaxClockSkewMinutes",
                mismatch.Status == "ClockMismatch" && mismatch.IsTampered);

            var clockOfflineSvc = new ClockIntegrityService(DatabaseService.ConnectionString, delegate { return (DateTime?)null; });
            ClockCheckResult offline = clockOfflineSvc.VerifyClock(empUserId, baseUtc.AddMinutes(1));
            Check("Offline mode uses monotonic check cleanly",
                offline.Status == "OfflineMonotonicOk" && !offline.IsTampered);

            ClockCheckResult rollback = clockOfflineSvc.VerifyClock(empUserId, baseUtc.AddMinutes(-15));
            Check("Clock rollback behind monotonic watermark detected",
                rollback.Status == "ClockRollback" && rollback.IsTampered);

            Check("Tamper alerts recorded in ClockCheckLogs and AuditLog",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM ClockCheckLogs") == 4
                && DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM AuditLog WHERE Action = 'CLOCK_TAMPER_DETECTED'") == 2);

            // 2. Remaining time & custom task with custom sub-tasks
            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            int tplId = tplSvc.CreateTemplate("Air Import", "Air import steps", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "Docs", StandardTimeMinutes = 25, SortOrder = 1 },
                new StandardSubTask { SubTaskName = "Delivery", StandardTimeMinutes = 35, SortOrder = 2 }
            });

            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            int stdTaskId = taskSvc.CreateTaskFromTemplate(tplId, empId, "AWB-777", false);

            List<dynamic> tasksBefore = taskSvc.GetTasksByEmployee(empId);
            Check("Pending task shows RemainingTimeMinutes = 60",
                tasksBefore.Count == 1 && Convert.ToInt32(tasksBefore[0].RemainingTimeMinutes) == 60);

            List<dynamic> subs = taskSvc.GetSubTasks(stdTaskId);
            taskSvc.CompleteSubTask(Convert.ToInt32(subs[0].Id), empId, 25);

            List<dynamic> tasksAfterSub = taskSvc.GetTasksByEmployee(empId);
            Check("After 25m sub-task, RemainingTimeMinutes = 35",
                Convert.ToInt32(tasksAfterSub[0].RemainingTimeMinutes) == 35);

            taskSvc.CompleteTask(stdTaskId, empId, 55, false);
            List<dynamic> tasksDone = taskSvc.GetTasksByEmployee(empId);
            Check("Completed task shows RemainingTimeMinutes = 0",
                Convert.ToInt32(tasksDone[0].RemainingTimeMinutes) == 0);

            int customTaskId = taskSvc.CreateCustomTaskWithSubTasks(empId, "Office Admin Cleanup", "", new List<string> { "Sort files", "Archive" });
            Check("Custom task with sub-tasks created", customTaskId > 0 && taskSvc.GetSubTasks(customTaskId).Count == 2);
            taskSvc.CompleteTask(customTaskId, empId, 20, false);

            dynamic pts = taskSvc.GetEmployeePointSummary(empId);
            Check("Custom task with sub-tasks yields 0 extra Career/File points",
                Convert.ToInt32(pts.CareerPoints) == 5 && Convert.ToInt32(pts.FilePoints) == 5);

            // 3. Admin user list overview & user detail breakdown matrix
            var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
            perfSvc.EvaluateAndRecordDailyPerformance(empId, DateTime.Today, 0);

            List<dynamic> adminUsers = empSvc.GetAdminUserListOverview();
            Check("AdminUserListOverview returns both Admin and Employee", adminUsers.Count >= 2);

            var reportSvc = new ReportService(DatabaseService.ConnectionString);
            dynamic hdr = reportSvc.GetEmployeeDetailHeader(empId);
            List<dynamic> matrix = reportSvc.GetEmployeeTaskBreakdownMatrix(empId);
            Check("User detail header shows TotalFiles = 1", hdr != null && Convert.ToInt32(hdr.TotalFiles) == 1);
            Check("User detail breakdown matrix includes Air Import and Custom Task",
                matrix.Count >= 2 && Convert.ToInt32(matrix[0].TotalCount) >= 1);

            // 4. Animal emoji display & weekly achievement summary
            string emoji;
            string title;
            string tagline;
            perfSvc.GetAnimalDisplayInfo(115, out emoji, out title, out tagline);
            Check("Animal display returns Dragon emoji & tagline",
                !string.IsNullOrEmpty(emoji) && title == "Dragon" && tagline == "Benchmark Breaker");

            dynamic weekly = perfSvc.GetWeeklyAchievementSummary(empId);
            Check("Weekly summary counts completed tasks", Convert.ToInt32(weekly.WeeklyCompletedTasks) >= 2);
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
