using System;

namespace POMODORO.PPMS.Core.Entities
{
    public class Employee : BaseEntity
    {
        public string EmployeeCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Mobile { get; set; }
        public int? DepartmentId { get; set; }
        public string Designation { get; set; }
        public DateTime? JoiningDate { get; set; }
        public string Emoji { get; set; }
        public bool IsActive { get; set; }

        public Employee()
        {
            EmployeeCode = string.Empty;
            FirstName = string.Empty;
            LastName = string.Empty;
            Email = string.Empty;
            Mobile = string.Empty;
            DepartmentId = null;
            Designation = string.Empty;
            JoiningDate = null;
            Emoji = string.Empty;
            IsActive = true;
        }
    }
}
