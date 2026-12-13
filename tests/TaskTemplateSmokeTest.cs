using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class TaskTemplateSmokeTest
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

            // 1. Migrations & seeding
            Check("Migration 002 applied",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM SchemaVersion WHERE Version = 2") == 1);
            Check("TaskCategories seeded",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM TaskCategories WHERE IsDeleted = 0") >= 2);
            Check("Standard and custom TaskTypes seeded",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = 1") >= 1
                && DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = 0") >= 1);

            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Freight", "Admin User", "admin", "Manager", "01700000000", "admin@example.com", "Secret123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int emp1Id = empSvc.CreateEmployee("EMP-001", "Alice", "Rahman", "alice@example.com", "", null, "Executive", DateTime.Today, "");
            int emp2Id = empSvc.CreateEmployee("EMP-002", "Bob", "Karim", "bob@example.com", "", null, "Executive", DateTime.Today, "");

            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            var taskSvc = new TaskService(DatabaseService.ConnectionString);

            // 2. Invalid template inputs rejected
            CheckThrows<ArgumentException>("Empty template name rejected", delegate
            {
                tplSvc.CreateTemplate("  ", "", null, adminUserId, new List<StandardSubTask>
                {
                    new StandardSubTask { SubTaskName = "Step 1", StandardTimeMinutes = 10, SortOrder = 1 }
                });
            });

            CheckThrows<ArgumentException>("Template with no sub-tasks rejected", delegate
            {
                tplSvc.CreateTemplate("Empty Steps", "", null, adminUserId, new List<StandardSubTask>());
            });

            CheckThrows<ArgumentException>("Sub-task with 0 minutes rejected", delegate
            {
                tplSvc.CreateTemplate("Zero Minutes", "", null, adminUserId, new List<StandardSubTask>
                {
                    new StandardSubTask { SubTaskName = "Bad Step", StandardTimeMinutes = 0, SortOrder = 1 }
                });
            });

            // 3. Create standard template
            List<dynamic> stdTypes = tplSvc.GetTaskTypes(true);
            int airImportTypeId = Convert.ToInt32(stdTypes[0].Id);

            int tplId = tplSvc.CreateTemplate("Air Import Clearance", "Standard air import flow", airImportTypeId, adminUserId,
                new List<StandardSubTask>
                {
                    new StandardSubTask { SubTaskName = "Document Check", StandardTimeMinutes = 15, SortOrder = 1 },
                    new StandardSubTask { SubTaskName = "Customs Entry", StandardTimeMinutes = 25, SortOrder = 2 }
                });

            Check("Standard template created", tplId > 0);
            StandardTemplate loadedTpl = tplSvc.GetTemplateWithSubTasks(tplId);
            Check("Template loads with 2 sub-tasks", loadedTpl != null && loadedTpl.SubTasks.Count == 2);
            Check("Template creation logged in AuditLog",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM AuditLog WHERE Action = 'CREATE_TEMPLATE'") == 1);

            CheckThrows<InvalidOperationException>("Duplicate template name rejected (case-insensitive)", delegate
            {
                tplSvc.CreateTemplate("air import clearance", "", airImportTypeId, adminUserId,
                    new List<StandardSubTask>
                    {
                        new StandardSubTask { SubTaskName = "Step", StandardTimeMinutes = 10, SortOrder = 1 }
                    });
            });

            // 4. File-reference task loading & sub-task completion
            CheckThrows<ArgumentException>("Template task requires file reference number", delegate
            {
                taskSvc.CreateTaskFromTemplate(tplId, emp1Id, "   ", false);
            });

            int taskId = taskSvc.CreateTaskFromTemplate(tplId, emp1Id, "AWB-1001", false);
            Check("Task created from template", taskId > 0);
            List<dynamic> subInstances = taskSvc.GetSubTasks(taskId);
            Check("Sub-task instances created for task", subInstances.Count == 2);

            int sub1Id = Convert.ToInt32(subInstances[0].Id);
            int sub2Id = Convert.ToInt32(subInstances[1].Id);

            // Ownership / permission check on sub-task
            CheckThrows<InvalidOperationException>("Another employee cannot complete sub-task", delegate
            {
                taskSvc.CompleteSubTask(sub1Id, emp2Id, 12);
            });

            Check("Sub-task 1 completed", taskSvc.CompleteSubTask(sub1Id, emp1Id, 12));
            Check("Sub-task 2 completed", taskSvc.CompleteSubTask(sub2Id, emp1Id, 18));

            // 5. Complete standard task -> awards File + Career points
            CheckThrows<InvalidOperationException>("Another employee cannot complete parent task", delegate
            {
                taskSvc.CompleteTask(taskId, emp2Id, 30, false);
            });

            Check("Standard task completed", taskSvc.CompleteTask(taskId, emp1Id, 30, false));

            dynamic summary1 = taskSvc.GetEmployeePointSummary(emp1Id);
            Check("Standard task awards Career Points (30/10 = 3)", Convert.ToInt32(summary1.CareerPoints) == 3);
            Check("Standard task awards Earned File Points (30/10 = 3)", Convert.ToInt32(summary1.FilePoints) == 3);

            // 6. Historical preservation when updating/deleting template
            tplSvc.UpdateTemplate(tplId, "Air Import Clearance v2", "Updated steps", airImportTypeId, adminUserId,
                new List<StandardSubTask>
                {
                    new StandardSubTask { SubTaskName = "Pre-Alert", StandardTimeMinutes = 10, SortOrder = 1 },
                    new StandardSubTask { SubTaskName = "Document Check", StandardTimeMinutes = 15, SortOrder = 2 },
                    new StandardSubTask { SubTaskName = "Customs Entry", StandardTimeMinutes = 25, SortOrder = 3 }
                });
            Check("Historical SubTaskInstances preserved after template update", taskSvc.GetSubTasks(taskId).Count == 2);

            // 7. Duplicate completion & duplicate creation prohibited
            CheckThrows<InvalidOperationException>("Re-completing already completed task blocked", delegate
            {
                taskSvc.CompleteTask(taskId, emp1Id, 30, false);
            });

            CheckThrows<InvalidOperationException>("Duplicate non-rework template task for same file blocked", delegate
            {
                taskSvc.CreateTaskFromTemplate(tplId, emp1Id, "awb-1001", false);
            });

            int manualDupTaskId = taskSvc.CreateTask(airImportTypeId, emp1Id, "AWB-1001", 40);
            CheckThrows<InvalidOperationException>("Duplicate standard task completion via CreateTask blocked", delegate
            {
                taskSvc.CompleteTask(manualDupTaskId, emp1Id, 40, false);
            });

            // 8. Rework generates zero points
            int reworkTaskId = taskSvc.CreateTaskFromTemplate(tplId, emp1Id, "AWB-1001", true);
            Check("Rework task allowed for completed file", reworkTaskId > 0);
            Check("Rework task completed", taskSvc.CompleteTask(reworkTaskId, emp1Id, 25, true));

            dynamic summaryAfterRework = taskSvc.GetEmployeePointSummary(emp1Id);
            Check("Rework generates 0 Career Points", Convert.ToInt32(summaryAfterRework.CareerPoints) == 3);
            Check("Rework generates 0 File Points", Convert.ToInt32(summaryAfterRework.FilePoints) == 3);

            // 9. Custom task generates zero career/file points
            int customTaskId = taskSvc.CreateCustomTask(emp1Id, "Team meeting notes", "");
            Check("Custom task created", customTaskId > 0);
            Check("Custom task completed", taskSvc.CompleteTask(customTaskId, emp1Id, 45, false));

            dynamic summaryAfterCustom = taskSvc.GetEmployeePointSummary(emp1Id);
            Check("Custom task generates 0 Career Points", Convert.ToInt32(summaryAfterCustom.CareerPoints) == 3);
            Check("Custom task generates 0 File Points", Convert.ToInt32(summaryAfterCustom.FilePoints) == 3);

            // 10. Soft-delete template preserves existing task history
            tplSvc.DeleteTemplate(tplId, adminUserId);
            Check("Deleted template hidden from active list", tplSvc.GetAllTemplates().Count == 0);
            Check("Completed tasks remain intact after template delete", taskSvc.GetTasksByEmployee(emp1Id).Count >= 3);

            // 11. Transaction atomicity on invalid employee FK
            long tasksBefore = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM Tasks");
            long subsBefore = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM SubTaskInstances");

            int tpl2Id = tplSvc.CreateTemplate("Sea FCL Export", "", airImportTypeId, adminUserId,
                new List<StandardSubTask>
                {
                    new StandardSubTask { SubTaskName = "Booking", StandardTimeMinutes = 20, SortOrder = 1 }
                });
            bool rolledBack = false;
            try
            {
                taskSvc.CreateTaskFromTemplate(tpl2Id, 999999, "SEA-2001", false);
            }
            catch (Exception)
            {
                rolledBack = true;
            }
            long tasksAfter = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM Tasks");
            long subsAfter = DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM SubTaskInstances");
            Check("Failed CreateTaskFromTemplate rolls back without partial rows",
                rolledBack && tasksBefore == tasksAfter && subsBefore == subsAfter);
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
