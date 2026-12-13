using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace POMODORO.PPMS.Data
{
    public class MigrationInfo
    {
        public int Version { get; set; }
        public string ScriptName { get; set; }
        public string Sql { get; set; }
    }

    public class MigrationManager
    {
        private string _connectionString;
        private string _migrationsFolder;

        public MigrationManager(string connectionString, string migrationsFolder)
        {
            _connectionString = connectionString;
            _migrationsFolder = migrationsFolder;
        }

        public void Migrate()
        {
            if (!Directory.Exists(_migrationsFolder))
                return;

            using (var connection = new SQLiteConnection(_connectionString))
            {
                using (var cmd = new SQLiteCommand(connection, @"
                    CREATE TABLE IF NOT EXISTS SchemaVersion (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Version INTEGER NOT NULL,
                        ScriptName TEXT NOT NULL,
                        AppliedAt TEXT NOT NULL)"))
                {
                    cmd.ExecuteNonQuery();
                }

                var applied = new List<int>();
                using (var cmd = new SQLiteCommand(connection, "SELECT Version FROM SchemaVersion"))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            applied.Add(reader.GetInt32(0));
                    }
                }

                var migrations = GetMigrationsFromFolder();
                foreach (var migration in migrations)
                {
                    if (applied.Contains(migration.Version))
                        continue;

                    using (var tx = new SQLiteCommand(connection, "BEGIN TRANSACTION"))
                        tx.ExecuteNonQuery();

                    try
                    {
                        // The migration script contains many statements, so it must be
                        // executed with sqlite3_exec rather than a single prepared statement.
                        connection.ExecuteScript(migration.Sql);

                        using (var cmd = new SQLiteCommand(connection,
                            string.Format("INSERT INTO SchemaVersion (Version, ScriptName, AppliedAt) VALUES ({0}, '{1}', '{2}')",
                                migration.Version, migration.ScriptName.Replace("'", "''"), DateTime.UtcNow.ToString("o"))))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        using (var cmd = new SQLiteCommand(connection, "COMMIT"))
                            cmd.ExecuteNonQuery();
                    }
                    catch
                    {
                        try
                        {
                            using (var cmd = new SQLiteCommand(connection, "ROLLBACK"))
                                cmd.ExecuteNonQuery();
                        }
                        catch { }
                        throw;
                    }
                }
            }
        }

        private List<MigrationInfo> GetMigrationsFromFolder()
        {
            var result = new List<MigrationInfo>();
            if (!Directory.Exists(_migrationsFolder))
                return result;

            var files = Directory.GetFiles(_migrationsFolder, "*.sql", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.Ordinal);

            foreach (var file in files)
            {
                string sql = File.ReadAllText(file, Encoding.UTF8);
                string fileName = Path.GetFileName(file);
                string versionPart = fileName.Split('_')[0];
                int version;
                if (int.TryParse(versionPart, out version))
                {
                    result.Add(new MigrationInfo
                    {
                        Version = version,
                        ScriptName = fileName,
                        Sql = sql
                    });
                }
            }
            return result;
        }
    }
}
