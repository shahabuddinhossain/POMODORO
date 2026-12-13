using System;
using System.Collections.Generic;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Enforces the 60-minute Pomodoro cycle rule (work 45-50 + break 10-15 = 60),
    /// manages crash-safe TimerSessions persistence, calculates 7-day non-rework benchmarks
    /// for the Dual Timer, and packages pending sub-tasks into Pomodoro work blocks.
    /// </summary>
    public class PomodoroService
    {
        private readonly string _connectionString;

        private static readonly int[] ValidWorkMinutes = new[] { 50, 49, 48, 47, 46, 45 };
        private static readonly int[] ValidBreakMinutes = new[] { 10, 11, 12, 13, 14, 15 };

        public PomodoroService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public bool IsValidCombination(int workMinutes, int breakMinutes)
        {
            if (workMinutes < 45 || workMinutes > 50) return false;
            if (breakMinutes < 10 || breakMinutes > 15) return false;
            if (workMinutes + breakMinutes != 60) return false;

            for (int i = 0; i < ValidWorkMinutes.Length; i++)
            {
                if (ValidWorkMinutes[i] == workMinutes && ValidBreakMinutes[i] == breakMinutes)
                    return true;
            }
            return false;
        }

        public int GetBreakMinutes(int workMinutes)
        {
            if (workMinutes < 45 || workMinutes > 50)
                throw new ArgumentOutOfRangeException("workMinutes", "Work must be 45-50 minutes.");

            for (int i = 0; i < ValidWorkMinutes.Length; i++)
            {
                if (ValidWorkMinutes[i] == workMinutes)
                    return ValidBreakMinutes[i];
            }

            throw new ArgumentOutOfRangeException("workMinutes", "Invalid work duration.");
        }

        public int StartPomodoroCycle(int employeeId, int workMinutes, int breakMinutes, DateTime startedAt)
        {
            if (!IsValidCombination(workMinutes, breakMinutes))
                throw new ArgumentException("Invalid Pomodoro combination. Work + Break must equal 60 minutes.");

            string sql = @"
                INSERT INTO PomodoroSessions (EmployeeId, WorkMinutes, BreakMinutes, TotalMinutes, CycleStatus, IsFullCycle, StartedAt, CompletedAt)
                VALUES (@empId, @work, @break_, 60, 'Partial', 0, @startedAt, NULL)";

            long id = DbHelper.ExecuteInsert(_connectionString, sql, new
            {
                empId = employeeId,
                work = workMinutes,
                break_ = breakMinutes,
                startedAt = startedAt.ToString("o")
            });

            return (int)id;
        }

        public bool CompletePomodoroCycle(int sessionId, int employeeId)
        {
            string sql = @"
                UPDATE PomodoroSessions
                SET CycleStatus = 'Full', IsFullCycle = 1, CompletedAt = @now
                WHERE Id = @sessionId AND EmployeeId = @empId AND CycleStatus != 'Full'";

            var rows = DbHelper.Execute(_connectionString, sql, new
            {
                now = DateTime.UtcNow.ToString("o"),
                sessionId = sessionId,
                empId = employeeId
            });

            return rows > 0;
        }

        public bool MarkPartialCycle(int sessionId, int employeeId)
        {
            string sql = @"
                UPDATE PomodoroSessions
                SET CycleStatus = 'Partial', IsFullCycle = 0, CompletedAt = @now
                WHERE Id = @sessionId AND EmployeeId = @empId";

            var rows = DbHelper.Execute(_connectionString, sql, new
            {
                now = DateTime.UtcNow.ToString("o"),
                sessionId = sessionId,
                empId = employeeId
            });

            return rows > 0;
        }

        public List<dynamic> GetPomodoroHistory(int employeeId, int limit)
        {
            string sql = @"
                SELECT Id, WorkMinutes, BreakMinutes, TotalMinutes, CycleStatus, IsFullCycle, StartedAt, CompletedAt
                FROM PomodoroSessions
                WHERE EmployeeId = @empId
                ORDER BY Id DESC
                LIMIT @limit";

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId, limit = limit });
        }

        public int GetFullCycleCount(int employeeId)
        {
            string sql = @"
                SELECT COUNT(*) FROM PomodoroSessions
                WHERE EmployeeId = @empId AND IsFullCycle = 1";

            long count = DbHelper.ExecuteScalarLong(_connectionString, sql, new { empId = employeeId });
            return (int)count;
        }

        public int StartTimerSession(int employeeId, int? subTaskInstanceId, int? pomodoroSessionId, int targetSeconds, DateTime startedAt)
        {
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");
            if (targetSeconds < 0)
                throw new ArgumentOutOfRangeException("targetSeconds", "Target seconds cannot be negative.");

            string now = DateTime.UtcNow.ToString("o");
            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    // Close any stale open timer session for this employee as Interrupted without fabricating time.
                    ExecuteNonQuery(connection, @"
                        UPDATE TimerSessions
                        SET Status = 'Interrupted', IsPaused = 0, EndTime = COALESCE(LastHeartbeatAt, @now)
                        WHERE EmployeeId = @empId AND Status IN ('Running', 'Paused')",
                        new { empId = employeeId, now = now });

                    long timerId;
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO TimerSessions
                            (EmployeeId, SubTaskInstanceId, PomodoroSessionId, StartTime, EndTime, ElapsedSeconds, TargetSeconds, LastHeartbeatAt, IsPaused, Status)
                        VALUES
                            (@empId, @subTaskId, @pomoId, @start, NULL, 0, @targetSeconds, @now, 0, 'Running')"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            empId = employeeId,
                            subTaskId = subTaskInstanceId,
                            pomoId = pomodoroSessionId,
                            start = startedAt.ToString("o"),
                            targetSeconds = targetSeconds,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        timerId = cmd.LastInsertRowId();
                    }

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return (int)timerId;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public bool UpdateTimerHeartbeat(int timerSessionId, int employeeId, int elapsedSeconds)
        {
            if (timerSessionId <= 0 || elapsedSeconds < 0)
                return false;

            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE TimerSessions
                SET ElapsedSeconds = @elapsed, LastHeartbeatAt = @now
                WHERE Id = @id AND EmployeeId = @empId AND Status = 'Running'",
                new
                {
                    elapsed = elapsedSeconds,
                    now = DateTime.UtcNow.ToString("o"),
                    id = timerSessionId,
                    empId = employeeId
                });

            return rows > 0;
        }

        public bool PauseTimerSession(int timerSessionId, int employeeId, int elapsedSeconds)
        {
            if (timerSessionId <= 0 || elapsedSeconds < 0)
                return false;

            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE TimerSessions
                SET ElapsedSeconds = @elapsed, IsPaused = 1, Status = 'Paused', LastHeartbeatAt = @now
                WHERE Id = @id AND EmployeeId = @empId AND Status IN ('Running', 'Paused')",
                new
                {
                    elapsed = elapsedSeconds,
                    now = DateTime.UtcNow.ToString("o"),
                    id = timerSessionId,
                    empId = employeeId
                });

            return rows > 0;
        }

        public bool ResumeTimerSession(int timerSessionId, int employeeId)
        {
            if (timerSessionId <= 0)
                return false;

            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE TimerSessions
                SET IsPaused = 0, Status = 'Running', LastHeartbeatAt = @now
                WHERE Id = @id AND EmployeeId = @empId AND Status IN ('Running', 'Paused')",
                new
                {
                    now = DateTime.UtcNow.ToString("o"),
                    id = timerSessionId,
                    empId = employeeId
                });

            return rows > 0;
        }

        public bool CompleteTimerSession(int timerSessionId, int employeeId, int elapsedSeconds)
        {
            if (timerSessionId <= 0 || elapsedSeconds < 0)
                return false;

            string now = DateTime.UtcNow.ToString("o");
            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE TimerSessions
                SET ElapsedSeconds = @elapsed, IsPaused = 0, Status = 'Completed', EndTime = @now, LastHeartbeatAt = @now
                WHERE Id = @id AND EmployeeId = @empId",
                new
                {
                    elapsed = elapsedSeconds,
                    now = now,
                    id = timerSessionId,
                    empId = employeeId
                });

            return rows > 0;
        }

        public bool InterruptTimerSession(int timerSessionId, int employeeId, int elapsedSeconds)
        {
            if (timerSessionId <= 0 || elapsedSeconds < 0)
                return false;

            string now = DateTime.UtcNow.ToString("o");
            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE TimerSessions
                SET ElapsedSeconds = @elapsed, IsPaused = 0, Status = 'Interrupted', EndTime = @now, LastHeartbeatAt = @now
                WHERE Id = @id AND EmployeeId = @empId AND Status IN ('Running', 'Paused')",
                new
                {
                    elapsed = elapsedSeconds,
                    now = now,
                    id = timerSessionId,
                    empId = employeeId
                });

            return rows > 0;
        }

        public TimerSessionInfo GetActiveTimerSession(int employeeId)
        {
            dynamic row = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT Id, EmployeeId, SubTaskInstanceId, PomodoroSessionId, StartTime, COALESCE(EndTime, '') as EndTime,
                       ElapsedSeconds, TargetSeconds, COALESCE(LastHeartbeatAt, '') as LastHeartbeatAt, IsPaused, Status
                FROM TimerSessions
                WHERE EmployeeId = @empId AND Status IN ('Running', 'Paused')
                ORDER BY Id DESC
                LIMIT 1",
                new { empId = employeeId });

            if (row == null)
                return null;

            var info = new TimerSessionInfo();
            info.Id = Convert.ToInt32(row.Id);
            info.EmployeeId = Convert.ToInt32(row.EmployeeId);
            info.SubTaskInstanceId = row.SubTaskInstanceId != null ? (int?)Convert.ToInt32(row.SubTaskInstanceId) : null;
            info.PomodoroSessionId = row.PomodoroSessionId != null ? (int?)Convert.ToInt32(row.PomodoroSessionId) : null;
            info.StartTime = Convert.ToString(row.StartTime);
            info.EndTime = Convert.ToString(row.EndTime);
            info.ElapsedSeconds = Convert.ToInt32(row.ElapsedSeconds);
            info.TargetSeconds = Convert.ToInt32(row.TargetSeconds);
            info.LastHeartbeatAt = Convert.ToString(row.LastHeartbeatAt);
            info.IsPaused = Convert.ToInt32(row.IsPaused) == 1;
            info.Status = Convert.ToString(row.Status);
            return info;
        }

        /// <summary>
        /// Computes the 7-day average actual completion minutes for a standard sub-task,
        /// strictly excluding rework tasks per AGENTS.md.
        /// </summary>
        public double GetSevenDaySubTaskAverageMinutes(int standardSubTaskId, int employeeId)
        {
            if (standardSubTaskId <= 0 || employeeId <= 0)
                return 0;

            string cutoff = DateTime.UtcNow.AddDays(-7).ToString("o");
            object avgObj = DbHelper.ExecuteScalar(_connectionString, @"
                SELECT AVG(s.ActualTimeMinutes)
                FROM SubTaskInstances s
                INNER JOIN Tasks t ON s.TaskId = t.Id
                WHERE s.StandardSubTaskId = @stdSubId
                  AND t.AssignedToEmployeeId = @empId
                  AND s.Status = 'Completed'
                  AND s.ActualTimeMinutes > 0
                  AND t.IsRework = 0
                  AND t.IsDeleted = 0
                  AND s.IsDeleted = 0
                  AND COALESCE(s.UpdatedAt, s.CreatedAt) >= @cutoff",
                new { stdSubId = standardSubTaskId, empId = employeeId, cutoff = cutoff });

            if (avgObj == null)
                return 0;

            double avg;
            if (double.TryParse(Convert.ToString(avgObj), out avg))
                return Math.Round(avg, 2);

            return 0;
        }

        /// <summary>
        /// Dual Timer countdown target: Standard Time OR 7-day sub-task average (whichever is less).
        /// </summary>
        public int GetDualTimerTargetMinutes(int standardTimeMinutes, int? standardSubTaskId, int employeeId)
        {
            if (standardTimeMinutes <= 0)
                return 0;

            if (!standardSubTaskId.HasValue || standardSubTaskId.Value <= 0)
                return standardTimeMinutes;

            double sevenDayAvg = GetSevenDaySubTaskAverageMinutes(standardSubTaskId.Value, employeeId);
            if (sevenDayAvg <= 0)
                return standardTimeMinutes;

            int avgRounded = Math.Max(1, (int)Math.Round(sevenDayAvg, MidpointRounding.AwayFromZero));
            return Math.Min(standardTimeMinutes, avgRounded);
        }

        public List<dynamic> GetPendingSubTasksForEmployee(int employeeId)
        {
            return DbHelper.Query(_connectionString, @"
                SELECT s.Id,
                       s.TaskId,
                       s.StandardSubTaskId,
                       s.SubTaskName,
                       s.StandardTimeMinutes,
                       s.ActualTimeMinutes,
                       s.Status,
                       COALESCE(t.FileReferenceNumber, '') as FileReferenceNumber,
                       COALESCE(NULLIF(t.Title, ''), tt.Name) as TaskTitle,
                       t.IsRework
                FROM SubTaskInstances s
                INNER JOIN Tasks t ON s.TaskId = t.Id
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE t.AssignedToEmployeeId = @empId
                  AND t.IsDeleted = 0
                  AND s.IsDeleted = 0
                  AND t.Status <> 'Completed'
                  AND s.Status <> 'Completed'
                ORDER BY t.Id, s.SortOrder, s.Id",
                new { empId = employeeId });
        }

        /// <summary>
        /// Packages pending standard sub-tasks into a 60-minute Pomodoro work block (45-50 min work + 10-15 min break).
        /// </summary>
        public WorkBlockSuggestion SuggestWorkBlock(int employeeId, int workMinutes)
        {
            int breakMinutes = GetBreakMinutes(workMinutes);
            var suggestion = new WorkBlockSuggestion();
            suggestion.WorkMinutes = workMinutes;
            suggestion.BreakMinutes = breakMinutes;

            List<dynamic> pending = GetPendingSubTasksForEmployee(employeeId);
            int remaining = workMinutes;

            foreach (dynamic row in pending)
            {
                if (Convert.ToInt32(row.IsRework) == 1)
                    continue;

                int stdMinutes = Convert.ToInt32(row.StandardTimeMinutes);
                if (stdMinutes <= 0)
                    continue;

                if (stdMinutes <= remaining || suggestion.SubTasks.Count == 0)
                {
                    var item = new SubTaskInstance();
                    item.Id = Convert.ToInt32(row.Id);
                    item.TaskId = Convert.ToInt32(row.TaskId);
                    item.StandardSubTaskId = row.StandardSubTaskId != null ? (int?)Convert.ToInt32(row.StandardSubTaskId) : null;
                    item.SubTaskName = Convert.ToString(row.SubTaskName);
                    item.StandardTimeMinutes = stdMinutes;
                    item.ActualTimeMinutes = Convert.ToInt32(row.ActualTimeMinutes);
                    item.Status = Convert.ToString(row.Status);

                    suggestion.SubTasks.Add(item);
                    suggestion.TotalSubTaskMinutes += stdMinutes;
                    remaining -= stdMinutes;

                    if (remaining <= 0)
                        break;
                }
            }

            return suggestion;
        }

        public int GetIdleTimeoutMinutes()
        {
            object raw = DbHelper.ExecuteScalar(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = 'IdleTimeoutMinutes'");
            int val;
            if (raw != null && int.TryParse(Convert.ToString(raw), out val) && val >= 0)
                return Math.Min(120, val);
            return 5;
        }

        public bool ShouldAutoPauseOnIdle(int idleSeconds, int timeoutMinutes)
        {
            if (timeoutMinutes <= 0 || idleSeconds < 0)
                return false;
            return idleSeconds >= (timeoutMinutes * 60);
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
