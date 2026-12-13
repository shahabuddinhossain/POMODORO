using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class PomodoroPerformanceSmokeTest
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

            // 1. Migration 003 & rank/achievement seed checks
            Check("Migration 003 applied",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM SchemaVersion WHERE Version = 3") == 1);
            Check("7 AnimalRanks seeded",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM AnimalRanks") == 7);
            Check("5 Achievements seeded (10%-50%)",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM Achievements") == 5);

            int adminUserId = DatabaseService.CreateAdministrator(
                "Acme Freight", "Admin User", "admin", "Manager", "01700000000", "admin@example.com", "Secret123");

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-100", "Tariq", "Hasan", "tariq@example.com", "", null, "Officer", DateTime.Today, "");

            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            var pomoSvc = new PomodoroService(DatabaseService.ConnectionString);
            var notifSvc = new SmartNotificationService(DatabaseService.ConnectionString);
            var achSvc = new AchievementService(DatabaseService.ConnectionString);
            var perfSvc = new PerformanceService(DatabaseService.ConnectionString);

            // 2. Crash-safe TimerSessions persistence
            int pomoId = pomoSvc.StartPomodoroCycle(empId, 50, 10, DateTime.UtcNow);
            int timerId = pomoSvc.StartTimerSession(empId, null, pomoId, 1800, DateTime.UtcNow);
            Check("TimerSession created", timerId > 0);
            Check("Heartbeat updates elapsed seconds", pomoSvc.UpdateTimerHeartbeat(timerId, empId, 420));
            Check("PauseTimerSession persists paused state", pomoSvc.PauseTimerSession(timerId, empId, 425));

            TimerSessionInfo recovered = pomoSvc.GetActiveTimerSession(empId);
            Check("Active timer recovered after simulated crash",
                recovered != null && recovered.Id == timerId && recovered.ElapsedSeconds == 425 && recovered.IsPaused);

            int timer2Id = pomoSvc.StartTimerSession(empId, null, pomoId, 1800, DateTime.UtcNow);
            Check("Starting new timer interrupts prior unfinished session",
                timer2Id > timerId && DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM TimerSessions WHERE Id = @id AND Status = 'Interrupted'", new { id = timerId }) == 1);
            Check("CompleteTimerSession marks Completed", pomoSvc.CompleteTimerSession(timer2Id, empId, 1800));

            // 3. 7-day average benchmark (excluding rework) & Dual Timer target
            int tplId = tplSvc.CreateTemplate("Air Export", "", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "AWB Prep", StandardTimeMinutes = 30, SortOrder = 1 },
                new StandardSubTask { SubTaskName = "Manifest", StandardTimeMinutes = 20, SortOrder = 2 }
            });
            StandardTemplate loadedTpl = tplSvc.GetTemplateWithSubTasks(tplId);
            int stdSub1Id = loadedTpl.SubTasks[0].Id;

            int t1 = taskSvc.CreateTaskFromTemplate(tplId, empId, "EXP-001", false);
            List<dynamic> subs1 = taskSvc.GetSubTasks(t1);
            taskSvc.CompleteSubTask(Convert.ToInt32(subs1[0].Id), empId, 20);
            taskSvc.CompleteTask(t1, empId, 40, false);

            int t2 = taskSvc.CreateTaskFromTemplate(tplId, empId, "EXP-002", false);
            List<dynamic> subs2 = taskSvc.GetSubTasks(t2);
            taskSvc.CompleteSubTask(Convert.ToInt32(subs2[0].Id), empId, 16);
            taskSvc.CompleteTask(t2, empId, 36, false);

            // Rework task with 60 min must be excluded from 7-day average
            int tRework = taskSvc.CreateTaskFromTemplate(tplId, empId, "EXP-002", true);
            List<dynamic> subsRework = taskSvc.GetSubTasks(tRework);
            taskSvc.CompleteSubTask(Convert.ToInt32(subsRework[0].Id), empId, 60);

            double avg = pomoSvc.GetSevenDaySubTaskAverageMinutes(stdSub1Id, empId);
            Check("7-day average excludes rework ((20+16)/2 = 18)", Math.Abs(avg - 18.0) < 0.01);

            int dualTarget = pomoSvc.GetDualTimerTargetMinutes(30, stdSub1Id, empId);
            Check("Dual timer uses min(Standard=30, Avg=18) = 18", dualTarget == 18);

            // 4. Work Block Packaging
            int tPending = taskSvc.CreateTaskFromTemplate(tplId, empId, "EXP-003", false);
            WorkBlockSuggestion block = pomoSvc.SuggestWorkBlock(empId, 50);
            Check("Work block packages pending sub-tasks within 50m",
                block.WorkMinutes == 50 && block.BreakMinutes == 10 && block.SubTasks.Count == 2 && block.TotalSubTaskMinutes == 50);

            // 5. Smart Notification rules (<10, 10-30, 30-60)
            var markersLt10 = new HashSet<string>();
            Check("Target <10m: no alert before completion", notifSvc.EvaluateNotification(8, 420, markersLt10) == null);
            SmartNotificationAlert lt10Alert = notifSvc.EvaluateNotification(8, 480, markersLt10);
            Check("Target <10m: alerts on completion", lt10Alert != null && lt10Alert.MarkerKey == "COMPLETE_LT10");
            Check("Target <10m: does not repeat same marker", notifSvc.EvaluateNotification(8, 485, markersLt10) == null);

            var markers10to30 = new HashSet<string>();
            SmartNotificationAlert w5 = notifSvc.EvaluateNotification(20, 15 * 60, markers10to30);
            SmartNotificationAlert tr20 = notifSvc.EvaluateNotification(20, 20 * 60, markers10to30);
            SmartNotificationAlert o30 = notifSvc.EvaluateNotification(20, 30 * 60, markers10to30);
            SmartNotificationAlert o35 = notifSvc.EvaluateNotification(20, 35 * 60, markers10to30);
            Check("Target 10-30m: 5m warning, completion, and 5m overtime after 30m",
                w5 != null && w5.MarkerKey == "WARN_5MIN"
                && tr20 != null && tr20.MarkerKey == "TARGET_REACHED"
                && o30 != null && o30.MarkerKey == "OVER_5_30"
                && o35 != null && o35.MarkerKey == "OVER_5_35");

            var markers30to60 = new HashSet<string>();
            SmartNotificationAlert w10 = notifSvc.EvaluateNotification(45, 35 * 60, markers30to60);
            SmartNotificationAlert tr45 = notifSvc.EvaluateNotification(45, 45 * 60, markers30to60);
            SmartNotificationAlert o55 = notifSvc.EvaluateNotification(45, 55 * 60, markers30to60);
            Check("Target 30-60m: 10m warning, completion, and 10m overtime",
                w10 != null && w10.MarkerKey == "WARN_10MIN"
                && tr45 != null && tr45.MarkerKey == "TARGET_REACHED"
                && o55 != null && o55.MarkerKey == "OVER_10_10");

            int notifId = notifSvc.SaveNotification(empId, timer2Id, lt10Alert.NotificationType, lt10Alert.Title, lt10Alert.Message);
            Check("Notification saved to DB", notifId > 0 && notifSvc.GetRecentNotifications(empId, 10).Count == 1);

            // 6. AchievementService fixes & early-completion permanence
            int customAchId = achSvc.CreateAchievement("Custom Pioneer", "Hero", 15, "Custom badge");
            Check("CreateAchievement returns real ID", customAchId > 0);
            Check("AwardAchievement grants once", achSvc.AwardAchievement(empId, customAchId));
            Check("AwardAchievement prevents duplicate grant", !achSvc.AwardAchievement(empId, customAchId));

            string badgeEarned = achSvc.EvaluateAndAwardEarlyCompletion(empId, 30, 12); // 60% early -> Sword of Speed
            Check("Early completion >=50% awards Sword of Speed", badgeEarned == "Sword of Speed");
            Check("Repeat >=50% does not duplicate permanent badge", achSvc.EvaluateAndAwardEarlyCompletion(empId, 30, 12) == string.Empty);
            Check("Medal count reflects permanent achievements", achSvc.GetTotalMedalCount(empId) == 2);

            // 7. Performance evaluation & rank history
            DateTime evalDay = new DateTime(2026, 12, 13); // Sunday (300m target)
            if (evalDay.ToString("yyyy-MM-dd") != DateTime.UtcNow.ToString("yyyy-MM-dd"))
            {
                // Ensure TaskCompletions date matches evalDay if UTC date differs; evaluate for UTC today
                evalDay = DateTime.UtcNow.Date;
            }
            // Set schedule for evalDay to 300m working day explicitly so weekday doesn't depend on test run date
            var schedSvc = new WeekdayScheduleService(DatabaseService.ConnectionString);
            schedSvc.SetDaySchedule((int)evalDay.DayOfWeek, 300, true);

            // t1 (50m std) + t2 (50m std) completed today = 100m / 300m = 33.33% -> Cow (<50% Low Performance)
            dynamic perf1 = perfSvc.EvaluateAndRecordDailyPerformance(empId, evalDay, 0);
            Check("Daily performance evaluates standard tasks only (100m/300m = 33.33%)",
                Math.Abs((double)perf1.PerformanceScore - 33.33) < 0.1 && (bool)perf1.IsLowPerformance && (string)perf1.AnimalTitle == "Cow");

            // Re-evaluating same day upserts cleanly (no duplicate rows)
            dynamic perf2 = perfSvc.EvaluateAndRecordDailyPerformance(empId, evalDay, 0);
            Check("Re-evaluating same day does not duplicate DailyPerformanceSummary",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate = @d",
                    new { empId = empId, d = evalDay.ToString("yyyy-MM-dd") }) == 1);

            dynamic rankSummary = perfSvc.GetEmployeeRankSummary(empId);
            Check("Rank summary tracks Career/Military/Animal ranks and medals",
                Convert.ToInt32(rankSummary.CareerPoints) > 0
                && Convert.ToString(rankSummary.CareerRank) == "Junior"
                && Convert.ToString(rankSummary.MilitaryRank) == "Recruit"
                && Convert.ToString(rankSummary.AnimalRank) == "Cow"
                && Convert.ToInt32(rankSummary.MedalCount) == 2);

            // Closed holiday sets target hours to 0
            var holidaySvc = new HolidayService(DatabaseService.ConnectionString);
            DateTime closedHoliday = evalDay.AddDays(1);
            holidaySvc.AddHoliday(closedHoliday, "Victory Day", false, true);
            dynamic holidayPerf = perfSvc.EvaluateAndRecordDailyPerformance(empId, closedHoliday, 0);
            Check("Closed holiday sets daily target hours to 0", (double)holidayPerf.TargetHours == 0.0);

            // Sanity check unused variable warning prevention
            Check("Pending task remains active", tPending > 0);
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
