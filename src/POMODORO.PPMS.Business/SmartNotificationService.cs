using System;
using System.Collections.Generic;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Evaluates smart push notification thresholds (&lt;10 min, 10-30 min, 30-60 min)
    /// and persists notification history in SQLite.
    /// </summary>
    public class SmartNotificationService
    {
        private readonly string _connectionString;

        public SmartNotificationService(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            _connectionString = connectionString;
        }

        /// <summary>
        /// Evaluates which smart notification (if any) should fire at the current elapsed second.
        /// Ensures each threshold marker fires at most once using firedMarkers.
        /// </summary>
        public SmartNotificationAlert EvaluateNotification(
            int targetMinutes,
            int elapsedSeconds,
            HashSet<string> firedMarkers)
        {
            if (targetMinutes <= 0 || elapsedSeconds <= 0 || firedMarkers == null)
                return null;

            int targetSeconds = targetMinutes * 60;
            int elapsedMinutes = elapsedSeconds / 60;

            if (targetMinutes < 10)
            {
                if (elapsedSeconds >= targetSeconds && firedMarkers.Add("COMPLETE_LT10"))
                {
                    return CreateAlert("COMPLETE_LT10", "TargetComplete",
                        "Target Time Complete",
                        string.Format("Target time ({0} min) is complete. Please finish your task.", targetMinutes));
                }
                return null;
            }

            if (targetMinutes < 30)
            {
                int warnSeconds = Math.Max(60, (targetMinutes - 5) * 60);
                if (elapsedSeconds >= warnSeconds && elapsedSeconds < targetSeconds && firedMarkers.Add("WARN_5MIN"))
                {
                    return CreateAlert("WARN_5MIN", "PreCompletion",
                        "5 Minutes Remaining",
                        string.Format("About 5 minutes remaining before your {0}-minute target.", targetMinutes));
                }

                if (elapsedSeconds >= targetSeconds && firedMarkers.Add("TARGET_REACHED"))
                {
                    return CreateAlert("TARGET_REACHED", "TargetComplete",
                        "Target Time Reached",
                        string.Format("Your {0}-minute target has been reached. Wrap up this step.", targetMinutes));
                }

                if (elapsedMinutes >= 30)
                {
                    int bucket = (elapsedMinutes / 5) * 5;
                    string key = "OVER_5_" + bucket;
                    if (firedMarkers.Add(key))
                    {
                        return CreateAlert(key, "Overtime",
                            "Overtime Reminder",
                            string.Format("{0} minutes elapsed (past 30 min) — please finish work.", elapsedMinutes));
                    }
                }
                return null;
            }

            // 30 <= targetMinutes (30-60+ min rule)
            int warn10Seconds = Math.Max(60, (targetMinutes - 10) * 60);
            if (elapsedSeconds >= warn10Seconds && elapsedSeconds < targetSeconds && firedMarkers.Add("WARN_10MIN"))
            {
                return CreateAlert("WARN_10MIN", "PreCompletion",
                    "10 Minutes Remaining",
                    string.Format("About 10 minutes remaining before your {0}-minute target.", targetMinutes));
            }

            if (elapsedSeconds >= targetSeconds && firedMarkers.Add("TARGET_REACHED"))
            {
                return CreateAlert("TARGET_REACHED", "TargetComplete",
                    "Target Time Reached",
                    string.Format("Your {0}-minute target has been reached. Please finish work.", targetMinutes));
            }

            if (elapsedMinutes >= Math.Max(targetMinutes, 30) + 10)
            {
                int overtimeSince = elapsedMinutes - Math.Max(targetMinutes, 30);
                int bucket = (overtimeSince / 10) * 10;
                if (bucket >= 10)
                {
                    string key = "OVER_10_" + bucket;
                    if (firedMarkers.Add(key))
                    {
                        return CreateAlert(key, "Overtime",
                            "Overtime Reminder",
                            string.Format("{0} minutes elapsed — please finish work.", elapsedMinutes));
                    }
                }
            }

            return null;
        }

        public int SaveNotification(int employeeId, int? timerSessionId, string notificationType, string title, string message)
        {
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");

            long id = DbHelper.ExecuteInsert(_connectionString, @"
                INSERT INTO Notifications (EmployeeId, TimerSessionId, NotificationType, Title, Message, IsRead, CreatedAt)
                VALUES (@empId, @timerId, @type, @title, @msg, 0, @now)",
                new
                {
                    empId = employeeId,
                    timerId = timerSessionId,
                    type = notificationType ?? "Info",
                    title = title ?? string.Empty,
                    msg = message ?? string.Empty,
                    now = DateTime.UtcNow.ToString("o")
                });

            return (int)id;
        }

        public List<dynamic> GetRecentNotifications(int employeeId, int limit)
        {
            return DbHelper.Query(_connectionString, @"
                SELECT Id, TimerSessionId, NotificationType, Title, Message, IsRead, CreatedAt
                FROM Notifications
                WHERE EmployeeId = @empId
                ORDER BY Id DESC
                LIMIT @limit",
                new { empId = employeeId, limit = limit });
        }

        public SmartNotificationAlert EvaluateShiftBoundaryNotification(
            int employeeId,
            DateTime currentLocalTime,
            HashSet<string> firedMarkers)
        {
            if (employeeId <= 0 || firedMarkers == null)
                return null;

            var schedSvc = new WeekdayScheduleService(_connectionString);
            DayScheduleConfig day = schedSvc.GetFullDaySchedule((int)currentLocalTime.DayOfWeek);
            if (!day.IsWorkingDay || day.Shifts == null || day.Shifts.Count == 0)
                return null;

            int nowMin = currentLocalTime.Hour * 60 + currentLocalTime.Minute;
            string dateKey = currentLocalTime.ToString("yyyyMMdd");

            foreach (ShiftBreakSlot slot in day.Shifts)
            {
                if (!slot.Enabled)
                    continue;

                int startMin = ParseMinutesOfDay(slot.StartTime);
                int endMin = ParseMinutesOfDay(slot.EndTime);
                if (startMin >= 0 && Math.Abs(nowMin - startMin) <= 5)
                {
                    string key = string.Format("SHIFT_START_{0}_{1}", dateKey, slot.ShiftNumber);
                    if (firedMarkers.Add(key))
                    {
                        return CreateAlert(key, "ShiftBoundary",
                            string.Format("Shift {0} Starting Soon", slot.ShiftNumber),
                            string.Format("Shift {0} ({1}-{2}) is ready. Launch a task to stay on schedule!",
                                slot.ShiftNumber, slot.StartTime, slot.EndTime));
                    }
                }

                if (endMin >= 0 && Math.Abs(nowMin - endMin) <= 5)
                {
                    string key = string.Format("SHIFT_END_{0}_{1}", dateKey, slot.ShiftNumber);
                    if (firedMarkers.Add(key))
                    {
                        return CreateAlert(key, "ShiftBoundary",
                            string.Format("Shift {0} Wrap-Up", slot.ShiftNumber),
                            string.Format("Shift {0} ({1}-{2}) is wrapping up. Log completed tasks and stretch!",
                                slot.ShiftNumber, slot.StartTime, slot.EndTime));
                    }
                }
            }

            return null;
        }

        private static int ParseMinutesOfDay(string hhmm)
        {
            TimeSpan ts;
            if (!string.IsNullOrEmpty(hhmm) && TimeSpan.TryParse(hhmm, out ts))
                return (int)ts.TotalMinutes;
            return -1;
        }

        private static SmartNotificationAlert CreateAlert(string key, string type, string title, string message)
        {
            var alert = new SmartNotificationAlert();
            alert.MarkerKey = key;
            alert.NotificationType = type;
            alert.Title = title;
            alert.Message = message;
            return alert;
        }
    }
}
