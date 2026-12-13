using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    public class EmployeeService
    {
        private string _connectionString;

        public EmployeeService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int CreateEmployee(string employeeCode, string firstName, string lastName, string email, string mobile, int? departmentId, string designation, DateTime? joiningDate, string emoji)
        {
            string sql = @"
                INSERT INTO Employees (EmployeeCode, FirstName, LastName, Email, Mobile, DepartmentId, Designation, JoiningDate, Emoji, IsActive, CreatedAt, UpdatedAt)
                VALUES (@code, @first, @last, @email, @mobile, @deptId, @designation, @joining, @emoji, 1, @now, @now)";

            long id = DbHelper.ExecuteInsert(_connectionString, sql, new
            {
                code = employeeCode,
                first = firstName,
                last = lastName,
                email = email,
                mobile = mobile,
                deptId = departmentId,
                designation = designation,
                joining = joiningDate != null ? joiningDate.Value.ToString("o") : null,
                emoji = emoji ?? string.Empty,
                now = DateTime.UtcNow.ToString("o")
            });

            return (int)id;
        }

        public List<dynamic> GetAllEmployees()
        {
            string sql = @"
                SELECT e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Mobile, e.Designation, e.JoiningDate, e.Emoji, e.IsActive, d.Name as DepartmentName
                FROM Employees e
                LEFT JOIN Departments d ON e.DepartmentId = d.Id
                WHERE e.IsDeleted = 0
                ORDER BY e.FirstName";

            return DbHelper.Query(_connectionString, sql);
        }

        public bool UpdateDesignation(int employeeId, string designation, int? starterRewardPoints)
        {
            string sql = "UPDATE Employees SET Designation = @desig, UpdatedAt = @now WHERE Id = @id AND IsDeleted = 0";
            var rows = DbHelper.Execute(_connectionString, sql, new { desig = designation, now = DateTime.UtcNow.ToString("o"), id = employeeId });
            return rows > 0;
        }

        public dynamic GetEmployeeStatistics(int employeeId)
        {
            string sql = @"
                SELECT e.Id, e.FirstName, e.LastName, e.Designation, e.Emoji,
                       COUNT(t.Id) as TotalTasks,
                       SUM(CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END) as CompletedTasks,
                       COALESCE(SUM(tc.PointsEarned), 0) as TotalPointsEarned
                FROM Employees e
                LEFT JOIN Tasks t ON t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0
                LEFT JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE e.Id = @empId AND e.IsDeleted = 0
                GROUP BY e.Id";

            return DbHelper.QueryFirstOrDefault(_connectionString, sql, new { empId = employeeId });
        }

        /// <summary>
        /// Employee list with department and aggregate task/point figures for the admin grid.
        /// </summary>
        public List<dynamic> GetEmployeeOverview()
        {
            string sql = @"
                SELECT e.Id, e.EmployeeCode,
                       e.FirstName || ' ' || e.LastName as Name,
                       e.Designation,
                       COALESCE(d.Name, '-') as Department,
                       e.Emoji,
                       COUNT(DISTINCT t.Id) as TotalTasks,
                       COUNT(DISTINCT CASE WHEN t.Status = 'Completed' THEN t.Id END) as CompletedTasks,
                       COALESCE(SUM(tc.PointsEarned), 0) as TotalPoints
                FROM Employees e
                LEFT JOIN Departments d ON e.DepartmentId = d.Id
                LEFT JOIN Tasks t ON t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0
                LEFT JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE e.IsDeleted = 0
                GROUP BY e.Id
                ORDER BY Name";

            return DbHelper.Query(_connectionString, sql);
        }

        public List<dynamic> GetDepartments()
        {
            return DbHelper.Query(_connectionString,
                "SELECT Id, Name FROM Departments WHERE IsDeleted = 0 ORDER BY Name");
        }

        public List<dynamic> GetEmployeePerformanceComparison()        {
            string sql = @"
                SELECT e.Id, e.FirstName || ' ' || e.LastName as Name, e.Designation, e.Emoji,
                       COUNT(t.Id) as TotalTasks,
                       SUM(CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END) as CompletedTasks,
                       COALESCE(SUM(tc.PointsEarned), 0) as TotalPoints
                FROM Employees e
                LEFT JOIN Tasks t ON t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0
                LEFT JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE e.IsDeleted = 0
                GROUP BY e.Id
                ORDER BY TotalPoints DESC";

            return DbHelper.Query(_connectionString, sql);
        }

        /// <summary>
        /// Returns Admin Dashboard user table rows: USER NAME, DESIGNATION,
        /// AVERAGE PERFORMANCE, ACHIEVEMENT count, and USER Emoji.
        /// </summary>
        public List<dynamic> GetAdminUserListOverview()
        {
            string sql = @"
                SELECT e.Id as EmployeeId,
                       COALESCE(u.Id, 0) as UserId,
                       COALESCE(u.Username, e.EmployeeCode) as Username,
                       TRIM(e.FirstName || ' ' || e.LastName) as UserName,
                       COALESCE(NULLIF(e.Designation, ''), '-') as Designation,
                       COALESCE(r.Name, 'Employee') as RoleName,
                       COALESCE(NULLIF(e.Emoji, ''), '') as UserEmoji,
                       COALESCE((SELECT ROUND(AVG(dps.PerformanceScore), 1)
                                 FROM DailyPerformanceSummary dps
                                 WHERE dps.EmployeeId = e.Id), 0) as AveragePerformance,
                       (SELECT COUNT(*) FROM AchievementHistory ah WHERE ah.EmployeeId = e.Id) as AchievementCount,
                       (SELECT COUNT(DISTINCT NULLIF(TRIM(t.FileReferenceNumber), ''))
                        FROM Tasks t WHERE t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0) as TotalFiles
                FROM Employees e
                LEFT JOIN Users u ON u.EmployeeId = e.Id AND u.IsDeleted = 0
                LEFT JOIN Roles r ON u.RoleId = r.Id
                WHERE e.IsDeleted = 0
                ORDER BY CASE WHEN r.Name = 'Administrator' THEN 0 ELSE 1 END, UserName";

            return DbHelper.Query(_connectionString, sql);
        }
    }
}
