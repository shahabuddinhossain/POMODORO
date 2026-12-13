using System;
using System.Collections.Generic;

namespace POMODORO.PPMS.Core.Entities
{
    public class SubTaskInstance : BaseEntity
    {
        public int TaskId { get; set; }
        public int? StandardSubTaskId { get; set; }
        public string SubTaskName { get; set; }
        public int StandardTimeMinutes { get; set; }
        public int ActualTimeMinutes { get; set; }
        public string Status { get; set; }
        public int SortOrder { get; set; }

        public SubTaskInstance()
        {
            SubTaskName = string.Empty;
            Status = "Pending";
        }
    }

    public class TaskItem : BaseEntity
    {
        public string FileReferenceNumber { get; set; }
        public int TaskTypeId { get; set; }
        public int? TemplateId { get; set; }
        public string Title { get; set; }
        public int AssignedToEmployeeId { get; set; }
        public int StandardTimeMinutes { get; set; }
        public int ActualTimeMinutes { get; set; }
        public string Status { get; set; }
        public bool IsRework { get; set; }
        public List<SubTaskInstance> SubTasks { get; set; }

        public TaskItem()
        {
            FileReferenceNumber = string.Empty;
            Title = string.Empty;
            Status = "Pending";
            SubTasks = new List<SubTaskInstance>();
        }
    }
}
