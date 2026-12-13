using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    public class HolidayService
    {
        private string _connectionString;

        public HolidayService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int AddHoliday(DateTime holidayDate, string title, bool isHalfDay, bool isClosed)
        {
            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(title.Trim()))
                throw new ArgumentException("Holiday title is required.", "title");

            string sql = @"
                INSERT OR REPLACE INTO Holidays (HolidayDate, Title, IsHalfDay, IsClosed, CreatedAt)
                VALUES (@date, @title, @half, @closed, @now)";

            long id = DbHelper.ExecuteInsert(_connectionString, sql, new
            {
                date = holidayDate.ToString("yyyy-MM-dd"),
                title = title.Trim(),
                half = isHalfDay ? 1 : 0,
                closed = isClosed ? 1 : 0,
                now = DateTime.UtcNow.ToString("o")
            });

            return (int)id;
        }

        public List<dynamic> GetAllHolidays()
        {
            string sql = "SELECT Id, HolidayDate, Title, IsHalfDay, IsClosed FROM Holidays ORDER BY HolidayDate";
            return DbHelper.Query(_connectionString, sql);
        }

        public bool IsHoliday(DateTime date)
        {
            string sql = "SELECT COUNT(*) FROM Holidays WHERE HolidayDate = @date";
            var count = DbHelper.ExecuteScalarLong(_connectionString, sql, new { date = date.ToString("yyyy-MM-dd") });
            return count > 0;
        }

        public bool DeleteHoliday(DateTime holidayDate)
        {
            string sql = "DELETE FROM Holidays WHERE HolidayDate = @date";
            var rows = DbHelper.Execute(_connectionString, sql, new { date = holidayDate.ToString("yyyy-MM-dd") });
            return rows > 0;
        }
    }
}
