using System;
using System.Collections.Generic;
using System.Globalization;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Manages 7-day working schedules, daily task targets, and per-day 4-shift / 4-break configurations.
    /// All multi-table updates run in database transactions and record admin audit entries.
    /// </summary>
    public class WeekdayScheduleService
    {
        private readonly string _connectionString;

        public WeekdayScheduleService(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            _connectionString = connectionString;
        }

        public int SetDaySchedule(int dayOfWeek, int dailyTaskTargetMinutes, bool isWorkingDay)
        {
            ValidateDayOfWeek(dayOfWeek);
            ValidateTargetMinutes(dailyTaskTargetMinutes);

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    int id = UpsertDaySchedule(connection, dayOfWeek, dailyTaskTargetMinutes, isWorkingDay, now);
                    ExecuteNonQuery(connection, "COMMIT", null);
                    return id;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public List<dynamic> GetAllDaySchedules()
        {
            string sql = @"
                SELECT Id, DayOfWeek, DailyTaskTargetMinutes, IsWorkingDay
                FROM WeekdaySchedules
                WHERE IsDeleted = 0
                ORDER BY DayOfWeek";
            return DbHelper.Query(_connectionString, sql);
        }

        public int SetShift(int dayOfWeek, int shiftNumber, string startTime, string endTime)
        {
            ValidateDayOfWeek(dayOfWeek);
            ValidateShiftNumber(shiftNumber);
            string normalizedStart;
            string normalizedEnd;
            ValidateTimeRange(startTime, endTime, string.Format("Shift {0}", shiftNumber), out normalizedStart, out normalizedEnd);

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    int id = UpsertSlot(connection, "ShiftConfigs", dayOfWeek, shiftNumber, normalizedStart, normalizedEnd, now);
                    ExecuteNonQuery(connection, "COMMIT", null);
                    return id;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public int SetBreak(int dayOfWeek, int shiftNumber, string startTime, string endTime)
        {
            ValidateDayOfWeek(dayOfWeek);
            ValidateShiftNumber(shiftNumber);
            string normalizedStart;
            string normalizedEnd;
            ValidateTimeRange(startTime, endTime, string.Format("Break {0}", shiftNumber), out normalizedStart, out normalizedEnd);

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    int id = UpsertSlot(connection, "BreakConfigs", dayOfWeek, shiftNumber, normalizedStart, normalizedEnd, now);
                    ExecuteNonQuery(connection, "COMMIT", null);
                    return id;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public List<dynamic> GetShiftsForDay(int dayOfWeek)
        {
            string sql = @"
                SELECT ShiftNumber, StartTime, EndTime
                FROM ShiftConfigs
                WHERE DayOfWeek = @dow AND IsDeleted = 0
                ORDER BY ShiftNumber";
            return DbHelper.Query(_connectionString, sql, new { dow = dayOfWeek });
        }

        public List<dynamic> GetBreaksForDay(int dayOfWeek)
        {
            string sql = @"
                SELECT ShiftNumber, StartTime, EndTime
                FROM BreakConfigs
                WHERE DayOfWeek = @dow AND IsDeleted = 0
                ORDER BY ShiftNumber";
            return DbHelper.Query(_connectionString, sql, new { dow = dayOfWeek });
        }

        public DayScheduleConfig GetFullDaySchedule(int dayOfWeek)
        {
            ValidateDayOfWeek(dayOfWeek);

            var config = new DayScheduleConfig();
            config.DayOfWeek = dayOfWeek;
            config.DailyTaskTargetMinutes = 0;
            config.IsWorkingDay = false;

            dynamic dayRow = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT DailyTaskTargetMinutes, IsWorkingDay
                FROM WeekdaySchedules
                WHERE DayOfWeek = @dow AND IsDeleted = 0
                LIMIT 1", new { dow = dayOfWeek });

            if (dayRow != null)
            {
                config.DailyTaskTargetMinutes = Convert.ToInt32(dayRow.DailyTaskTargetMinutes);
                config.IsWorkingDay = Convert.ToInt32(dayRow.IsWorkingDay) == 1;
            }

            List<dynamic> shifts = GetShiftsForDay(dayOfWeek);
            List<dynamic> breaks = GetBreaksForDay(dayOfWeek);

            for (int n = 1; n <= 4; n++)
            {
                config.Shifts.Add(BuildSlot(n, shifts, "09:00", "11:00"));
                config.Breaks.Add(BuildSlot(n, breaks, "11:00", "11:15"));
            }

            return config;
        }

        public List<dynamic> GetWeeklyOverview()
        {
            var result = new List<dynamic>();
            for (int dow = 0; dow <= 6; dow++)
            {
                DayScheduleConfig day = GetFullDaySchedule(dow);
                int activeShifts = 0;
                int shiftMinutes = 0;
                int breakMinutes = 0;

                foreach (ShiftBreakSlot s in day.Shifts)
                {
                    if (s.Enabled)
                    {
                        activeShifts++;
                        shiftMinutes += CalcMinutes(s.StartTime, s.EndTime);
                    }
                }

                foreach (ShiftBreakSlot b in day.Breaks)
                {
                    if (b.Enabled)
                        breakMinutes += CalcMinutes(b.StartTime, b.EndTime);
                }

                var row = new System.Dynamic.ExpandoObject();
                var dict = (IDictionary<string, object>)row;
                dict["DayOfWeek"] = dow;
                dict["DayName"] = GetDayName(dow);
                dict["IsWorkingDay"] = day.IsWorkingDay;
                dict["DailyTaskTargetMinutes"] = day.DailyTaskTargetMinutes;
                dict["ActiveShifts"] = activeShifts;
                dict["TotalShiftMinutes"] = shiftMinutes;
                dict["TotalBreakMinutes"] = breakMinutes;
                result.Add(row);
            }
            return result;
        }

        public void SaveFullDaySchedule(DayScheduleConfig config, int? updatedByUserId)
        {
            if (config == null)
                throw new ArgumentNullException("config");

            ValidateDayOfWeek(config.DayOfWeek);
            ValidateTargetMinutes(config.DailyTaskTargetMinutes);

            var validatedShifts = new List<ShiftBreakSlot>();
            if (config.Shifts != null)
            {
                foreach (ShiftBreakSlot s in config.Shifts)
                {
                    ValidateShiftNumber(s.ShiftNumber);
                    var copy = new ShiftBreakSlot();
                    copy.ShiftNumber = s.ShiftNumber;
                    copy.Enabled = s.Enabled;
                    if (s.Enabled)
                    {
                        string startNorm;
                        string endNorm;
                        ValidateTimeRange(s.StartTime, s.EndTime, string.Format("Shift {0}", s.ShiftNumber), out startNorm, out endNorm);
                        copy.StartTime = startNorm;
                        copy.EndTime = endNorm;
                    }
                    validatedShifts.Add(copy);
                }
            }

            var validatedBreaks = new List<ShiftBreakSlot>();
            if (config.Breaks != null)
            {
                foreach (ShiftBreakSlot b in config.Breaks)
                {
                    ValidateShiftNumber(b.ShiftNumber);
                    var copy = new ShiftBreakSlot();
                    copy.ShiftNumber = b.ShiftNumber;
                    copy.Enabled = b.Enabled;
                    if (b.Enabled)
                    {
                        string startNorm;
                        string endNorm;
                        ValidateTimeRange(b.StartTime, b.EndTime, string.Format("Break {0}", b.ShiftNumber), out startNorm, out endNorm);
                        copy.StartTime = startNorm;
                        copy.EndTime = endNorm;
                    }
                    validatedBreaks.Add(copy);
                }
            }

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    UpsertDaySchedule(connection, config.DayOfWeek, config.DailyTaskTargetMinutes, config.IsWorkingDay, now);

                    for (int n = 1; n <= 4; n++)
                    {
                        ShiftBreakSlot shift = FindSlot(validatedShifts, n);
                        if (shift != null && shift.Enabled)
                            UpsertSlot(connection, "ShiftConfigs", config.DayOfWeek, n, shift.StartTime, shift.EndTime, now);
                        else
                            SoftDeleteSlot(connection, "ShiftConfigs", config.DayOfWeek, n, now);

                        ShiftBreakSlot brk = FindSlot(validatedBreaks, n);
                        if (brk != null && brk.Enabled)
                            UpsertSlot(connection, "BreakConfigs", config.DayOfWeek, n, brk.StartTime, brk.EndTime, now);
                        else
                            SoftDeleteSlot(connection, "BreakConfigs", config.DayOfWeek, n, now);
                    }

                    ExecuteNonQuery(connection, @"
                        INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                        VALUES (@userId, 'UPDATE_WEEKDAY_SCHEDULE', 'WeekdaySchedules', '', @newValues, @machine)",
                        new
                        {
                            userId = updatedByUserId,
                            newValues = string.Format("Day={0};Working={1};TargetMin={2}",
                                GetDayName(config.DayOfWeek), config.IsWorkingDay, config.DailyTaskTargetMinutes),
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

        public static string GetDayName(int dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case 0: return "Sunday";
                case 1: return "Monday";
                case 2: return "Tuesday";
                case 3: return "Wednesday";
                case 4: return "Thursday";
                case 5: return "Friday";
                case 6: return "Saturday";
                default: return "Unknown";
            }
        }

        private static ShiftBreakSlot BuildSlot(int shiftNumber, List<dynamic> rows, string defaultStart, string defaultEnd)
        {
            foreach (dynamic row in rows)
            {
                if (Convert.ToInt32(row.ShiftNumber) == shiftNumber)
                {
                    var found = new ShiftBreakSlot();
                    found.ShiftNumber = shiftNumber;
                    found.Enabled = true;
                    found.StartTime = Convert.ToString(row.StartTime);
                    found.EndTime = Convert.ToString(row.EndTime);
                    return found;
                }
            }

            var empty = new ShiftBreakSlot();
            empty.ShiftNumber = shiftNumber;
            empty.Enabled = false;
            empty.StartTime = defaultStart;
            empty.EndTime = defaultEnd;
            return empty;
        }

        private static ShiftBreakSlot FindSlot(List<ShiftBreakSlot> slots, int shiftNumber)
        {
            foreach (ShiftBreakSlot slot in slots)
            {
                if (slot.ShiftNumber == shiftNumber)
                    return slot;
            }
            return null;
        }

        private static int CalcMinutes(string start, string end)
        {
            DateTime s;
            DateTime e;
            if (!TryParseTime(start, out s) || !TryParseTime(end, out e))
                return 0;
            int mins = (int)(e - s).TotalMinutes;
            return mins > 0 ? mins : 0;
        }

        private static int UpsertDaySchedule(SQLiteConnection connection, int dayOfWeek, int targetMinutes, bool isWorkingDay, string now)
        {
            object existingId = ExecuteScalar(connection,
                "SELECT Id FROM WeekdaySchedules WHERE DayOfWeek = @dow AND IsDeleted = 0 LIMIT 1",
                new { dow = dayOfWeek });

            if (existingId != null)
            {
                int id = Convert.ToInt32(existingId);
                ExecuteNonQuery(connection, @"
                    UPDATE WeekdaySchedules
                    SET DailyTaskTargetMinutes = @target, IsWorkingDay = @working, UpdatedAt = @now
                    WHERE Id = @id",
                    new { target = targetMinutes, working = isWorkingDay ? 1 : 0, now = now, id = id });
                return id;
            }

            using (var cmd = new SQLiteCommand(connection, @"
                INSERT INTO WeekdaySchedules (DayOfWeek, DailyTaskTargetMinutes, IsWorkingDay, CreatedAt, UpdatedAt, IsDeleted)
                VALUES (@dow, @target, @working, @now, @now, 0)"))
            {
                DbHelper.BindParameters(cmd, new
                {
                    dow = dayOfWeek,
                    target = targetMinutes,
                    working = isWorkingDay ? 1 : 0,
                    now = now
                });
                cmd.ExecuteNonQuery();
                return (int)cmd.LastInsertRowId();
            }
        }

        private static int UpsertSlot(SQLiteConnection connection, string tableName, int dayOfWeek, int shiftNumber, string startTime, string endTime, string now)
        {
            string selectSql = string.Format(
                "SELECT Id FROM {0} WHERE DayOfWeek = @dow AND ShiftNumber = @sn AND IsDeleted = 0 LIMIT 1",
                tableName);
            object existingId = ExecuteScalar(connection, selectSql, new { dow = dayOfWeek, sn = shiftNumber });

            if (existingId != null)
            {
                int id = Convert.ToInt32(existingId);
                string updateSql = string.Format(
                    "UPDATE {0} SET StartTime = @start, EndTime = @end, UpdatedAt = @now WHERE Id = @id",
                    tableName);
                ExecuteNonQuery(connection, updateSql, new { start = startTime, end = endTime, now = now, id = id });
                return id;
            }

            string insertSql = string.Format(
                "INSERT INTO {0} (DayOfWeek, ShiftNumber, StartTime, EndTime, CreatedAt, UpdatedAt, IsDeleted) VALUES (@dow, @sn, @start, @end, @now, @now, 0)",
                tableName);

            using (var cmd = new SQLiteCommand(connection, insertSql))
            {
                DbHelper.BindParameters(cmd, new
                {
                    dow = dayOfWeek,
                    sn = shiftNumber,
                    start = startTime,
                    end = endTime,
                    now = now
                });
                cmd.ExecuteNonQuery();
                return (int)cmd.LastInsertRowId();
            }
        }

        private static void SoftDeleteSlot(SQLiteConnection connection, string tableName, int dayOfWeek, int shiftNumber, string now)
        {
            string sql = string.Format(
                "UPDATE {0} SET IsDeleted = 1, UpdatedAt = @now WHERE DayOfWeek = @dow AND ShiftNumber = @sn AND IsDeleted = 0",
                tableName);
            ExecuteNonQuery(connection, sql, new { now = now, dow = dayOfWeek, sn = shiftNumber });
        }

        private static void ValidateDayOfWeek(int dayOfWeek)
        {
            if (dayOfWeek < 0 || dayOfWeek > 6)
                throw new ArgumentOutOfRangeException("dayOfWeek", "DayOfWeek must be between 0 (Sunday) and 6 (Saturday).");
        }

        private static void ValidateShiftNumber(int shiftNumber)
        {
            if (shiftNumber < 1 || shiftNumber > 4)
                throw new ArgumentOutOfRangeException("shiftNumber", "ShiftNumber must be between 1 and 4.");
        }

        private static void ValidateTargetMinutes(int minutes)
        {
            if (minutes < 0 || minutes > 1440)
                throw new ArgumentOutOfRangeException("dailyTaskTargetMinutes", "Daily target minutes must be between 0 and 1440.");
        }

        private static void ValidateTimeRange(string startTime, string endTime, string label, out string normalizedStart, out string normalizedEnd)
        {
            DateTime startDt;
            DateTime endDt;
            if (!TryParseTime(startTime, out startDt))
                throw new ArgumentException(string.Format("{0} start time must be in HH:mm format.", label), "startTime");
            if (!TryParseTime(endTime, out endDt))
                throw new ArgumentException(string.Format("{0} end time must be in HH:mm format.", label), "endTime");
            if (endDt <= startDt)
                throw new ArgumentException(string.Format("{0} end time must be later than start time.", label), "endTime");

            normalizedStart = startDt.ToString("HH:mm", CultureInfo.InvariantCulture);
            normalizedEnd = endDt.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        private static bool TryParseTime(string value, out DateTime parsed)
        {
            parsed = DateTime.MinValue;
            if (string.IsNullOrEmpty(value))
                return false;

            string trimmed = value.Trim();
            string[] formats = new string[] { "HH:mm", "H:mm", "HH:mm:ss" };
            return DateTime.TryParseExact(trimmed, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed);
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
