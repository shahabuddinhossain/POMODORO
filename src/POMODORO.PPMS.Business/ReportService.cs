using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    public class ReportService
    {
        private string _connectionString;

        public ReportService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<dynamic> GetTaskTypeBreakdown(int employeeId, string period)
        {
            string dateFilter = "";
            switch (period)
            {
                case "Today": dateFilter = "AND t.CreatedAt >= date('now')"; break;
                case "ThisWeek": dateFilter = "AND t.CreatedAt >= date('now', '-7 days')"; break;
                case "ThisMonth": dateFilter = "AND t.CreatedAt >= date('now', 'start of month')"; break;
                case "ThisYear": dateFilter = "AND t.CreatedAt >= date('now', 'start of year')"; break;
            }

            string sql = string.Format(@"
                SELECT tt.Name as TaskType,
                       COUNT(t.Id) as TotalCount,
                       SUM(CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END) as CompletedCount,
                       COALESCE(SUM(tc.PointsEarned), 0) as TotalPoints
                FROM Tasks t
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                LEFT JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE t.AssignedToEmployeeId = @empId AND t.IsDeleted = 0 {0}
                GROUP BY tt.Id
                ORDER BY TotalCount DESC", dateFilter);

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId });
        }

        public List<dynamic> GetDepartmentComparison()
        {
            string sql = @"
                SELECT d.Name as Department,
                       COUNT(e.Id) as EmployeeCount,
                       COUNT(t.Id) as TotalTasks,
                       SUM(CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END) as CompletedTasks,
                       COALESCE(SUM(tc.PointsEarned), 0) as TotalPoints
                FROM Departments d
                LEFT JOIN Employees e ON e.DepartmentId = d.Id AND e.IsDeleted = 0
                LEFT JOIN Tasks t ON t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0
                LEFT JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE d.IsDeleted = 0
                GROUP BY d.Id
                ORDER BY TotalPoints DESC";

            return DbHelper.Query(_connectionString, sql);
        }

        public List<dynamic> GetMonthlyTrend(int employeeId, int months)
        {
            string sql = @"
                SELECT strftime('%Y-%m', PerformanceDate) as Month,
                       AVG(PerformanceScore) as AvgPerformance,
                       SUM(WorkHours) as TotalWorkHours
                FROM DailyPerformanceSummary
                WHERE EmployeeId = @empId
                  AND PerformanceDate >= date('now', '-' || @months || ' months')
                GROUP BY strftime('%Y-%m', PerformanceDate)
                ORDER BY Month";

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId, months = months });
        }

        public List<dynamic> GetTopPerformers(int limit)
        {
            string sql = @"
                SELECT e.Id, e.FirstName || ' ' || e.LastName as Name, e.Designation, e.Emoji,
                       COALESCE(SUM(tc.PointsEarned), 0) as TotalPoints,
                       COUNT(CASE WHEN t.Status = 'Completed' THEN 1 END) as CompletedTasks
                FROM Employees e
                LEFT JOIN Tasks t ON t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0
                LEFT JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE e.IsDeleted = 0
                GROUP BY e.Id
                ORDER BY TotalPoints DESC
                LIMIT @limit";

            return DbHelper.Query(_connectionString, sql, new { limit = limit });
        }

        public dynamic GetEmployeeDetailHeader(int employeeId)
        {
            return DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT e.Id, e.EmployeeCode,
                       TRIM(e.FirstName || ' ' || e.LastName) as FullName,
                       COALESCE(NULLIF(e.Designation, ''), '-') as Designation,
                       COALESCE(e.Email, '') as Email,
                       COALESCE(e.Mobile, '') as Mobile,
                       COALESCE(e.JoiningDate, '') as JoiningDate,
                       COALESCE(d.Name, '-') as DepartmentName,
                       COUNT(DISTINCT NULLIF(TRIM(t.FileReferenceNumber), '')) as TotalFiles
                FROM Employees e
                LEFT JOIN Departments d ON e.DepartmentId = d.Id
                LEFT JOIN Tasks t ON t.AssignedToEmployeeId = e.Id AND t.IsDeleted = 0
                WHERE e.Id = @empId AND e.IsDeleted = 0
                GROUP BY e.Id",
                new { empId = employeeId });
        }

        /// <summary>
        /// Returns per-template / task-type counts across All-Time, ThisYear, ThisMonth,
        /// ThisWeek, and Today for clicking a user in Admin User Statistics.
        /// </summary>
        public List<dynamic> GetEmployeeTaskBreakdownMatrix(int employeeId)
        {
            string sql = @"
                SELECT COALESCE(st.TemplateName, tt.Name) as CategoryName,
                       CASE WHEN tt.IsStandard = 1 THEN 'Standard' ELSE 'Custom (Non-Countable)' END as Kind,
                       COUNT(t.Id) as TotalCount,
                       SUM(CASE WHEN substr(t.CreatedAt, 1, 10) >= date('now', 'start of year') THEN 1 ELSE 0 END) as ThisYear,
                       SUM(CASE WHEN substr(t.CreatedAt, 1, 10) >= date('now', 'start of month') THEN 1 ELSE 0 END) as ThisMonth,
                       SUM(CASE WHEN substr(t.CreatedAt, 1, 10) >= date('now', '-7 days') THEN 1 ELSE 0 END) as ThisWeek,
                       SUM(CASE WHEN substr(t.CreatedAt, 1, 10) = date('now') THEN 1 ELSE 0 END) as Today,
                       SUM(CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END) as CompletedCount,
                       COALESCE(SUM(t.StandardTimeMinutes), 0) as TotalRequiredMinutes,
                       COALESCE(SUM(CASE WHEN t.Status = 'Completed' THEN t.ActualTimeMinutes ELSE 0 END), 0) as TotalCompletionMinutes
                FROM Tasks t
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                LEFT JOIN StandardTemplates st ON t.TemplateId = st.Id
                WHERE t.AssignedToEmployeeId = @empId AND t.IsDeleted = 0
                GROUP BY COALESCE(st.TemplateName, tt.Name), tt.IsStandard
                ORDER BY tt.IsStandard DESC, TotalCount DESC, CategoryName";

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId });
        }

        public static string BuildCsvReport(string title, IList<string> headers, IList<IList<string>> rows, string summaryLine)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(title))
                sb.AppendLine(EscapeCsv(title));
            if (!string.IsNullOrEmpty(summaryLine))
                sb.AppendLine(EscapeCsv(summaryLine));
            if (!string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(summaryLine))
                sb.AppendLine();

            if (headers != null && headers.Count > 0)
            {
                for (int i = 0; i < headers.Count; i++)
                {
                    if (i > 0) sb.Append(",");
                    sb.Append(EscapeCsv(headers[i]));
                }
                sb.AppendLine();
            }

            if (rows != null)
            {
                foreach (IList<string> row in rows)
                {
                    if (row == null) continue;
                    for (int i = 0; i < row.Count; i++)
                    {
                        if (i > 0) sb.Append(",");
                        sb.Append(EscapeCsv(row[i]));
                    }
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        public static string BuildHtmlReport(string title, string companyName, IList<string> headers, IList<IList<string>> rows, string summaryLine)
        {
            var sb = new StringBuilder();
            string cleanTitle = string.IsNullOrEmpty(title) ? "POMODORO PPMS Report" : title;
            string cleanCompany = string.IsNullOrEmpty(companyName) ? "POMODORO PPMS" : companyName;

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\" />");
            sb.AppendFormat("<title>{0}</title>\r\n", HtmlEncode(cleanTitle));
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:'Segoe UI',Arial,sans-serif;margin:24px;background:#f8fafc;color:#1e293b;}");
            sb.AppendLine(".card{background:#fff;border:1px solid #cbd5e1;border-radius:8px;padding:20px;box-shadow:0 1px 3px rgba(0,0,0,.06);}");
            sb.AppendLine("h1{margin:0 0 4px 0;font-size:20px;color:#0f172a;}");
            sb.AppendLine(".meta{color:#475569;font-size:13px;margin-bottom:12px;}");
            sb.AppendLine(".summary{background:#eff6ff;border-left:4px solid #2563eb;padding:10px 12px;margin-bottom:16px;font-weight:600;color:#1e3a8a;}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:13px;}");
            sb.AppendLine("th{background:#1e293b;color:#fff;text-align:left;padding:9px 10px;}");
            sb.AppendLine("td{border-bottom:1px solid #e2e8f0;padding:8px 10px;}");
            sb.AppendLine("tr:nth-child(even) td{background:#f8fafc;}");
            sb.AppendLine("@media print{body{background:#fff;margin:0;}.card{border:none;box-shadow:none;}}");
            sb.AppendLine("</style></head><body><div class=\"card\">");
            sb.AppendFormat("<h1>{0}</h1>\r\n", HtmlEncode(cleanTitle));
            sb.AppendFormat("<div class=\"meta\">{0} &bull; Generated {1:yyyy-MM-dd HH:mm}</div>\r\n",
                HtmlEncode(cleanCompany), DateTime.Now);

            if (!string.IsNullOrEmpty(summaryLine))
                sb.AppendFormat("<div class=\"summary\">{0}</div>\r\n", HtmlEncode(summaryLine));

            sb.AppendLine("<table><thead><tr>");
            if (headers != null)
            {
                foreach (string h in headers)
                    sb.AppendFormat("<th>{0}</th>", HtmlEncode(h));
            }
            sb.AppendLine("</tr></thead><tbody>");

            if (rows != null)
            {
                foreach (IList<string> row in rows)
                {
                    if (row == null) continue;
                    sb.Append("<tr>");
                    foreach (string cell in row)
                        sb.AppendFormat("<td>{0}</td>", HtmlEncode(cell));
                    sb.AppendLine("</tr>");
                }
            }

            sb.AppendLine("</tbody></table></div></body></html>");
            return sb.ToString();
        }

        private static string EscapeCsv(string value)
        {
            string s = value ?? string.Empty;
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\r') >= 0 || s.IndexOf('\n') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private static string HtmlEncode(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }
    }
}
