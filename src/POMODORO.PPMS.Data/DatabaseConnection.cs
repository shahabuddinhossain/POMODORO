using System;
using System.IO;
using System.Reflection;

namespace POMODORO.PPMS.Data
{
    public static class DatabaseConnection
    {
        private static string _dbPath;

        static DatabaseConnection()
        {
            string exeDir = Path.GetDirectoryName(Assembly.GetEntryAssembly() != null
                ? Assembly.GetEntryAssembly().Location
                : AppContext.BaseDirectory);
            string dataDir = Path.Combine(exeDir, "data");
            Directory.CreateDirectory(dataDir);
            _dbPath = Path.Combine(dataDir, "local_user.db");
        }

        public static string DbPath
        {
            get { return _dbPath; }
        }

        public static SQLiteConnection CreateConnection()
        {
            string connString = "DataSource=" + _dbPath;
            return new SQLiteConnection(connString);
        }
    }
}
