using System;
using System.Collections.Generic;

namespace POMODORO.PPMS.Core.Entities
{
    public class ShiftBreakSlot
    {
        public int ShiftNumber { get; set; }
        public bool Enabled { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }

        public ShiftBreakSlot()
        {
            StartTime = "09:00";
            EndTime = "10:00";
        }
    }

    public class DayScheduleConfig
    {
        public int DayOfWeek { get; set; }
        public int DailyTaskTargetMinutes { get; set; }
        public bool IsWorkingDay { get; set; }
        public List<ShiftBreakSlot> Shifts { get; set; }
        public List<ShiftBreakSlot> Breaks { get; set; }

        public DayScheduleConfig()
        {
            Shifts = new List<ShiftBreakSlot>();
            Breaks = new List<ShiftBreakSlot>();
        }
    }
}
