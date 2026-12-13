using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using POMODORO.PPMS.Core.Entities;

namespace POMODORO.PPMS.Data
{
    public class Repository<T> where T : BaseEntity
    {
        private string _connectionString;
        private string _tableName;
        private string _columns;

        public Repository(string connectionString, string tableName)
        {
            _connectionString = connectionString;
            _tableName = tableName;
            _columns = "Id, CreatedAt, UpdatedAt, IsDeleted";
        }

        public Task<int> InsertAsync(T entity)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                string sql = string.Format(
                    "INSERT INTO {0} (CreatedAt, UpdatedAt, IsDeleted) VALUES (@p1, @p2, @p3)",
                    _tableName);

                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    cmd.BindParameter(1, entity.CreatedAt.ToString("o"));
                    cmd.BindParameter(2, entity.UpdatedAt != null ? entity.UpdatedAt.Value.ToString("o") : (object)null);
                    cmd.BindParameter(3, entity.IsDeleted ? 1 : 0);
                    cmd.ExecuteNonQuery();
                    entity.Id = (int)cmd.LastInsertRowId();
                    return Task.FromResult(entity.Id);
                }
            }
        }

        public Task<T> GetByIdAsync(int id)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                string sql = string.Format(
                    "SELECT {0} FROM {1} WHERE Id = @p1 AND IsDeleted = 0",
                    _columns, _tableName);

                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    cmd.BindParameter(1, id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            T entity = CreateEntity(reader);
                            return Task.FromResult(entity);
                        }
                        return Task.FromResult<T>(null);
                    }
                }
            }
        }

        public Task<IEnumerable<T>> GetAllAsync()
        {
            var results = new List<T>();
            using (var conn = new SQLiteConnection(_connectionString))
            {
                string sql = string.Format(
                    "SELECT {0} FROM {1} WHERE IsDeleted = 0",
                    _columns, _tableName);

                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            T entity = CreateEntity(reader);
                            results.Add(entity);
                        }
                    }
                }
            }
            return Task.FromResult<IEnumerable<T>>(results);
        }

        public Task<bool> UpdateAsync(T entity)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                entity.UpdatedAt = DateTime.UtcNow;

                string sql = string.Format(
                    "UPDATE {0} SET UpdatedAt = @p1, IsDeleted = @p2 WHERE Id = @p3 AND IsDeleted = 0",
                    _tableName);

                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    cmd.BindParameter(1, entity.UpdatedAt.Value.ToString("o"));
                    cmd.BindParameter(2, entity.IsDeleted ? 1 : 0);
                    cmd.BindParameter(3, entity.Id);
                    var rows = cmd.ExecuteNonQuery();
                    return Task.FromResult(rows > 0);
                }
            }
        }

        public Task<bool> SoftDeleteAsync(int id)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                string sql = string.Format(
                    "UPDATE {0} SET IsDeleted = 1, UpdatedAt = @p1 WHERE Id = @p2 AND IsDeleted = 0",
                    _tableName);

                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    cmd.BindParameter(1, DateTime.UtcNow.ToString("o"));
                    cmd.BindParameter(2, id);
                    var rows = cmd.ExecuteNonQuery();
                    return Task.FromResult(rows > 0);
                }
            }
        }

        public Task<int> ExecuteAsync(string sql, object parameters = null)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    if (parameters != null)
                    {
                        var props = parameters.GetType().GetProperties();
                        int index = 1;
                        foreach (var prop in props)
                        {
                            cmd.BindParameter(index, prop.GetValue(parameters));
                            index++;
                        }
                    }
                    return Task.FromResult(cmd.ExecuteNonQuery());
                }
            }
        }

        public Task<IEnumerable<T>> QueryAsync(string sql, object parameters = null)
        {
            var results = new List<T>();
            using (var conn = new SQLiteConnection(_connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    if (parameters != null)
                    {
                        var props = parameters.GetType().GetProperties();
                        int index = 1;
                        foreach (var prop in props)
                        {
                            cmd.BindParameter(index, prop.GetValue(parameters));
                            index++;
                        }
                    }
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            T entity = CreateEntity(reader);
                            results.Add(entity);
                        }
                    }
                }
            }
            return Task.FromResult<IEnumerable<T>>(results);
        }

        public Task<T> QueryFirstOrDefaultAsync(string sql, object parameters = null)
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    if (parameters != null)
                    {
                        var props = parameters.GetType().GetProperties();
                        int index = 1;
                        foreach (var prop in props)
                        {
                            cmd.BindParameter(index, prop.GetValue(parameters));
                            index++;
                        }
                    }
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            return Task.FromResult(CreateEntity(reader));
                        return Task.FromResult<T>(null);
                    }
                }
            }
        }

        private T CreateEntity(SQLiteDataReader reader)
        {
            T entity = (T)Activator.CreateInstance(typeof(T));
            var props = typeof(T).GetProperties();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string colName = reader.GetName(i);
                foreach (var prop in props)
                {
                    if (prop.Name.Equals(colName, StringComparison.OrdinalIgnoreCase) && prop.CanWrite)
                    {
                        object val = reader.GetValue(i);
                        if (val != null)
                        {
                            if (prop.PropertyType == typeof(int))
                                prop.SetValue(entity, Convert.ToInt32(val));
                            else if (prop.PropertyType == typeof(string))
                                prop.SetValue(entity, Convert.ToString(val));
                            else if (prop.PropertyType == typeof(DateTime))
                                prop.SetValue(entity, Convert.ToDateTime(val));
                            else if (prop.PropertyType == typeof(bool))
                                prop.SetValue(entity, Convert.ToBoolean(val));
                            else if (prop.PropertyType == typeof(int?))
                                prop.SetValue(entity, Convert.ToInt32(val));
                            else if (prop.PropertyType == typeof(DateTime?))
                                prop.SetValue(entity, Convert.ToDateTime(val));
                            else if (prop.PropertyType == typeof(bool?))
                                prop.SetValue(entity, Convert.ToBoolean(val));
                        }
                    }
                }
            }
            return entity;
        }
    }
}
