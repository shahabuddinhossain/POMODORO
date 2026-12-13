using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;
using POMODORO.PPMS.Infrastructure;

namespace POMODORO.PPMS.Tests
{
    internal static class AllRequirementsSmokeTest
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

            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Logistics", "Admin Lead", "admin", "Director", "01700000001", "admin@acme.com", "AdminPass123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-501", "Nadia", "Rahman", "nadia@acme.com", "01700000002", null, "Coordinator", DateTime.Today, "E1");
            var userSvc = new UserService(DatabaseService.ConnectionString);
            int empUserId = userSvc.CreateUser(empId, "nadia", "UserPass123", "Employee");

            // 1. Time Zone selector + local/online display conversion
            DateTime utcNow = new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc);
            var clockSvc = new ClockIntegrityService(DatabaseService.ConnectionString, delegate { return (DateTime?)utcNow.AddSeconds(5); });
            clockSvc.SetSelectedTimeZone("UTC");
            TimeZoneInfo tzUtc = clockSvc.GetSelectedTimeZone();
            Check("SetSelectedTimeZone persists UTC", tzUtc.Id == "UTC");

            TimeZoneInfo bst = FindTimeZoneOrFallback("Bangladesh Standard Time", "Asia/Dhaka", TimeZoneInfo.Utc);
            clockSvc.SetSelectedTimeZone(bst.Id);
            TimeZoneInfo loadedTz = clockSvc.GetSelectedTimeZone();
            Check("GetSelectedTimeZone loads saved zone", loadedTz.Id == bst.Id);

            ClockCheckResult tzCheck = clockSvc.VerifyClock(empUserId, utcNow);
            DateTime expectedLocal = TimeZoneInfo.ConvertTimeFromUtc(utcNow, bst);
            Check("VerifyClock populates DisplayLocalTime and DisplayOnlineTime in selected TZ",
                tzCheck.Status == "Verified"
                && tzCheck.TimeZoneId == bst.Id
                && tzCheck.DisplayLocalTime == expectedLocal
                && tzCheck.DisplayOnlineTime.HasValue
                && tzCheck.DisplayOnlineTime.Value == TimeZoneInfo.ConvertTimeFromUtc(utcNow.AddSeconds(5), bst));

            // 2. Custom Task required minutes + non-countable points + reporting completion times
            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            int customTaskId = taskSvc.CreateCustomTaskWithSubTasks(
                empId,
                "Client Status Briefing",
                "CUST-2026-01",
                25,
                new List<string> { "Prepare notes", "Send summary" });

            List<dynamic> empTasks = taskSvc.GetTasksByEmployee(empId);
            Check("Custom task stores required minutes as StandardTimeMinutes",
                empTasks.Count == 1
                && Convert.ToInt32(empTasks[0].Id) == customTaskId
                && Convert.ToInt32(empTasks[0].StandardTimeMinutes) == 25);

            taskSvc.CompleteTask(customTaskId, empId, 20, false);

            dynamic ptSummary = taskSvc.GetEmployeePointSummary(empId);
            Check("Custom task generates 0 Career and 0 File points",
                Convert.ToInt32(ptSummary.CareerPoints) == 0 && Convert.ToInt32(ptSummary.FilePoints) == 0);

            var reportSvc = new ReportService(DatabaseService.ConnectionString);
            List<dynamic> breakdown = reportSvc.GetEmployeeTaskBreakdownMatrix(empId);
            bool foundCustomRow = false;
            foreach (dynamic row in breakdown)
            {
                if (Convert.ToString(row.Kind) == "Custom (Non-Countable)"
                    && Convert.ToInt32(row.TotalRequiredMinutes) == 25
                    && Convert.ToInt32(row.TotalCompletionMinutes) == 20)
                {
                    foundCustomRow = true;
                    break;
                }
            }
            Check("Breakdown report lists custom task with Required 25m and Completion 20m", foundCustomRow);

            List<dynamic> history = taskSvc.GetTaskCompletionHistory(empId, "All", "Briefing");
            Check("Task completion history includes custom task completion time",
                history.Count == 1
                && Convert.ToInt32(history[0].StandardTimeMinutes) == 25
                && Convert.ToInt32(history[0].ActualTimeMinutes) == 20
                && Convert.ToInt32(history[0].PointsEarned) == 0);

            // Also verify mixed report with a standard task shows all completion times
            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            int tplId = tplSvc.CreateTemplate("Air Export", "Export flow", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "AWB Check", StandardTimeMinutes = 30, SortOrder = 1 }
            });
            int stdTaskId = taskSvc.CreateTaskFromTemplate(tplId, empId, "EXP-88", false);
            taskSvc.CompleteTask(stdTaskId, empId, 24, false);

            List<dynamic> fullBreakdown = reportSvc.GetEmployeeTaskBreakdownMatrix(empId);
            int totalReqAll = 0;
            int totalActAll = 0;
            foreach (dynamic row in fullBreakdown)
            {
                totalReqAll += Convert.ToInt32(row.TotalRequiredMinutes);
                totalActAll += Convert.ToInt32(row.TotalCompletionMinutes);
            }
            Check("Detailed breakdown totals include both Standard and Custom completion times",
                fullBreakdown.Count == 2 && totalReqAll == 55 && totalActAll == 44);

            // 3. Admin Medals & Designation Emojis + RBAC guard
            var adminSvc = new AdminService(DatabaseService.ConnectionString);
            bool nonAdminBlocked = false;
            try
            {
                adminSvc.UpdateEmployeeDesignationAndEmoji(empId, "Manager", "M1", empUserId);
            }
            catch (UnauthorizedAccessException)
            {
                nonAdminBlocked = true;
            }
            Check("Non-admin cannot update designation/emoji (RBAC)", nonAdminBlocked);

            adminSvc.UpdateEmployeeDesignationAndEmoji(empId, "Senior Coordinator", "\U0001F396", adminUserId);
            dynamic updatedEmp = empSvc.GetEmployeeStatistics(empId);
            Check("Admin updates employee designation and emoji",
                updatedEmp != null
                && Convert.ToString(updatedEmp.Designation) == "Senior Coordinator"
                && Convert.ToString(updatedEmp.Emoji) == "\U0001F396");

            bool nonAdminMedalBlocked = false;
            try
            {
                adminSvc.SaveAchievementDefinition(null, "Speed Star", "Gold", 15, "Test", empUserId);
            }
            catch (UnauthorizedAccessException)
            {
                nonAdminMedalBlocked = true;
            }
            Check("Non-admin cannot create/edit medal definitions (RBAC)", nonAdminMedalBlocked);

            int medalId = adminSvc.SaveAchievementDefinition(null, "Zero Defect Star", "Gold", 20, "Zero rework month", adminUserId);
            List<dynamic> medals = adminSvc.GetAllAchievements(adminUserId);
            bool foundMedal = false;
            foreach (dynamic m in medals)
            {
                if (Convert.ToInt32(m.Id) == medalId && Convert.ToString(m.AchievementName) == "Zero Defect Star")
                {
                    foundMedal = true;
                    break;
                }
            }
            Check("Admin saves and queries achievement medal definition", foundMedal);

            bool grantedFirst = adminSvc.GrantEmployeeMedal(empId, medalId, adminUserId);
            bool grantedDuplicate = adminSvc.GrantEmployeeMedal(empId, medalId, adminUserId);
            Check("Admin grants permanent medal once and prevents duplicate grant",
                grantedFirst && !grantedDuplicate);

            long auditCount = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                "SELECT COUNT(*) FROM AuditLog WHERE Action IN ('UPDATE_DESIGNATION_EMOJI', 'SAVE_MEDAL_DEFINITION', 'GRANT_MEDAL')");
            Check("Designation/emoji and medal changes recorded in AuditLog", auditCount == 3);

            // 4. Desktop Idle Auto-Pause Guard
            var pomoSvc = new PomodoroService(DatabaseService.ConnectionString);
            Check("IdleTimeoutMinutes defaults to 5 minutes", pomoSvc.GetIdleTimeoutMinutes() == 5);
            Check("ShouldAutoPauseOnIdle triggers at >= timeout*60 and respects disable(0)",
                !pomoSvc.ShouldAutoPauseOnIdle(299, 5)
                && pomoSvc.ShouldAutoPauseOnIdle(300, 5)
                && !pomoSvc.ShouldAutoPauseOnIdle(600, 0));

            bool invalidIdleRejected = false;
            try
            {
                adminSvc.UpdateConfiguration("IdleTimeoutMinutes", "999", adminUserId);
            }
            catch (ArgumentOutOfRangeException)
            {
                invalidIdleRejected = true;
            }
            Check("Out-of-range IdleTimeoutMinutes=999 rejected", invalidIdleRejected);

            adminSvc.UpdateConfiguration("IdleTimeoutMinutes", "10", adminUserId);
            Check("Admin updates IdleTimeoutMinutes=10", pomoSvc.GetIdleTimeoutMinutes() == 10);
            Check("UserActivityMonitor.GetIdleSeconds returns non-negative count", UserActivityMonitor.GetIdleSeconds() >= 0);

            // 5. CSV / HTML Report Export formatting & escaping
            var csvHeaders = new List<string> { "Task", "Minutes", "Notes" };
            var csvRows = new List<IList<string>>
            {
                new List<string> { "AWB, \"Express\"", "20", "<script>alert(1)</script>" }
            };
            string csvText = ReportService.BuildCsvReport("Daily Report", csvHeaders, csvRows, "Total: 20m");
            Check("CSV report properly escapes commas and quotes",
                csvText.Contains("\"AWB, \"\"Express\"\"\"") && csvText.Contains("Total: 20m"));

            string htmlText = ReportService.BuildHtmlReport("Daily Report", "Acme Logistics", csvHeaders, csvRows, "Total: 20m");
            Check("HTML report encodes unsafe characters and renders table/print CSS",
                !htmlText.Contains("<script>alert(1)</script>")
                && htmlText.Contains("&lt;script&gt;alert(1)&lt;/script&gt;")
                && htmlText.Contains("@media print")
                && htmlText.Contains("Acme Logistics"));

            // 6. Shift-Start / Shift-End Readiness Toasts
            var schedSvc = new WeekdayScheduleService(DatabaseService.ConnectionString);
            schedSvc.SetDaySchedule((int)DayOfWeek.Monday, 300, true);
            schedSvc.SetShift((int)DayOfWeek.Monday, 1, "09:00", "12:00");
            var notifSvc = new SmartNotificationService(DatabaseService.ConnectionString);
            var shiftMarkers = new HashSet<string>();

            DateTime monStart = new DateTime(2026, 12, 14, 8, 57, 0); // Monday near 09:00
            SmartNotificationAlert shiftStartAlert = notifSvc.EvaluateShiftBoundaryNotification(empId, monStart, shiftMarkers);
            SmartNotificationAlert shiftDupAlert = notifSvc.EvaluateShiftBoundaryNotification(empId, new DateTime(2026, 12, 14, 9, 1, 0), shiftMarkers);
            Check("Shift start readiness alert fires once within boundary window",
                shiftStartAlert != null
                && shiftStartAlert.NotificationType == "ShiftBoundary"
                && shiftStartAlert.Title.Contains("Shift 1")
                && shiftDupAlert == null);

            DateTime monEnd = new DateTime(2026, 12, 14, 11, 58, 0); // Monday near 12:00
            SmartNotificationAlert shiftEndAlert = notifSvc.EvaluateShiftBoundaryNotification(empId, monEnd, shiftMarkers);
            Check("Shift end wrap-up readiness alert fires near shift end",
                shiftEndAlert != null && shiftEndAlert.Title.Contains("Wrap-Up"));

            schedSvc.SetDaySchedule((int)DayOfWeek.Friday, 0, false);
            SmartNotificationAlert fridayAlert = notifSvc.EvaluateShiftBoundaryNotification(
                empId, new DateTime(2026, 12, 18, 9, 0, 0), shiftMarkers);
            Check("Closed non-working day suppresses shift readiness alert", fridayAlert == null);
        }

        private static TimeZoneInfo FindTimeZoneOrFallback(string windowsId, string altId, TimeZoneInfo fallback)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(windowsId); }
            catch { }
            try { return TimeZoneInfo.FindSystemTimeZoneById(altId); }
            catch { }
            return fallback;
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
