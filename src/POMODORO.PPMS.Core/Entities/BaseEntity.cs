using System;

namespace POMODORO.PPMS.Core.Entities
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }

        protected BaseEntity()
        {
            Id = 0;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = null;
            IsDeleted = false;
        }
    }
}
