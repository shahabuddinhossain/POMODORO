using System;
using System.Collections.Generic;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Manages achievement definitions and permanent AchievementHistory records,
    /// including early-completion badge evaluation (10%-50%).
    /// </summary>
    public class AchievementService
    {
        private readonly string _connectionString;

        public AchievementService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int CreateAchievement(string achievementName, string badgeType, int earlyCompletionPercent, string description)
        {
            if (string.IsNullOrEmpty(achievementName) || string.IsNullOrEmpty(achievementName.Trim()))
                throw new ArgumentException("Achievement name is required.", "achievementName");

            string sql = @"
                INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description, CreatedAt)
                VALUES (@name, @badge, @percent, @desc, @now)";

            long id = DbHelper.ExecuteInsert(_connectionString, sql, new
            {
                name = achievementName.Trim(),
                badge = badgeType ?? "Medal",
                percent = earlyCompletionPercent,
                desc = description ?? string.Empty,
                now = DateTime.UtcNow.ToString("o")
            });

            return (int)id;
        }

        public bool AwardAchievement(int employeeId, int achievementId)
        {
            if (employeeId <= 0 || achievementId <= 0)
                return false;

            long existingCount = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM AchievementHistory WHERE EmployeeId = @empId AND AchievementId = @achId",
                new { empId = employeeId, achId = achievementId });

            if (existingCount > 0)
                return false;

            string sql = @"
                INSERT INTO AchievementHistory (EmployeeId, AchievementId, EarnedAt)
                VALUES (@empId, @achId, @now)";

            DbHelper.Execute(_connectionString, sql, new
            {
                empId = employeeId,
                achId = achievementId,
                now = DateTime.UtcNow.ToString("o")
            });
            return true;
        }

        /// <summary>
        /// Evaluates early completion percentage for a standard non-rework task/sub-task
        /// and permanently awards the corresponding achievement badge if not already earned.
        /// Returns the awarded achievement name, or empty string if none was newly awarded.
        /// </summary>
        public string EvaluateAndAwardEarlyCompletion(int employeeId, int standardMinutes, int actualMinutes)
        {
            if (employeeId <= 0 || standardMinutes <= 0 || actualMinutes <= 0 || actualMinutes >= standardMinutes)
                return string.Empty;

            double earlyPercent = ((standardMinutes - actualMinutes) / (double)standardMinutes) * 100.0;
            string badgeType;
            string achievementName;
            GetBadgeForEarlyCompletion(earlyPercent, out badgeType, out achievementName);

            if (string.IsNullOrEmpty(achievementName))
                return string.Empty;

            int threshold = GetThresholdForBadge(earlyPercent);
            if (threshold <= 0)
                return string.Empty;

            long achId = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Id FROM Achievements WHERE EarlyCompletionPercent = @pct ORDER BY Id LIMIT 1",
                new { pct = threshold });

            if (achId <= 0)
            {
                achId = CreateAchievement(achievementName, badgeType, threshold,
                    string.Format("Completed at least {0}% faster than standard time", threshold));
            }

            bool awarded = AwardAchievement(employeeId, (int)achId);
            return awarded ? achievementName : string.Empty;
        }

        public List<dynamic> GetEmployeeAchievements(int employeeId)
        {
            string sql = @"
                SELECT a.AchievementName, a.BadgeType, a.EarlyCompletionPercent, ah.EarnedAt
                FROM AchievementHistory ah
                INNER JOIN Achievements a ON ah.AchievementId = a.Id
                WHERE ah.EmployeeId = @empId
                ORDER BY ah.EarnedAt DESC";

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId });
        }

        public int GetTotalMedalCount(int employeeId)
        {
            string sql = "SELECT COUNT(*) FROM AchievementHistory WHERE EmployeeId = @empId";
            return (int)DbHelper.ExecuteScalarLong(_connectionString, sql, new { empId = employeeId });
        }

        public void GetBadgeForEarlyCompletion(double earlyPercent, out string badgeType, out string name)
        {
            if (earlyPercent >= 50)
            {
                badgeType = "Sword";
                name = "Sword of Speed";
            }
            else if (earlyPercent >= 40)
            {
                badgeType = "Trophy";
                name = "Golden Trophy";
            }
            else if (earlyPercent >= 30)
            {
                badgeType = "Medal";
                name = "Silver Medal";
            }
            else if (earlyPercent >= 20)
            {
                badgeType = "Medal";
                name = "Bronze Medal";
            }
            else if (earlyPercent >= 10)
            {
                badgeType = "Hero";
                name = "Early Hero";
            }
            else
            {
                badgeType = "None";
                name = string.Empty;
            }
        }

        private static int GetThresholdForBadge(double earlyPercent)
        {
            if (earlyPercent >= 50) return 50;
            if (earlyPercent >= 40) return 40;
            if (earlyPercent >= 30) return 30;
            if (earlyPercent >= 20) return 20;
            if (earlyPercent >= 10) return 10;
            return 0;
        }
    }
}
