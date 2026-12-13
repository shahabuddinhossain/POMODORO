using System;

namespace POMODORO.PPMS.Core.Entities
{
    public class User : BaseEntity
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public int IterationCount { get; set; }
        public int EmployeeId { get; set; }
        public int RoleId { get; set; }
        public bool IsLockedOut { get; set; }
        public int FailedLoginAttempts { get; set; }
        public DateTime? LockoutEnd { get; set; }
        public DateTime? LastLoginAt { get; set; }

        public User()
        {
            Username = string.Empty;
            PasswordHash = string.Empty;
            Salt = string.Empty;
            IterationCount = 100000;
            EmployeeId = 0;
            RoleId = 0;
            IsLockedOut = false;
            FailedLoginAttempts = 0;
            LockoutEnd = null;
            LastLoginAt = null;
        }
    }
}
