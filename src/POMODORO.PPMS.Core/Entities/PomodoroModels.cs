using System;
using System.Collections.Generic;

namespace POMODORO.PPMS.Core.Entities
{
    public class TimerSessionInfo
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public int? SubTaskInstanceId { get; set; }
        public int? PomodoroSessionId { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public int ElapsedSeconds { get; set; }
        public int TargetSeconds { get; set; }
        public string LastHeartbeatAt { get; set; }
        public bool IsPaused { get; set; }
        public string Status { get; set; }

        public TimerSessionInfo()
        {
            StartTime = string.Empty;
            EndTime = string.Empty;
            LastHeartbeatAt = string.Empty;
            Status = "Running";
        }
    }

    public class SmartNotificationAlert
    {
        public string MarkerKey { get; set; }
        public string NotificationType { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }

        public SmartNotificationAlert()
        {
            MarkerKey = string.Empty;
            NotificationType = "Info";
            Title = string.Empty;
            Message = string.Empty;
        }
    }

    public class WorkBlockSuggestion
    {
        public int WorkMinutes { get; set; }
        public int BreakMinutes { get; set; }
        public int TotalSubTaskMinutes { get; set; }
        public List<SubTaskInstance> SubTasks { get; set; }

        public WorkBlockSuggestion()
        {
            SubTasks = new List<SubTaskInstance>();
        }
    }
}
