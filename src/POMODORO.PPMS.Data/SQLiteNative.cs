using System;
using System.Runtime.InteropServices;
using System.Text;

namespace POMODORO.PPMS.Data
{
    public static class SQLiteNative
    {
        public const int SQLITE_OK = 0;
        public const int SQLITE_ROW = 100;
        public const int SQLITE_DONE = 101;

        // Values from sqlite3.h: NULL=5, INTEGER=1, FLOAT=2, TEXT=3, BLOB=4
        public const int SQLITE_INTEGER = 1;
        public const int SQLITE_FLOAT = 2;
        public const int SQLITE_TEXT = 3;
        public const int SQLITE_BLOB = 4;
        public const int SQLITE_NULL = 5;

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
        private static extern int NativeOpenV2(byte[] filename, out IntPtr db, int flags, IntPtr zVfs);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_close_v2", CallingConvention = CallingConvention.Cdecl)]
        public static extern int CloseV2(IntPtr db);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_exec", CallingConvention = CallingConvention.Cdecl)]
        private static extern int NativeExec(IntPtr db, byte[] sql, IntPtr callback, IntPtr arg, out IntPtr errMsg);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_prepare_v2", CallingConvention = CallingConvention.Cdecl)]
        private static extern int NativePrepareV2(IntPtr db, byte[] sql, int numBytes, out IntPtr stmt, IntPtr pzTail);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_finalize", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Finalize(IntPtr stmt);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_bind_text", CallingConvention = CallingConvention.Cdecl)]
        private static extern int NativeBindText(IntPtr stmt, int index, byte[] value, int n, IntPtr destructor);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_bind_int", CallingConvention = CallingConvention.Cdecl)]
        public static extern int BindInt(IntPtr stmt, int index, int value);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_bind_null", CallingConvention = CallingConvention.Cdecl)]
        public static extern int BindNull(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_bind_parameter_index", CallingConvention = CallingConvention.Cdecl)]
        private static extern int NativeBindParameterIndex(IntPtr stmt, byte[] name);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_bind_parameter_count", CallingConvention = CallingConvention.Cdecl)]
        public static extern int BindParameterCount(IntPtr stmt);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_free", CallingConvention = CallingConvention.Cdecl)]
        public static extern void Free(IntPtr ptr);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_step", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Step(IntPtr stmt);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_count", CallingConvention = CallingConvention.Cdecl)]
        public static extern int ColumnCount(IntPtr stmt);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_name", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr ColumnName(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_text", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr ColumnText(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_bytes", CallingConvention = CallingConvention.Cdecl)]
        public static extern int ColumnBytes(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_int", CallingConvention = CallingConvention.Cdecl)]
        public static extern int ColumnInt(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_int64", CallingConvention = CallingConvention.Cdecl)]
        public static extern long ColumnInt64(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_double", CallingConvention = CallingConvention.Cdecl)]
        public static extern double ColumnDouble(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_column_type", CallingConvention = CallingConvention.Cdecl)]
        public static extern int ColumnType(IntPtr stmt, int index);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_last_insert_rowid", CallingConvention = CallingConvention.Cdecl)]
        public static extern long LastInsertRowId(IntPtr db);

        [DllImport("sqlite3.dll", EntryPoint = "sqlite3_errmsg", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr ErrMsg(IntPtr db);

        public static int OpenV2(string filename, out IntPtr db, int flags, IntPtr zVfs)
        {
            return NativeOpenV2(ToUtf8NullTerminated(filename), out db, flags, zVfs);
        }

        public static int Exec(IntPtr db, string sql, IntPtr callback, IntPtr arg, out IntPtr errMsg)
        {
            return NativeExec(db, ToUtf8NullTerminated(sql), callback, arg, out errMsg);
        }

        public static int PrepareV2(IntPtr db, string sql, int numBytes, out IntPtr stmt, IntPtr pzTail)
        {
            byte[] utf8 = ToUtf8NullTerminated(sql);
            int byteLen = numBytes < 0 ? (utf8.Length - 1) : numBytes;
            return NativePrepareV2(db, utf8, byteLen, out stmt, pzTail);
        }

        public static int BindText(IntPtr stmt, int index, string value, int n, IntPtr destructor)
        {
            if (value == null)
                return BindNull(stmt, index);

            byte[] raw = Encoding.UTF8.GetBytes(value);
            byte[] pinnedSafe = raw.Length == 0 ? new byte[] { 0 } : raw;
            return NativeBindText(stmt, index, pinnedSafe, raw.Length, destructor);
        }

        public static int BindParameterIndex(IntPtr stmt, string name)
        {
            return NativeBindParameterIndex(stmt, ToUtf8NullTerminated(name));
        }

        public static string GetErrorMessage(IntPtr db)
        {
            IntPtr ptr = ErrMsg(db);
            return PtrToStringUtf8(ptr);
        }

        public static string GetColumnName(IntPtr stmt, int index)
        {
            IntPtr ptr = ColumnName(stmt, index);
            return PtrToStringUtf8(ptr);
        }

        public static string GetColumnText(IntPtr stmt, int index)
        {
            IntPtr ptr = ColumnText(stmt, index);
            if (ptr == IntPtr.Zero) return string.Empty;
            int len = ColumnBytes(stmt, index);
            if (len <= 0) return string.Empty;
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        public static string PtrToStringUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return string.Empty;
            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0)
                len++;
            if (len == 0) return string.Empty;
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        private static byte[] ToUtf8NullTerminated(string text)
        {
            if (string.IsNullOrEmpty(text))
                return new byte[] { 0 };
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            byte[] terminated = new byte[bytes.Length + 1];
            Buffer.BlockCopy(bytes, 0, terminated, 0, bytes.Length);
            terminated[bytes.Length] = 0;
            return terminated;
        }
    }
}
