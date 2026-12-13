using System;

namespace POMODORO.PPMS.Data
{
    public class SQLiteCommand : IDisposable
    {
        private IntPtr _stmt = IntPtr.Zero;
        private SQLiteConnection _connection;
        private bool _disposed = false;

        public SQLiteCommand(SQLiteConnection connection, string sql)
        {
            _connection = connection;
            int rc = SQLiteNative.PrepareV2(connection.Handle, sql, -1, out _stmt, IntPtr.Zero);
            if (rc != SQLiteNative.SQLITE_OK)
                throw new Exception(string.Format("Cannot prepare statement: {0}", SQLiteNative.GetErrorMessage(connection.Handle)));
        }

        public void BindParameter(int index, string value)
        {
            // SQLITE_TRANSIENT (-1) makes SQLite copy the string immediately.
            // Passing IntPtr.Zero (SQLITE_STATIC) would leave SQLite pointing at
            // memory that is released as soon as the marshalled call returns.
            IntPtr transient = new IntPtr(-1);
            int rc = SQLiteNative.BindText(_stmt, index, value, -1, transient);
            if (rc != SQLiteNative.SQLITE_OK)
                throw new Exception(string.Format("Cannot bind text parameter: {0}", SQLiteNative.GetErrorMessage(_connection.Handle)));
        }

        public void BindParameter(int index, int value)
        {
            int rc = SQLiteNative.BindInt(_stmt, index, value);
            if (rc != SQLiteNative.SQLITE_OK)
                throw new Exception(string.Format("Cannot bind int parameter: {0}", SQLiteNative.GetErrorMessage(_connection.Handle)));
        }

        public void BindParameter(int index, object value)
        {
            if (value == null)
            {
                int rc = SQLiteNative.BindNull(_stmt, index);
                if (rc != SQLiteNative.SQLITE_OK)
                    throw new Exception(string.Format("Cannot bind null parameter: {0}", SQLiteNative.GetErrorMessage(_connection.Handle)));
            }
            else if (value is int)
                BindParameter(index, (int)value);
            else if (value is string)
                BindParameter(index, (string)value);
            else if (value is long)
                BindParameter(index, (int)(long)value);
            else
                BindParameter(index, value.ToString());
        }

        public int ExecuteNonQuery()
        {
            int rc = SQLiteNative.Step(_stmt);
            if (rc != SQLiteNative.SQLITE_DONE && rc != SQLiteNative.SQLITE_OK)
                throw new Exception(string.Format("Cannot execute non-query: {0}", SQLiteNative.GetErrorMessage(_connection.Handle)));
            return 1;
        }

        public SQLiteDataReader ExecuteReader()
        {
            return new SQLiteDataReader(_connection, _stmt);
        }

        public object ExecuteScalar()
        {
            int rc = SQLiteNative.Step(_stmt);
            if (rc == SQLiteNative.SQLITE_DONE)
                return null;
            if (rc != SQLiteNative.SQLITE_ROW)
                throw new Exception(string.Format("Cannot execute scalar: {0}", SQLiteNative.GetErrorMessage(_connection.Handle)));

            var reader = new SQLiteDataReader(_connection, _stmt);
            return reader.GetValue(0);
        }

        public int ParameterCount()
        {
            return SQLiteNative.BindParameterCount(_stmt);
        }

        public int ParameterIndex(string name)
        {
            return SQLiteNative.BindParameterIndex(_stmt, name);
        }

        public long LastInsertRowId()
        {
            return SQLiteNative.LastInsertRowId(_connection.Handle);
        }

        public void Dispose()
        {
            if (!_disposed && _stmt != IntPtr.Zero)
            {
                SQLiteNative.Finalize(_stmt);
                _stmt = IntPtr.Zero;
                _disposed = true;
            }
        }

        ~SQLiteCommand()
        {
            Dispose();
        }
    }
}
