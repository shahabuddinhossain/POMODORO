using System;
using System.Collections.Generic;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Manages standard template-based file tasks, ad-hoc custom tasks, sub-task execution,
    /// duplicate standard-task prevention, and immutable Career/File PointLedger entries.
    /// </summary>
    public class TaskService
    {
        private readonly string _connectionString;

        public TaskService(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            _connectionString = connectionString;
        }

        public int CreateTask(int taskTypeId, int assignedToEmployeeId, string fileReferenceNumber, int standardTimeMinutes)
        {
            if (taskTypeId <= 0)
                throw new ArgumentException("A valid task type is required.", "taskTypeId");
            if (assignedToEmployeeId <= 0)
                throw new ArgumentException("A valid employee is required.", "assignedToEmployeeId");
            if (standardTimeMinutes < 0)
                throw new ArgumentOutOfRangeException("standardTimeMinutes", "Standard time cannot be negative.");

            string now = DateTime.UtcNow.ToString("o");
            string sql = @"
                INSERT INTO Tasks (FileReferenceNumber, TaskTypeId, AssignedToEmployeeId, StandardTimeMinutes, ActualTimeMinutes, Status, IsRework, CreatedAt, UpdatedAt)
                VALUES (@FileReferenceNumber, @TaskTypeId, @AssignedToEmployeeId, @StandardTimeMinutes, 0, 'Pending', 0, @now, @now)";

            long id = DbHelper.ExecuteInsert(_connectionString, sql, new
            {
                FileReferenceNumber = string.IsNullOrEmpty(fileReferenceNumber) ? string.Empty : fileReferenceNumber.Trim(),
                TaskTypeId = taskTypeId,
                AssignedToEmployeeId = assignedToEmployeeId,
                StandardTimeMinutes = standardTimeMinutes,
                now = now
            });

            return (int)id;
        }

        public int CreateTaskFromTemplate(int templateId, int assignedToEmployeeId, string fileReferenceNumber, bool isRework)
        {
            if (templateId <= 0)
                throw new ArgumentException("A valid standard template is required.", "templateId");
            if (assignedToEmployeeId <= 0)
                throw new ArgumentException("A valid employee is required.", "assignedToEmployeeId");
            if (string.IsNullOrEmpty(fileReferenceNumber) || string.IsNullOrEmpty(fileReferenceNumber.Trim()))
                throw new ArgumentException("File / Reference Number is required for standard template tasks.", "fileReferenceNumber");

            string cleanFileRef = fileReferenceNumber.Trim();
            var templateService = new StandardTemplateService(_connectionString);
            StandardTemplate template = templateService.GetTemplateWithSubTasks(templateId);
            if (template == null)
                throw new InvalidOperationException("Selected standard template does not exist.");
            if (template.SubTasks == null || template.SubTasks.Count == 0)
                throw new InvalidOperationException("Selected standard template has no sub-tasks.");

            int taskTypeId = template.TaskTypeId.HasValue && template.TaskTypeId.Value > 0
                ? template.TaskTypeId.Value
                : GetDefaultStandardTaskTypeId();

            if (!isRework && HasCompletedTemplateForFile(templateId, assignedToEmployeeId, cleanFileRef))
            {
                throw new InvalidOperationException(string.Format(
                    "Standard template '{0}' is already completed for file '{1}'. Mark as Rework if re-processing is required.",
                    template.TemplateName, cleanFileRef));
            }

            int totalStandardMinutes = 0;
            foreach (StandardSubTask sub in template.SubTasks)
                totalStandardMinutes += sub.StandardTimeMinutes;

            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    long taskId;
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO Tasks
                            (FileReferenceNumber, TaskTypeId, TemplateId, Title, AssignedToEmployeeId, StandardTimeMinutes, ActualTimeMinutes, Status, IsRework, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES
                            (@fileRef, @taskTypeId, @templateId, @title, @empId, @stdMinutes, 0, 'Pending', @isRework, @now, @now, 0)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            fileRef = cleanFileRef,
                            taskTypeId = taskTypeId,
                            templateId = templateId,
                            title = template.TemplateName,
                            empId = assignedToEmployeeId,
                            stdMinutes = totalStandardMinutes,
                            isRework = isRework ? 1 : 0,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        taskId = cmd.LastInsertRowId();
                    }

                    foreach (StandardSubTask sub in template.SubTasks)
                    {
                        ExecuteNonQuery(connection, @"
                            INSERT INTO SubTaskInstances
                                (TaskId, StandardSubTaskId, SubTaskName, StandardTimeMinutes, ActualTimeMinutes, Status, SortOrder, CreatedAt, UpdatedAt, IsDeleted)
                            VALUES
                                (@taskId, @stdSubId, @name, @stdMinutes, 0, 'Pending', @sortOrder, @now, @now, 0)",
                            new
                            {
                                taskId = (int)taskId,
                                stdSubId = sub.Id,
                                name = sub.SubTaskName,
                                stdMinutes = sub.StandardTimeMinutes,
                                sortOrder = sub.SortOrder,
                                now = now
                            });
                    }

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return (int)taskId;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public int CreateCustomTask(int assignedToEmployeeId, string title, string fileReferenceNumber)
        {
            return CreateCustomTaskWithSubTasks(assignedToEmployeeId, title, fileReferenceNumber, 0, null);
        }

        public int CreateCustomTaskWithSubTasks(int assignedToEmployeeId, string title, string fileReferenceNumber, List<string> subTaskNames)
        {
            return CreateCustomTaskWithSubTasks(assignedToEmployeeId, title, fileReferenceNumber, 0, subTaskNames);
        }

        public int CreateCustomTaskWithSubTasks(
            int assignedToEmployeeId,
            string title,
            string fileReferenceNumber,
            int requiredMinutes,
            List<string> subTaskNames)
        {
            if (assignedToEmployeeId <= 0)
                throw new ArgumentException("A valid employee is required.", "assignedToEmployeeId");
            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(title.Trim()))
                throw new ArgumentException("Custom task title is required.", "title");
            if (requiredMinutes < 0)
                throw new ArgumentOutOfRangeException("requiredMinutes", "Required minutes cannot be negative.");

            int customTaskTypeId = GetCustomTaskTypeId();
            string now = DateTime.UtcNow.ToString("o");
            string cleanFileRef = string.IsNullOrEmpty(fileReferenceNumber) ? string.Empty : fileReferenceNumber.Trim();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    long taskId;
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO Tasks
                            (FileReferenceNumber, TaskTypeId, TemplateId, Title, AssignedToEmployeeId, StandardTimeMinutes, ActualTimeMinutes, Status, IsRework, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES
                            (@fileRef, @taskTypeId, NULL, @title, @empId, @reqMinutes, 0, 'Pending', 0, @now, @now, 0)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            fileRef = cleanFileRef,
                            taskTypeId = customTaskTypeId,
                            title = title.Trim(),
                            empId = assignedToEmployeeId,
                            reqMinutes = requiredMinutes,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        taskId = cmd.LastInsertRowId();
                    }

                    if (subTaskNames != null)
                    {
                        int order = 1;
                        foreach (string rawName in subTaskNames)
                        {
                            if (string.IsNullOrEmpty(rawName) || string.IsNullOrEmpty(rawName.Trim()))
                                continue;

                            ExecuteNonQuery(connection, @"
                                INSERT INTO SubTaskInstances
                                    (TaskId, StandardSubTaskId, SubTaskName, StandardTimeMinutes, ActualTimeMinutes, Status, SortOrder, CreatedAt, UpdatedAt, IsDeleted)
                                VALUES
                                    (@taskId, NULL, @name, 0, 0, 'Pending', @sortOrder, @now, @now, 0)",
                                new
                                {
                                    taskId = (int)taskId,
                                    name = rawName.Trim(),
                                    sortOrder = order++,
                                    now = now
                                });
                        }
                    }

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return (int)taskId;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public List<dynamic> GetTasksByEmployee(int employeeId)
        {
            string sql = @"
                SELECT t.Id,
                       COALESCE(t.FileReferenceNumber, '') as FileReferenceNumber,
                       COALESCE(NULLIF(t.Title, ''), tt.Name) as TaskTitle,
                       tt.Name as TaskType,
                       tt.IsStandard,
                       t.TemplateId,
                       t.StandardTimeMinutes,
                       t.ActualTimeMinutes,
                       CASE
                           WHEN t.Status = 'Completed' THEN 0
                           WHEN t.StandardTimeMinutes > t.ActualTimeMinutes THEN t.StandardTimeMinutes - t.ActualTimeMinutes
                           ELSE 0
                       END as RemainingTimeMinutes,
                       t.Status,
                       t.IsRework,
                       t.CreatedAt
                FROM Tasks t
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE t.AssignedToEmployeeId = @empId AND t.IsDeleted = 0
                ORDER BY CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END, t.Id DESC";

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId });
        }

        public dynamic GetEmployeeTaskStatsSummary(int employeeId)
        {
            return DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT
                    COUNT(t.Id) as TotalTasks,
                    SUM(CASE WHEN t.Status = 'Completed' THEN 1 ELSE 0 END) as CompletedTasks,
                    SUM(CASE WHEN t.Status <> 'Completed' THEN 1 ELSE 0 END) as PendingTasks,
                    COALESCE(SUM(t.StandardTimeMinutes), 0) as TotalStandardMinutes,
                    COALESCE(SUM(t.ActualTimeMinutes), 0) as TotalActualMinutes,
                    COALESCE(SUM(CASE
                        WHEN t.Status = 'Completed' THEN 0
                        WHEN t.StandardTimeMinutes > t.ActualTimeMinutes THEN t.StandardTimeMinutes - t.ActualTimeMinutes
                        ELSE 0 END), 0) as TotalRemainingMinutes,
                    COUNT(DISTINCT NULLIF(TRIM(t.FileReferenceNumber), '')) as TotalFiles
                FROM Tasks t
                WHERE t.AssignedToEmployeeId = @empId AND t.IsDeleted = 0",
                new { empId = employeeId });
        }

        public List<dynamic> GetSubTasks(int taskId)
        {
            string sql = @"
                SELECT Id, TaskId, StandardSubTaskId, SubTaskName, StandardTimeMinutes, ActualTimeMinutes, Status, SortOrder
                FROM SubTaskInstances
                WHERE TaskId = @taskId AND IsDeleted = 0
                ORDER BY SortOrder, Id";

            return DbHelper.Query(_connectionString, sql, new { taskId = taskId });
        }

        public bool CompleteSubTask(int subTaskInstanceId, int employeeId, int actualTimeMinutes)
        {
            if (subTaskInstanceId <= 0)
                throw new ArgumentException("A valid sub-task ID is required.", "subTaskInstanceId");
            if (actualTimeMinutes < 0)
                throw new ArgumentOutOfRangeException("actualTimeMinutes", "Actual time cannot be negative.");

            dynamic subRow = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT s.Id, s.TaskId, s.Status as SubStatus, t.AssignedToEmployeeId, t.Status as TaskStatus
                FROM SubTaskInstances s
                INNER JOIN Tasks t ON s.TaskId = t.Id
                WHERE s.Id = @id AND s.IsDeleted = 0 AND t.IsDeleted = 0",
                new { id = subTaskInstanceId });

            if (subRow == null)
                return false;
            if (Convert.ToInt32(subRow.AssignedToEmployeeId) != employeeId)
                throw new InvalidOperationException("Cannot complete a sub-task assigned to another employee.");
            if (string.Equals(Convert.ToString(subRow.TaskStatus), "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Parent task is already completed and its history is locked.");

            int taskId = Convert.ToInt32(subRow.TaskId);
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    ExecuteNonQuery(connection, @"
                        UPDATE SubTaskInstances
                        SET ActualTimeMinutes = @actualTime, Status = 'Completed', UpdatedAt = @now
                        WHERE Id = @id AND IsDeleted = 0",
                        new { actualTime = actualTimeMinutes, now = now, id = subTaskInstanceId });

                    ExecuteNonQuery(connection, @"
                        UPDATE Tasks
                        SET ActualTimeMinutes = (
                            SELECT COALESCE(SUM(ActualTimeMinutes), 0)
                            FROM SubTaskInstances
                            WHERE TaskId = @taskId AND IsDeleted = 0
                        ),
                        Status = CASE WHEN Status = 'Pending' THEN 'InProgress' ELSE Status END,
                        UpdatedAt = @now
                        WHERE Id = @taskId AND IsDeleted = 0",
                        new { taskId = taskId, now = now });

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return true;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public bool CompleteTask(int taskId, int employeeId, int actualTimeMinutes, bool isRework)
        {
            if (taskId <= 0)
                throw new ArgumentException("A valid task ID is required.", "taskId");
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");
            if (actualTimeMinutes < 0)
                throw new ArgumentOutOfRangeException("actualTimeMinutes", "Actual time cannot be negative.");

            dynamic taskRow = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT t.Id, t.TaskTypeId, t.TemplateId, t.AssignedToEmployeeId, t.FileReferenceNumber,
                       t.Title, t.Status, t.IsRework, tt.IsStandard, tt.Name as TaskTypeName
                FROM Tasks t
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE t.Id = @taskId AND t.IsDeleted = 0",
                new { taskId = taskId });

            if (taskRow == null)
                return false;

            if (Convert.ToInt32(taskRow.AssignedToEmployeeId) != employeeId)
                throw new InvalidOperationException("You cannot complete a task assigned to another employee.");

            if (string.Equals(Convert.ToString(taskRow.Status), "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("This task is already completed. Completed task history cannot be overwritten.");

            int taskTypeId = Convert.ToInt32(taskRow.TaskTypeId);
            int? templateId = taskRow.TemplateId != null ? (int?)Convert.ToInt32(taskRow.TemplateId) : null;
            string fileRef = taskRow.FileReferenceNumber != null ? Convert.ToString(taskRow.FileReferenceNumber).Trim() : string.Empty;
            bool isStandard = Convert.ToInt32(taskRow.IsStandard) == 1;
            bool effectiveRework = isRework || Convert.ToInt32(taskRow.IsRework) == 1;

            if (isStandard && !effectiveRework && !string.IsNullOrEmpty(fileRef))
            {
                bool isDup = templateId.HasValue
                    ? HasCompletedTemplateForFile(templateId.Value, employeeId, fileRef)
                    : CheckDuplicateStandardTaskCompletion(taskTypeId, employeeId, fileRef);

                if (isDup)
                    throw new InvalidOperationException("Duplicate standard task completion is prohibited for this file reference.");
            }

            int points = 0;
            if (isStandard && !effectiveRework)
                points = CalculateStandardPoints(actualTimeMinutes);

            string now = DateTime.UtcNow.ToString("o");
            string taskLabel = !string.IsNullOrEmpty(Convert.ToString(taskRow.Title))
                ? Convert.ToString(taskRow.Title)
                : Convert.ToString(taskRow.TaskTypeName);

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    int updatedRows;
                    using (var cmd = new SQLiteCommand(connection, @"
                        UPDATE Tasks
                        SET ActualTimeMinutes = @actualTime, Status = 'Completed', IsRework = @isRework, UpdatedAt = @now
                        WHERE Id = @taskId AND AssignedToEmployeeId = @empId AND Status <> 'Completed' AND IsDeleted = 0"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            actualTime = actualTimeMinutes,
                            isRework = effectiveRework ? 1 : 0,
                            now = now,
                            taskId = taskId,
                            empId = employeeId
                        });
                        updatedRows = cmd.ExecuteNonQuery();
                    }

                    if (updatedRows == 0)
                        throw new InvalidOperationException("Task could not be marked as completed.");

                    ExecuteNonQuery(connection, @"
                        INSERT INTO TaskCompletions (TaskId, EmployeeId, CompletedAt, ActualTimeMinutes, PointsEarned, IsRework)
                        VALUES (@taskId, @empId, @now, @actualTime, @points, @isRework)",
                        new
                        {
                            taskId = taskId,
                            empId = employeeId,
                            now = now,
                            actualTime = actualTimeMinutes,
                            points = points,
                            isRework = effectiveRework ? 1 : 0
                        });

                    // Standard non-rework tasks award both Earned File Points and lifetime Career Points.
                    // Custom tasks and rework generate zero career/file points.
                    if (isStandard && !effectiveRework && points > 0)
                    {
                        string reason = string.IsNullOrEmpty(fileRef)
                            ? string.Format("Standard task completion: {0}", taskLabel)
                            : string.Format("Standard task completion ({0}): {1}", fileRef, taskLabel);

                        ExecuteNonQuery(connection, @"
                            INSERT INTO PointLedger (EmployeeId, PointType, Points, Reason, ReferenceId, ReferenceType, CreatedAt)
                            VALUES (@empId, 'File', @points, @reason, @taskId, 'Task', @now)",
                            new
                            {
                                empId = employeeId,
                                points = points,
                                reason = reason,
                                taskId = taskId,
                                now = now
                            });

                        ExecuteNonQuery(connection, @"
                            INSERT INTO PointLedger (EmployeeId, PointType, Points, Reason, ReferenceId, ReferenceType, CreatedAt)
                            VALUES (@empId, 'Career', @points, @reason, @taskId, 'Task', @now)",
                            new
                            {
                                empId = employeeId,
                                points = points,
                                reason = reason,
                                taskId = taskId,
                                now = now
                            });
                    }

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return true;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public bool CheckDuplicateStandardTaskCompletion(int taskTypeId, int employeeId, string fileReferenceNumber)
        {
            if (string.IsNullOrEmpty(fileReferenceNumber) || string.IsNullOrEmpty(fileReferenceNumber.Trim()))
                return false;

            string sql = @"
                SELECT COUNT(*)
                FROM Tasks t
                INNER JOIN TaskCompletions tc ON tc.TaskId = t.Id
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE t.TaskTypeId = @taskTypeId
                  AND t.AssignedToEmployeeId = @empId
                  AND t.IsDeleted = 0
                  AND tt.IsStandard = 1
                  AND t.IsRework = 0
                  AND tc.IsRework = 0
                  AND LOWER(TRIM(t.FileReferenceNumber)) = LOWER(TRIM(@fileRef))";

            long count = DbHelper.ExecuteScalarLong(_connectionString, sql, new
            {
                taskTypeId = taskTypeId,
                empId = employeeId,
                fileRef = fileReferenceNumber.Trim()
            });

            return count > 0;
        }

        public bool HasCompletedTemplateForFile(int templateId, int employeeId, string fileReferenceNumber)
        {
            if (string.IsNullOrEmpty(fileReferenceNumber) || string.IsNullOrEmpty(fileReferenceNumber.Trim()))
                return false;

            string sql = @"
                SELECT COUNT(*)
                FROM Tasks t
                INNER JOIN TaskCompletions tc ON tc.TaskId = t.Id
                WHERE t.TemplateId = @templateId
                  AND t.AssignedToEmployeeId = @empId
                  AND t.IsDeleted = 0
                  AND t.IsRework = 0
                  AND tc.IsRework = 0
                  AND LOWER(TRIM(t.FileReferenceNumber)) = LOWER(TRIM(@fileRef))";

            long count = DbHelper.ExecuteScalarLong(_connectionString, sql, new
            {
                templateId = templateId,
                empId = employeeId,
                fileRef = fileReferenceNumber.Trim()
            });

            return count > 0;
        }

        public dynamic GetEmployeePointSummary(int employeeId)
        {
            string sql = @"
                SELECT
                    COALESCE(SUM(CASE WHEN PointType = 'Career' THEN Points ELSE 0 END), 0) as CareerPoints,
                    COALESCE(SUM(CASE WHEN PointType = 'File' THEN Points ELSE 0 END), 0) as FilePoints,
                    COALESCE(SUM(CASE WHEN PointType = 'Reward' THEN Points ELSE 0 END), 0) as RewardPoints
                FROM PointLedger
                WHERE EmployeeId = @empId";

            return DbHelper.QueryFirstOrDefault(_connectionString, sql, new { empId = employeeId });
        }

        public List<dynamic> GetPointLedger(int employeeId, int limit)
        {
            string sql = @"
                SELECT Id, PointType, Points, COALESCE(Reason, '') as Reason, ReferenceId, ReferenceType, CreatedAt
                FROM PointLedger
                WHERE EmployeeId = @empId
                ORDER BY Id DESC
                LIMIT @limit";

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId, limit = limit });
        }

        /// <summary>
        /// Returns detailed task completion history for an employee filtered by period and search text.
        /// </summary>
        public List<dynamic> GetTaskCompletionHistory(int employeeId, string period, string searchText)
        {
            string dateClause = string.Empty;
            switch (period)
            {
                case "Today":
                    dateClause = "AND substr(tc.CompletedAt, 1, 10) = date('now')";
                    break;
                case "ThisWeek":
                    dateClause = "AND substr(tc.CompletedAt, 1, 10) >= date('now', '-7 days')";
                    break;
                case "ThisMonth":
                    dateClause = "AND substr(tc.CompletedAt, 1, 10) >= date('now', 'start of month')";
                    break;
                case "ThisYear":
                    dateClause = "AND substr(tc.CompletedAt, 1, 10) >= date('now', 'start of year')";
                    break;
            }

            string searchClause = string.Empty;
            string cleanSearch = searchText != null ? searchText.Trim() : string.Empty;
            if (!string.IsNullOrEmpty(cleanSearch))
            {
                searchClause = @"
                  AND (LOWER(COALESCE(t.FileReferenceNumber, '')) LIKE @search
                       OR LOWER(COALESCE(NULLIF(t.Title, ''), tt.Name)) LIKE @search
                       OR LOWER(tt.Name) LIKE @search)";
            }

            string sql = string.Format(@"
                SELECT tc.Id as CompletionId,
                       t.Id as TaskId,
                       tc.CompletedAt,
                       COALESCE(t.FileReferenceNumber, '') as FileReferenceNumber,
                       COALESCE(NULLIF(t.Title, ''), tt.Name) as TaskTitle,
                       tt.Name as TaskTypeName,
                       tt.IsStandard,
                       t.StandardTimeMinutes,
                       tc.ActualTimeMinutes,
                       (t.StandardTimeMinutes - tc.ActualTimeMinutes) as VarianceMinutes,
                       tc.PointsEarned,
                       tc.IsRework
                FROM TaskCompletions tc
                INNER JOIN Tasks t ON tc.TaskId = t.Id
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE tc.EmployeeId = @empId
                  AND t.IsDeleted = 0
                  {0}
                  {1}
                ORDER BY tc.CompletedAt DESC, tc.Id DESC", dateClause, searchClause);

            return DbHelper.Query(_connectionString, sql, new
            {
                empId = employeeId,
                search = "%" + cleanSearch.ToLowerInvariant() + "%"
            });
        }

        private int CalculateStandardPoints(int actualTimeMinutes)
        {
            int divisor = GetConfigInt("StandardTaskMinutesPerPoint", 10);
            if (divisor <= 0)
                divisor = 10;

            int minPoints = GetConfigInt("StandardTaskMinPoints", 1);
            if (minPoints < 0)
                minPoints = 1;

            return Math.Max(minPoints, actualTimeMinutes / divisor);
        }

        private int GetConfigInt(string key, int defaultValue)
        {
            long val = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = @key AND IsDeleted = 0",
                new { key = key });

            return val > 0 ? (int)val : defaultValue;
        }

        private int GetDefaultStandardTaskTypeId()
        {
            long id = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Id FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = 1 ORDER BY Id LIMIT 1");
            if (id <= 0)
                throw new InvalidOperationException("No standard task type found in the database.");
            return (int)id;
        }

        private int GetCustomTaskTypeId()
        {
            long id = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Id FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = 0 ORDER BY Id LIMIT 1");
            if (id <= 0)
                throw new InvalidOperationException("Custom task type is not configured in the database.");
            return (int)id;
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
