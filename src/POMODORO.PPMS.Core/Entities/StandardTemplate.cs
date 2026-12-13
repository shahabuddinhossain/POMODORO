using System;
using System.Collections.Generic;

namespace POMODORO.PPMS.Core.Entities
{
    public class StandardSubTask : BaseEntity
    {
        public int TemplateId { get; set; }
        public string SubTaskName { get; set; }
        public int StandardTimeMinutes { get; set; }
        public int SortOrder { get; set; }

        public StandardSubTask()
        {
            SubTaskName = string.Empty;
        }
    }

    public class StandardTemplate : BaseEntity
    {
        public string TemplateName { get; set; }
        public string Description { get; set; }
        public int? TaskTypeId { get; set; }
        public int? CreatedByUserId { get; set; }
        public List<StandardSubTask> SubTasks { get; set; }

        public StandardTemplate()
        {
            TemplateName = string.Empty;
            Description = string.Empty;
            SubTasks = new List<StandardSubTask>();
        }
    }
}
