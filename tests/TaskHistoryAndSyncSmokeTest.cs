using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class TaskHistoryAndSyncSmokeTest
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
            string syncDir = Path.Combine(baseDir, "sync_test");

            if (File.Exists(dbPath))
                File.Delete(dbPath);
            if (Directory.Exists(syncDir))
                Directory.Delete(syncDir, true);
            Directory.CreateDirectory(syncDir);

            DatabaseService.Initialize();
            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Global", "Admin Boss", "admin", "MD", "01700000000", "admin@acme.com", "AdminPass123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-888", "Farhana", "Akter", "farhana@acme.com", "", null, "Officer", DateTime.Today, "");

            // 1. HolidayService validation check
            var holSvc = new HolidayService(DatabaseService.ConnectionString);
            CheckThrows<ArgumentException>("Empty holiday title rejected", delegate
            {
                holSvc.AddHoliday(DateTime.Today, "   ", false, true);
            });

            // 2. Create and complete standard + custom tasks, award achievement, evaluate daily performance
            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            int tplId = tplSvc.CreateTemplate("Sea FCL Import", "FCL steps", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "BL Check", StandardTimeMinutes = 40, SortOrder = 1 }
            });

            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            int tStd = taskSvc.CreateTaskFromTemplate(tplId, empId, "FCL-2026-11", false);
            taskSvc.CompleteTask(tStd, empId, 20, false);

            int tCustom = taskSvc.CreateCustomTaskWithSubTasks(empId, "Client Follow-up Call", "", new List<string> { "Call", "Log" });
            taskSvc.CompleteTask(tCustom, empId, 15, false);

            var achSvc = new AchievementService(DatabaseService.ConnectionString);
            string badge = achSvc.EvaluateAndAwardEarlyCompletion(empId, 40, 20);
            Check("50% early completion awards Sword of Speed", badge == "Sword of Speed");

            var perfSvc = new PerformanceService(DatabaseService.ConnectionString);
            perfSvc.EvaluateAndRecordDailyPerformance(empId, DateTime.Today, 0);

            // 3. TaskCompletionHistory period & search filtering
            List<dynamic> allHist = taskSvc.GetTaskCompletionHistory(empId, "All", "");
            Check("GetTaskCompletionHistory All returns 2 completions", allHist.Count == 2);

            List<dynamic> filteredHist = taskSvc.GetTaskCompletionHistory(empId, "Today", "FCL-2026");
            Check("GetTaskCompletionHistory search by FileRef returns 1 completion",
                filteredHist.Count == 1 && Convert.ToString(filteredHist[0].FileReferenceNumber) == "FCL-2026-11");

            List<dynamic> noneHist = taskSvc.GetTaskCompletionHistory(empId, "Today", "NO-MATCH-XYZ");
            Check("GetTaskCompletionHistory non-matching search returns 0", noneHist.Count == 0);

            // 4. Export full employee task history package (completions + ledger + achievements + daily performance)
            var ieSvc = new ImportExportService(DatabaseService.ConnectionString, dataDir);
            string pkgFile = Path.Combine(syncDir, "farhana_history.ppme");
            string masterPass = "SyncMaster#2026";

            ieSvc.ExportEmployeePackage(pkgFile, masterPass, empId, adminUserId);
            ImportPreviewResult preview = ieSvc.InspectImportPackage(pkgFile, masterPass);
            Check("Employee package inspects with all records (completions + ledger + achievement + daily perf)",
                preview.PackageType == "EmployeePackage" && preview.TotalIncomingItems >= 5);

            // Re-import into same originating DB -> deduplication/skip skips all items without duplicating anything
            ImportExecutionResult repeatRes = ieSvc.ExecuteImportPackage(
                pkgFile, masterPass, ImportConflictResolution.Skip, adminUserId);
            Check("Repeat import into originating DB skips all items cleanly",
                repeatRes.Status == "Success" && (repeatRes.DuplicatesSkipped + repeatRes.ConflictsSkipped) >= 6 && repeatRes.RecordsApplied == 0);

            // Simulate fresh target Admin DB by removing EMP-888's task/performance rows in FK order and importing!
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM ImportedTransactions");
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM AchievementHistory WHERE EmployeeId = @e", new { e = empId });
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM DailyPerformanceSummary WHERE EmployeeId = @e", new { e = empId });
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM PointLedger WHERE EmployeeId = @e", new { e = empId });
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM TaskCompletions WHERE EmployeeId = @e", new { e = empId });
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM SubTaskInstances WHERE TaskId IN (SELECT Id FROM Tasks WHERE AssignedToEmployeeId = @e)", new { e = empId });
            DbHelper.Execute(DatabaseService.ConnectionString, "DELETE FROM Tasks WHERE AssignedToEmployeeId = @e", new { e = empId });

            ImportExecutionResult freshAdminImport = ieSvc.ExecuteImportPackage(
                pkgFile, masterPass, ImportConflictResolution.Merge, adminUserId);
            Check("Admin imports employee task history into clean records (completions + ledger + achievement + daily perf)",
                freshAdminImport.Status == "Success"
                && taskSvc.GetTaskCompletionHistory(empId, "All", "").Count == 2
                && achSvc.GetTotalMedalCount(empId) == 1
                && perfSvc.GetPerformanceReport(empId, "ThisYear").Count == 1);

            // Second import into Admin DB -> ImportedTransactions blocks all duplicates
            ImportExecutionResult secondAdminImport = ieSvc.ExecuteImportPackage(
                pkgFile, masterPass, ImportConflictResolution.Merge, adminUserId);
            Check("Second Admin import skips all duplicates via ImportedTransactions",
                secondAdminImport.Status == "Success" && secondAdminImport.RecordsApplied == 0 && secondAdminImport.DuplicatesSkipped >= 6);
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
