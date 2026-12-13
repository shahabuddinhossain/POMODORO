using System;
using System.Collections.Generic;
using POMODORO.PPMS.Core.Entities;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Manages admin-defined Standard Task Templates and their ordered Standard Sub-Tasks.
    /// Multi-table writes execute inside transactions and preserve historical references via soft-delete.
    /// </summary>
    public class StandardTemplateService
    {
        private readonly string _connectionString;

        public StandardTemplateService(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            _connectionString = connectionString;
        }

        public List<dynamic> GetTaskTypes(bool standardOnly)
        {
            string sql = standardOnly
                ? "SELECT Id, CategoryId, Name, StandardTimeMinutes, IsStandard FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = 1 ORDER BY Name"
                : "SELECT Id, CategoryId, Name, StandardTimeMinutes, IsStandard FROM TaskTypes WHERE IsDeleted = 0 ORDER BY IsStandard DESC, Name";

            return DbHelper.Query(_connectionString, sql);
        }

        public List<dynamic> GetAllTemplates()
        {
            string sql = @"
                SELECT st.Id,
                       st.TemplateName,
                       COALESCE(st.Description, '') as Description,
                       st.TaskTypeId,
                       COALESCE(tt.Name, 'Standard File Task') as TaskTypeName,
                       COUNT(sst.Id) as SubTaskCount,
                       COALESCE(SUM(sst.StandardTimeMinutes), 0) as TotalStandardMinutes,
                       st.CreatedAt,
                       st.UpdatedAt
                FROM StandardTemplates st
                LEFT JOIN TaskTypes tt ON st.TaskTypeId = tt.Id
                LEFT JOIN StandardSubTasks sst ON sst.TemplateId = st.Id AND sst.IsDeleted = 0
                WHERE st.IsDeleted = 0
                GROUP BY st.Id
                ORDER BY st.TemplateName";

            return DbHelper.Query(_connectionString, sql);
        }

        public StandardTemplate GetTemplateWithSubTasks(int templateId)
        {
            dynamic row = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT Id, TemplateName, COALESCE(Description, '') as Description, TaskTypeId, CreatedByUserId
                FROM StandardTemplates
                WHERE Id = @id AND IsDeleted = 0",
                new { id = templateId });

            if (row == null)
                return null;

            var template = new StandardTemplate();
            template.Id = Convert.ToInt32(row.Id);
            template.TemplateName = Convert.ToString(row.TemplateName);
            template.Description = Convert.ToString(row.Description);
            template.TaskTypeId = row.TaskTypeId != null ? (int?)Convert.ToInt32(row.TaskTypeId) : null;
            template.CreatedByUserId = row.CreatedByUserId != null ? (int?)Convert.ToInt32(row.CreatedByUserId) : null;

            List<dynamic> subRows = DbHelper.Query(_connectionString, @"
                SELECT Id, TemplateId, SubTaskName, StandardTimeMinutes, SortOrder
                FROM StandardSubTasks
                WHERE TemplateId = @templateId AND IsDeleted = 0
                ORDER BY SortOrder, Id",
                new { templateId = templateId });

            foreach (dynamic sub in subRows)
            {
                var item = new StandardSubTask();
                item.Id = Convert.ToInt32(sub.Id);
                item.TemplateId = Convert.ToInt32(sub.TemplateId);
                item.SubTaskName = Convert.ToString(sub.SubTaskName);
                item.StandardTimeMinutes = Convert.ToInt32(sub.StandardTimeMinutes);
                item.SortOrder = Convert.ToInt32(sub.SortOrder);
                template.SubTasks.Add(item);
            }

            return template;
        }

        public int CreateTemplate(
            string templateName,
            string description,
            int? taskTypeId,
            int? createdByUserId,
            List<StandardSubTask> subTasks)
        {
            ValidateTemplateInput(templateName, subTasks);
            string trimmedName = templateName.Trim();

            long existingCount = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM StandardTemplates WHERE TemplateName = @name COLLATE NOCASE AND IsDeleted = 0",
                new { name = trimmedName });

            if (existingCount > 0)
                throw new InvalidOperationException("A standard template with that name already exists.");

            int resolvedTaskTypeId = ResolveStandardTaskTypeId(taskTypeId);
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    long templateId;
                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO StandardTemplates (TemplateName, Description, TaskTypeId, CreatedByUserId, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES (@name, @desc, @taskTypeId, @userId, @now, @now, 0)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            name = trimmedName,
                            desc = description ?? string.Empty,
                            taskTypeId = resolvedTaskTypeId,
                            userId = createdByUserId,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        templateId = cmd.LastInsertRowId();
                    }

                    InsertSubTasks(connection, (int)templateId, subTasks, now);
                    WriteAudit(connection, createdByUserId, "CREATE_TEMPLATE", "StandardTemplates",
                        string.Empty, string.Format("TemplateId={0};Name={1};SubTasks={2}", templateId, trimmedName, subTasks.Count));

                    ExecuteNonQuery(connection, "COMMIT", null);
                    return (int)templateId;
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public void UpdateTemplate(
            int templateId,
            string templateName,
            string description,
            int? taskTypeId,
            int? updatedByUserId,
            List<StandardSubTask> subTasks)
        {
            if (templateId <= 0)
                throw new ArgumentException("A valid template ID is required.", "templateId");

            ValidateTemplateInput(templateName, subTasks);
            string trimmedName = templateName.Trim();

            long exists = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM StandardTemplates WHERE Id = @id AND IsDeleted = 0",
                new { id = templateId });
            if (exists == 0)
                throw new InvalidOperationException("Standard template was not found.");

            long duplicate = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM StandardTemplates WHERE TemplateName = @name COLLATE NOCASE AND Id <> @id AND IsDeleted = 0",
                new { name = trimmedName, id = templateId });
            if (duplicate > 0)
                throw new InvalidOperationException("Another standard template already uses that name.");

            int resolvedTaskTypeId = ResolveStandardTaskTypeId(taskTypeId);
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    ExecuteNonQuery(connection, @"
                        UPDATE StandardTemplates
                        SET TemplateName = @name, Description = @desc, TaskTypeId = @taskTypeId, UpdatedAt = @now
                        WHERE Id = @id AND IsDeleted = 0",
                        new
                        {
                            name = trimmedName,
                            desc = description ?? string.Empty,
                            taskTypeId = resolvedTaskTypeId,
                            now = now,
                            id = templateId
                        });

                    // Soft-delete previous sub-tasks to preserve foreign key references in historical SubTaskInstances.
                    ExecuteNonQuery(connection, @"
                        UPDATE StandardSubTasks
                        SET IsDeleted = 1, UpdatedAt = @now
                        WHERE TemplateId = @templateId AND IsDeleted = 0",
                        new { now = now, templateId = templateId });

                    InsertSubTasks(connection, templateId, subTasks, now);
                    WriteAudit(connection, updatedByUserId, "UPDATE_TEMPLATE", "StandardTemplates",
                        string.Format("TemplateId={0}", templateId),
                        string.Format("Name={0};SubTasks={1}", trimmedName, subTasks.Count));

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        public void DeleteTemplate(int templateId, int? deletedByUserId)
        {
            if (templateId <= 0)
                throw new ArgumentException("A valid template ID is required.", "templateId");

            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    ExecuteNonQuery(connection, @"
                        UPDATE StandardTemplates
                        SET IsDeleted = 1, UpdatedAt = @now
                        WHERE Id = @id AND IsDeleted = 0",
                        new { now = now, id = templateId });

                    ExecuteNonQuery(connection, @"
                        UPDATE StandardSubTasks
                        SET IsDeleted = 1, UpdatedAt = @now
                        WHERE TemplateId = @templateId AND IsDeleted = 0",
                        new { now = now, templateId = templateId });

                    WriteAudit(connection, deletedByUserId, "DELETE_TEMPLATE", "StandardTemplates",
                        string.Format("TemplateId={0}", templateId), "IsDeleted=1");

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        private int ResolveStandardTaskTypeId(int? requestedTaskTypeId)
        {
            if (requestedTaskTypeId.HasValue && requestedTaskTypeId.Value > 0)
            {
                long valid = DbHelper.ExecuteScalarLong(_connectionString,
                    "SELECT COUNT(*) FROM TaskTypes WHERE Id = @id AND IsDeleted = 0 AND IsStandard = 1",
                    new { id = requestedTaskTypeId.Value });
                if (valid > 0)
                    return requestedTaskTypeId.Value;
                throw new ArgumentException("Selected task type is invalid or not a standard task type.", "taskTypeId");
            }

            long defaultId = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Id FROM TaskTypes WHERE IsDeleted = 0 AND IsStandard = 1 ORDER BY Id LIMIT 1");
            if (defaultId <= 0)
                throw new InvalidOperationException("No standard task type is configured in the database.");

            return (int)defaultId;
        }

        private static void ValidateTemplateInput(string templateName, List<StandardSubTask> subTasks)
        {
            if (string.IsNullOrEmpty(templateName) || string.IsNullOrEmpty(templateName.Trim()))
                throw new ArgumentException("Template name is required.", "templateName");

            if (subTasks == null || subTasks.Count == 0)
                throw new ArgumentException("At least one standard sub-task is required.", "subTasks");

            for (int i = 0; i < subTasks.Count; i++)
            {
                StandardSubTask sub = subTasks[i];
                if (sub == null || string.IsNullOrEmpty(sub.SubTaskName) || string.IsNullOrEmpty(sub.SubTaskName.Trim()))
                    throw new ArgumentException(string.Format("Sub-task #{0} name is required.", i + 1), "subTasks");

                if (sub.StandardTimeMinutes <= 0)
                    throw new ArgumentException(string.Format("Sub-task '{0}' must have standard minutes > 0.", sub.SubTaskName.Trim()), "subTasks");
            }
        }

        private static void InsertSubTasks(SQLiteConnection connection, int templateId, List<StandardSubTask> subTasks, string now)
        {
            for (int i = 0; i < subTasks.Count; i++)
            {
                StandardSubTask sub = subTasks[i];
                int sortOrder = sub.SortOrder > 0 ? sub.SortOrder : (i + 1);
                ExecuteNonQuery(connection, @"
                    INSERT INTO StandardSubTasks (TemplateId, SubTaskName, StandardTimeMinutes, SortOrder, CreatedAt, UpdatedAt, IsDeleted)
                    VALUES (@templateId, @name, @minutes, @sortOrder, @now, @now, 0)",
                    new
                    {
                        templateId = templateId,
                        name = sub.SubTaskName.Trim(),
                        minutes = sub.StandardTimeMinutes,
                        sortOrder = sortOrder,
                        now = now
                    });
            }
        }

        private static void WriteAudit(SQLiteConnection connection, int? userId, string action, string entity, string oldValues, string newValues)
        {
            ExecuteNonQuery(connection, @"
                INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                VALUES (@userId, @action, @entity, @oldValues, @newValues, @machine)",
                new
                {
                    userId = userId,
                    action = action,
                    entity = entity,
                    oldValues = oldValues ?? string.Empty,
                    newValues = newValues ?? string.Empty,
                    machine = Environment.MachineName
                });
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
