using System;
using System.Globalization;
using System.Net;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    public class ClockCheckResult
    {
        public string Status { get; set; }
        public DateTime SystemUtc { get; set; }
        public DateTime? OnlineUtc { get; set; }
        public double SkewSeconds { get; set; }
        public bool IsTampered { get; set; }
        public string TimeZoneId { get; set; }
        public DateTime DisplayLocalTime { get; set; }
        public DateTime? DisplayOnlineTime { get; set; }
        public string Message { get; set; }

        public ClockCheckResult()
        {
            Status = "OfflineMonotonicOk";
            TimeZoneId = TimeZoneInfo.Local.Id;
            Message = string.Empty;
        }
    }

    /// <summary>
    /// Compares local system UTC against a monotonic DB watermark and online UTC time
    /// to detect employee clock rollbacks or manual clock tampering.
    /// </summary>
    public class ClockIntegrityService
    {
        private const string WatermarkConfigKey = "LastVerifiedUtc";
        private readonly string _connectionString;
        private readonly Func<DateTime?> _onlineTimeProvider;

        public ClockIntegrityService(string connectionString)
            : this(connectionString, FetchOnlineUtcViaHttp)
        {
        }

        public ClockIntegrityService(string connectionString, Func<DateTime?> onlineTimeProvider)
        {
            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");
            _connectionString = connectionString;
            _onlineTimeProvider = onlineTimeProvider ?? FetchOnlineUtcViaHttp;
        }

        public ClockCheckResult VerifyClock(int? userId)
        {
            return VerifyClock(userId, DateTime.UtcNow);
        }

        public ClockCheckResult VerifyClock(int? userId, DateTime observedSystemUtc)
        {
            DateTime sysUtc = observedSystemUtc.Kind == DateTimeKind.Utc
                ? observedSystemUtc
                : observedSystemUtc.ToUniversalTime();

            TimeZoneInfo tz = GetSelectedTimeZone();
            int maxSkewMinutes = GetMaxSkewMinutes();
            var result = new ClockCheckResult();
            result.SystemUtc = sysUtc;
            result.TimeZoneId = tz.Id;
            result.DisplayLocalTime = TimeZoneInfo.ConvertTimeFromUtc(sysUtc, tz);

            // 1. Check monotonic watermark against rollback tampering
            DateTime? lastWatermark = GetLastWatermarkUtc();
            if (lastWatermark.HasValue && sysUtc < lastWatermark.Value.AddMinutes(-2))
            {
                double rollbackSeconds = (lastWatermark.Value - sysUtc).TotalSeconds;
                result.Status = "ClockRollback";
                result.SkewSeconds = -rollbackSeconds;
                result.IsTampered = true;
                result.Message = string.Format(
                    "CLOCK TAMPER DETECTED: System clock is {0:0} min behind last recorded UTC ({1:yyyy-MM-dd HH:mm} UTC).",
                    rollbackSeconds / 60.0, lastWatermark.Value);

                LogClockCheck(userId, result);
                LogTamperAudit(userId, result);
                return result;
            }

            // 2. Check trusted online UTC time (non-blocking if offline)
            DateTime? onlineUtc = null;
            try
            {
                onlineUtc = _onlineTimeProvider();
            }
            catch
            {
                onlineUtc = null;
            }

            result.OnlineUtc = onlineUtc;

            if (onlineUtc.HasValue)
            {
                DateTime netUtc = onlineUtc.Value.Kind == DateTimeKind.Utc
                    ? onlineUtc.Value
                    : onlineUtc.Value.ToUniversalTime();

                result.DisplayOnlineTime = TimeZoneInfo.ConvertTimeFromUtc(netUtc, tz);
                double skewSeconds = (sysUtc - netUtc).TotalSeconds;
                result.SkewSeconds = skewSeconds;

                if (Math.Abs(skewSeconds) > maxSkewMinutes * 60.0)
                {
                    result.Status = "ClockMismatch";
                    result.IsTampered = true;
                    result.Message = string.Format(
                        "CLOCK MISMATCH ALERT ({0}): System {1:HH:mm} vs Online {2:HH:mm} (Skew: {3:0.#}m).",
                        tz.StandardName, result.DisplayLocalTime, result.DisplayOnlineTime.Value, Math.Abs(skewSeconds) / 60.0);

                    LogClockCheck(userId, result);
                    LogTamperAudit(userId, result);
                    return result;
                }

                result.Status = "Verified";
                result.IsTampered = false;
                result.Message = string.Format("Verified ({0}): Online {1:HH:mm:ss} | Skew {2:0}s",
                    tz.Id, result.DisplayOnlineTime.Value, skewSeconds);
                UpdateWatermarkUtc(netUtc > sysUtc ? netUtc : sysUtc);
                LogClockCheck(userId, result);
                return result;
            }

            result.Status = "OfflineMonotonicOk";
            result.IsTampered = false;
            result.Message = string.Format("Offline OK ({0}): {1:HH:mm:ss}", tz.Id, result.DisplayLocalTime);
            UpdateWatermarkUtc(sysUtc);
            LogClockCheck(userId, result);
            return result;
        }

        public TimeZoneInfo GetSelectedTimeZone()
        {
            try
            {
                object val = DbHelper.ExecuteScalar(_connectionString,
                    "SELECT Value FROM Configuration WHERE Key = 'SelectedTimeZoneId' AND IsDeleted = 0 LIMIT 1");
                string tzId = val != null ? Convert.ToString(val).Trim() : string.Empty;
                if (!string.IsNullOrEmpty(tzId))
                    return TimeZoneInfo.FindSystemTimeZoneById(tzId);
            }
            catch { }

            return TimeZoneInfo.Local;
        }

        public void SetSelectedTimeZone(string timeZoneId)
        {
            if (string.IsNullOrEmpty(timeZoneId))
                throw new ArgumentException("Time zone ID is required.", "timeZoneId");

            TimeZoneInfo resolved = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
            string now = DateTime.UtcNow.ToString("o");

            long count = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM Configuration WHERE Key = 'SelectedTimeZoneId'");

            if (count == 0)
            {
                DbHelper.Execute(_connectionString, @"
                    INSERT INTO Configuration (Key, Value, Description, CreatedAt, UpdatedAt, IsDeleted)
                    VALUES ('SelectedTimeZoneId', @v, 'Preferred Windows TimeZoneInfo ID for local and internet clock display', @now, @now, 0)",
                    new { v = resolved.Id, now = now });
            }
            else
            {
                DbHelper.Execute(_connectionString,
                    "UPDATE Configuration SET Value = @v, UpdatedAt = @now, IsDeleted = 0 WHERE Key = 'SelectedTimeZoneId'",
                    new { v = resolved.Id, now = now });
            }
        }

        private int GetMaxSkewMinutes()
        {
            long val = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = 'MaxClockSkewMinutes' AND IsDeleted = 0");
            return val > 0 ? (int)val : 5;
        }

        private DateTime? GetLastWatermarkUtc()
        {
            object val = DbHelper.ExecuteScalar(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = @k AND IsDeleted = 0 LIMIT 1",
                new { k = WatermarkConfigKey });
            if (val == null)
                return null;

            DateTime parsed;
            if (DateTime.TryParse(Convert.ToString(val), CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
            {
                return parsed;
            }
            return null;
        }

        private void UpdateWatermarkUtc(DateTime utc)
        {
            string iso = utc.ToString("o");
            long count = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM Configuration WHERE Key = @k", new { k = WatermarkConfigKey });

            if (count == 0)
            {
                DbHelper.Execute(_connectionString, @"
                    INSERT INTO Configuration (Key, Value, Description, CreatedAt, UpdatedAt, IsDeleted)
                    VALUES (@k, @v, 'Monotonic UTC clock watermark', @now, @now, 0)",
                    new { k = WatermarkConfigKey, v = iso, now = iso });
            }
            else
            {
                DbHelper.Execute(_connectionString,
                    "UPDATE Configuration SET Value = @v, UpdatedAt = @now, IsDeleted = 0 WHERE Key = @k",
                    new { k = WatermarkConfigKey, v = iso, now = iso });
            }
        }

        private void LogClockCheck(int? userId, ClockCheckResult result)
        {
            try
            {
                int? validUser = ResolveUserId(userId);
                DbHelper.Execute(_connectionString, @"
                    INSERT INTO ClockCheckLogs (UserId, SystemUtc, OnlineUtc, SkewSeconds, Status, Details, Machine)
                    VALUES (@userId, @sysUtc, @onlineUtc, @skew, @status, @details, @machine)",
                    new
                    {
                        userId = validUser,
                        sysUtc = result.SystemUtc.ToString("o"),
                        onlineUtc = result.OnlineUtc.HasValue ? (object)result.OnlineUtc.Value.ToString("o") : null,
                        skew = Math.Round(result.SkewSeconds, 2),
                        status = result.Status,
                        details = result.Message,
                        machine = Environment.MachineName
                    });
            }
            catch { }
        }

        private void LogTamperAudit(int? userId, ClockCheckResult result)
        {
            try
            {
                int? validUser = ResolveUserId(userId);
                DbHelper.Execute(_connectionString, @"
                    INSERT INTO AuditLog (UserId, Action, Entity, OldValues, NewValues, Machine)
                    VALUES (@userId, 'CLOCK_TAMPER_DETECTED', 'ClockCheckLogs', '', @details, @machine)",
                    new
                    {
                        userId = validUser,
                        details = result.Message,
                        machine = Environment.MachineName
                    });
            }
            catch { }
        }

        private int? ResolveUserId(int? userId)
        {
            if (!userId.HasValue || userId.Value <= 0)
                return null;
            long count = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM Users WHERE Id = @id AND IsDeleted = 0", new { id = userId.Value });
            return count > 0 ? userId : null;
        }

        private static DateTime? FetchOnlineUtcViaHttp()
        {
            string[] endpoints = new string[]
            {
                "https://www.google.com/generate_204",
                "http://www.msftconnecttest.com/connecttest.txt"
            };

            foreach (string url in endpoints)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "HEAD";
                    req.Timeout = 2500;
                    req.ReadWriteTimeout = 2500;
                    req.AllowAutoRedirect = false;

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    {
                        string dateHeader = resp.Headers["Date"];
                        DateTime parsed;
                        if (!string.IsNullOrEmpty(dateHeader) &&
                            DateTime.TryParse(dateHeader, CultureInfo.InvariantCulture,
                                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
                        {
                            return parsed;
                        }
                    }
                }
                catch
                {
                    // Try next endpoint or fall back to offline mode.
                }
            }

            return null;
        }
    }
}
