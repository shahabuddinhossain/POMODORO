using System;
using System.Collections.Generic;
using System.Dynamic;

namespace POMODORO.PPMS.Data
{
    /// <summary>
    /// Thin helper over the native SQLite wrapper.
    /// Parameters are bound by name (not by position) so the order of properties on the
    /// anonymous parameter object never has to match the order of '@name' tokens in the SQL.
    /// </summary>
    public static class DbHelper
    {
        public static int Execute(string connectionString, string sql, object parameters = null)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    BindParameters(cmd, parameters);
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        public static List<dynamic> Query(string connectionString, string sql, object parameters = null)
        {
            var results = new List<dynamic>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    BindParameters(cmd, parameters);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            results.Add(ReadRow(reader));
                    }
                }
            }
            return results;
        }

        public static dynamic QueryFirstOrDefault(string connectionString, string sql, object parameters = null)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    BindParameters(cmd, parameters);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            return ReadRow(reader);
                        return null;
                    }
                }
            }
        }

        public static object ExecuteScalar(string connectionString, string sql, object parameters = null)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    BindParameters(cmd, parameters);
                    return cmd.ExecuteScalar();
                }
            }
        }

        public static long ExecuteScalarLong(string connectionString, string sql, object parameters = null)
        {
            object value = ExecuteScalar(connectionString, sql, parameters);
            if (value == null)
                return 0;

            if (value is long)
                return (long)value;
            if (value is int)
                return (int)value;
            if (value is double)
                return (long)(double)value;
            if (value is decimal)
                return (long)(decimal)value;

            long parsed;
            if (long.TryParse(Convert.ToString(value), out parsed))
                return parsed;

            return 0;
        }

        /// <summary>
        /// Runs a single INSERT/UPDATE statement and returns sqlite3_last_insert_rowid().
        /// Use this instead of appending "SELECT last_insert_rowid();" to the statement,
        /// because a prepared statement only contains its first SQL statement.
        /// </summary>
        public static long ExecuteInsert(string connectionString, string sql, object parameters = null)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                using (var cmd = new SQLiteCommand(conn, sql))
                {
                    BindParameters(cmd, parameters);
                    cmd.ExecuteNonQuery();
                    return cmd.LastInsertRowId();
                }
            }
        }

        private static dynamic ReadRow(SQLiteDataReader reader)
        {
            dynamic row = new ExpandoObject();
            var rowDict = (IDictionary<string, object>)row;
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string colName = reader.GetName(i);
                object val = reader.GetValue(i);
                rowDict[colName] = val;
            }
            return row;
        }

        public static void BindParameters(SQLiteCommand cmd, object parameters)
        {
            if (parameters == null)
                return;

            var boundIndexes = new HashSet<int>();
            var properties = parameters.GetType().GetProperties();

            foreach (var property in properties)
            {
                int index = cmd.ParameterIndex("@" + property.Name);
                if (index <= 0)
                    continue; // property is not referenced by this statement

                cmd.BindParameter(index, property.GetValue(parameters, null));
                boundIndexes.Add(index);
            }

            int parameterCount = cmd.ParameterCount();
            for (int i = 1; i <= parameterCount; i++)
            {
                if (!boundIndexes.Contains(i))
                {
                    throw new Exception(string.Format(
                        "SQL parameter at position {0} was not supplied. Every '@name' used in the statement needs a matching property on the parameter object.",
                        i));
                }
            }
        }
    }
}
