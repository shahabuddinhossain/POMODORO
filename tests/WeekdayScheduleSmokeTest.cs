using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class WeekdayScheduleSmokeTest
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
                "Acme Freight", "Admin User", "admin", "Manager", "01700000000", "admin@example.com", "Secret123");

            var svc = new WeekdayScheduleService(DatabaseService.ConnectionString);

            // 1. Default 7-day schedule seeded
            List<dynamic> seeded = svc.GetAllDaySchedules();
            Check("All 7 days seeded in WeekdaySchedules", seeded.Count == 7);
            Check("Friday defaults to non-working day", Convert.ToInt32(seeded[5].IsWorkingDay) == 0);
            Check("Saturday defaults to 150-minute half day", Convert.ToInt32(seeded[6].DailyTaskTargetMinutes) == 150);

            // 2. Single-method upserts return real IDs
            int dayId = svc.SetDaySchedule(1, 320, true);
            int shiftId = svc.SetShift(1, 1, "09:00", "11:00");
            int breakId = svc.SetBreak(1, 1, "11:00", "11:15");
            Check("SetDaySchedule returns real ID", dayId > 0);
            Check("SetShift returns real ID", shiftId > 0);
            Check("SetBreak returns real ID", breakId > 0);

            int updatedShiftId = svc.SetShift(1, 1, "09:15", "11:15");
            Check("Updating same shift reuses existing record ID", updatedShiftId == shiftId);

            // 3. SaveFullDaySchedule with 4 shifts and 4 breaks
            var fullDay = new DayScheduleConfig();
            fullDay.DayOfWeek = 0; // Sunday
            fullDay.IsWorkingDay = true;
            fullDay.DailyTaskTargetMinutes = 300;
            fullDay.Shifts.Add(new ShiftBreakSlot { ShiftNumber = 1, Enabled = true, StartTime = "09:00", EndTime = "10:30" });
            fullDay.Shifts.Add(new ShiftBreakSlot { ShiftNumber = 2, Enabled = true, StartTime = "10:45", EndTime = "12:15" });
            fullDay.Shifts.Add(new ShiftBreakSlot { ShiftNumber = 3, Enabled = true, StartTime = "13:00", EndTime = "14:30" });
            fullDay.Shifts.Add(new ShiftBreakSlot { ShiftNumber = 4, Enabled = true, StartTime = "14:45", EndTime = "16:15" });
            fullDay.Breaks.Add(new ShiftBreakSlot { ShiftNumber = 1, Enabled = true, StartTime = "10:30", EndTime = "10:45" });
            fullDay.Breaks.Add(new ShiftBreakSlot { ShiftNumber = 2, Enabled = true, StartTime = "12:15", EndTime = "13:00" });
            fullDay.Breaks.Add(new ShiftBreakSlot { ShiftNumber = 3, Enabled = true, StartTime = "14:30", EndTime = "14:45" });
            fullDay.Breaks.Add(new ShiftBreakSlot { ShiftNumber = 4, Enabled = true, StartTime = "16:15", EndTime = "16:30" });

            svc.SaveFullDaySchedule(fullDay, adminUserId);

            DayScheduleConfig loadedSunday = svc.GetFullDaySchedule(0);
            Check("Sunday target saved as 300", loadedSunday.DailyTaskTargetMinutes == 300 && loadedSunday.IsWorkingDay);
            Check("Sunday has 4 active shifts", svc.GetShiftsForDay(0).Count == 4);
            Check("Sunday has 4 active breaks", svc.GetBreaksForDay(0).Count == 4);
            Check("Schedule update recorded in AuditLog",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString,
                    "SELECT COUNT(*) FROM AuditLog WHERE Action = 'UPDATE_WEEKDAY_SCHEDULE'") == 1);

            List<dynamic> overview = svc.GetWeeklyOverview();
            Check("Weekly overview reports 360 shift min & 90 break min for Sunday",
                Convert.ToInt32(overview[0].TotalShiftMinutes) == 360
                && Convert.ToInt32(overview[0].TotalBreakMinutes) == 90);

            // 4. Disabling a shift/break soft-deletes cleanly
            fullDay.Shifts[3].Enabled = false;
            fullDay.Breaks[3].Enabled = false;
            svc.SaveFullDaySchedule(fullDay, adminUserId);
            Check("Disabling shift 4 leaves 3 active shifts", svc.GetShiftsForDay(0).Count == 3);
            Check("Disabling break 4 leaves 3 active breaks", svc.GetBreaksForDay(0).Count == 3);

            // 5. Validation & atomicity checks
            CheckThrows<ArgumentOutOfRangeException>("Invalid dayOfWeek rejected", delegate
            {
                svc.SetDaySchedule(7, 300, true);
            });
            CheckThrows<ArgumentOutOfRangeException>("Invalid shiftNumber rejected", delegate
            {
                svc.SetShift(0, 5, "09:00", "10:00");
            });
            CheckThrows<ArgumentOutOfRangeException>("Negative daily target rejected", delegate
            {
                svc.SetDaySchedule(0, -10, true);
            });
            CheckThrows<ArgumentException>("Invalid time string rejected", delegate
            {
                svc.SetShift(0, 1, "25:99", "10:00");
            });
            CheckThrows<ArgumentException>("End time <= Start time rejected", delegate
            {
                svc.SetBreak(0, 1, "12:00", "11:30");
            });

            // Failed SaveFullDaySchedule must not corrupt existing Sunday schedule
            var badDay = new DayScheduleConfig();
            badDay.DayOfWeek = 0;
            badDay.IsWorkingDay = false;
            badDay.DailyTaskTargetMinutes = 999;
            badDay.Shifts.Add(new ShiftBreakSlot { ShiftNumber = 1, Enabled = true, StartTime = "14:00", EndTime = "13:00" });

            bool threw = false;
            try
            {
                svc.SaveFullDaySchedule(badDay, adminUserId);
            }
            catch (ArgumentException)
            {
                threw = true;
            }

            DayScheduleConfig afterBad = svc.GetFullDaySchedule(0);
            Check("Failed SaveFullDaySchedule preserves prior Sunday config",
                threw && afterBad.IsWorkingDay && afterBad.DailyTaskTargetMinutes == 300 && svc.GetShiftsForDay(0).Count == 3);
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
