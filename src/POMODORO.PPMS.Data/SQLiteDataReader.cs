using System;
using System.Collections.Generic;

namespace POMODORO.PPMS.Data
{
    public class SQLiteDataReader : IDisposable
    {
        private SQLiteConnection _connection;
        private IntPtr _stmt;
        private bool _disposed = false;

        public SQLiteDataReader(SQLiteConnection connection, IntPtr stmt)
        {
            _connection = connection;
            _stmt = stmt;
        }

        public bool Read()
        {
            if (_disposed) return false;
            int rc = SQLiteNative.Step(_stmt);
            if (rc == SQLiteNative.SQLITE_ROW)
                return true;
            else if (rc == SQLiteNative.SQLITE_DONE)
                return false;
            else
                throw new Exception(string.Format("Cannot read row: {0}", SQLiteNative.GetErrorMessage(_connection.Handle)));
        }

        public int FieldCount
        {
            get { return SQLiteNative.ColumnCount(_stmt); }
        }

        public string GetName(int index)
        {
            return SQLiteNative.GetColumnName(_stmt, index);
        }

        public string GetString(int index)
        {
            return SQLiteNative.GetColumnText(_stmt, index);
        }

        public int GetInt32(int index)
        {
            return SQLiteNative.ColumnInt(_stmt, index);
        }

        public long GetInt64(int index)
        {
            return SQLiteNative.ColumnInt64(_stmt, index);
        }

        public object GetValue(int index)
        {
            int type = SQLiteNative.ColumnType(_stmt, index);
            switch (type)
            {
                case SQLiteNative.SQLITE_INTEGER:
                    return GetInt64(index);
                case SQLiteNative.SQLITE_FLOAT:
                    return SQLiteNative.ColumnDouble(_stmt, index);
                case SQLiteNative.SQLITE_TEXT:
                    return GetString(index);
                case SQLiteNative.SQLITE_NULL:
                    return null;
                default:
                    return GetString(index);
            }
        }

        public bool IsDBNull(int index)
        {
            return SQLiteNative.ColumnType(_stmt, index) == SQLiteNative.SQLITE_NULL;
        }

        public void Dispose()
        {
            _disposed = true;
        }
    }
}
