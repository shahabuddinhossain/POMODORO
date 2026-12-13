using System;
using System.Runtime.InteropServices;

namespace POMODORO.PPMS.Data
{
    public class SQLiteConnection : IDisposable
    {
        private IntPtr _db = IntPtr.Zero;
        private bool _disposed = false;

        public SQLiteConnection(string connectionString)
        {
            string dbPath = ExtractDataSource(connectionString);
            int flags = 0x00000002 | 0x00000004 | 0x00000040; // READWRITE | CREATE | URI
            int rc = SQLiteNative.OpenV2(dbPath, out _db, flags, IntPtr.Zero);
            if (rc != SQLiteNative.SQLITE_OK)
                throw new Exception(string.Format("Cannot open database: {0}", SQLiteNative.GetErrorMessage(_db)));

            EnableForeignKeys();
        }

        private static string ExtractDataSource(string connectionString)
        {
            if (connectionString.StartsWith("DataSource="))
                return connectionString.Substring("DataSource=".Length);
            return connectionString;
        }

        private void EnableForeignKeys()
        {
            IntPtr errMsg = IntPtr.Zero;
            int rc = SQLiteNative.Exec(_db, "PRAGMA foreign_keys = ON;", IntPtr.Zero, IntPtr.Zero, out errMsg);
            if (rc != SQLiteNative.SQLITE_OK)
                throw new Exception(string.Format("Cannot enable foreign keys: {0}", SQLiteNative.GetErrorMessage(_db)));
        }

        public IntPtr Handle
        {
            get { return _db; }
        }

        /// <summary>
        /// Executes a script that may contain multiple SQL statements (used by schema migrations).
        /// sqlite3_exec runs every statement in the supplied text.
        /// </summary>
        public void ExecuteScript(string sql)
        {
            if (string.IsNullOrEmpty(sql))
                return;

            IntPtr errMsg = IntPtr.Zero;
            int rc = SQLiteNative.Exec(_db, sql, IntPtr.Zero, IntPtr.Zero, out errMsg);
            try
            {
                if (rc != SQLiteNative.SQLITE_OK)
                {
                    string message = errMsg != IntPtr.Zero
                        ? SQLiteNative.PtrToStringUtf8(errMsg)
                        : SQLiteNative.GetErrorMessage(_db);
                    throw new Exception(string.Format("Cannot execute script: {0}", message));
                }
            }
            finally
            {
                if (errMsg != IntPtr.Zero)
                    SQLiteNative.Free(errMsg);
            }
        }

        public void Dispose()
        {
            if (!_disposed && _db != IntPtr.Zero)
            {
                SQLiteNative.CloseV2(_db);
                _db = IntPtr.Zero;
                _disposed = true;
            }
        }

        ~SQLiteConnection()
        {
            Dispose();
        }
    }
}
