using System;
using System.Collections.Generic;
using System.Dynamic;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Calculates daily employee performance, Animal/Career/Military rank progression,
    /// and preserves daily performance and rank history.
    /// </summary>
    public class PerformanceService
    {
        private readonly string _connectionString;

        public PerformanceService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void GetAnimalTitle(double performancePercentage, out string emoji, out string title, out string tagline)
        {
            if (performancePercentage < 20)
            {
                emoji = "\u2605";
                title = "Fat Beaver";
                tagline = "Busy Eating, Not Producing";
            }
            else if (performancePercentage < 40)
            {
                emoji = "\u2605";
                title = "Cow";
                tagline = "Too Slow To Compete";
            }
            else if (performancePercentage < 60)
            {
                emoji = "\u2605";
                title = "Panda";
                tagline = "Working, But Below Expectations";
            }
            else if (performancePercentage < 80)
            {
                emoji = "\u2605";
                title = "Deer";
                tagline = "On The Right Track";
            }
            else if (performancePercentage < 95)
            {
                emoji = "\u2605";
                title = "Tiger";
                tagline = "Strong Performer";
            }
            else if (performancePercentage <= 109)
            {
                emoji = "\u2605";
                title = "Lion";
                tagline = "Top Performer";
            }
            else
            {
                emoji = "\u2605";
                title = "Dragon";
                tagline = "Benchmark Breaker";
            }
        }

        public void GetAnimalDisplayInfo(double performancePercentage, out string emoji, out string title, out string tagline)
        {
            GetAnimalTitle(performancePercentage, out emoji, out title, out tagline);
            switch (title)
            {
                case "Fat Beaver": emoji = "\uD83E\uDDAB"; break;
                case "Cow": emoji = "\uD83D\uDC04"; break;
                case "Panda": emoji = "\uD83D\uDC3C"; break;
                case "Deer": emoji = "\uD83E\uDD8C"; break;
                case "Tiger": emoji = "\uD83D\uDC05"; break;
                case "Lion": emoji = "\uD83E\uDD81"; break;
                case "Dragon": emoji = "\uD83D\uDC09"; break;
            }
        }

        public dynamic GetWeeklyAchievementSummary(int employeeId)
        {
            long weeklyTasks = DbHelper.ExecuteScalarLong(_connectionString, @"
                SELECT COUNT(*) FROM TaskCompletions
                WHERE EmployeeId = @empId AND substr(CompletedAt, 1, 10) >= date('now', '-7 days')",
                new { empId = employeeId });

            long weeklyMedals = DbHelper.ExecuteScalarLong(_connectionString, @"
                SELECT COUNT(*) FROM AchievementHistory
                WHERE EmployeeId = @empId AND substr(EarnedAt, 1, 10) >= date('now', '-7 days')",
                new { empId = employeeId });

            dynamic perfAgg = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT COALESCE(ROUND(AVG(PerformanceScore), 1), 0) as AvgScore,
                       COALESCE(ROUND(SUM(WorkHours), 2), 0) as TotalHours
                FROM DailyPerformanceSummary
                WHERE EmployeeId = @empId AND PerformanceDate >= date('now', '-7 days')",
                new { empId = employeeId });

            dynamic result = new ExpandoObject();
            result.WeeklyCompletedTasks = weeklyTasks;
            result.WeeklyMedals = weeklyMedals;
            result.WeeklyAvgPerformance = perfAgg != null ? Convert.ToDouble(perfAgg.AvgScore) : 0.0;
            result.WeeklyWorkHours = perfAgg != null ? Convert.ToDouble(perfAgg.TotalHours) : 0.0;
            return result;
        }

        public double CalculateDailyPerformance(int employeeId, DateTime date, double workHours, double totalAvailableHours)
        {
            if (totalAvailableHours <= 0) return 0;
            var percentage = (workHours / totalAvailableHours) * 100;
            return Math.Round(percentage, 2);
        }

        public bool IsLowPerformance(double workHours, double totalAvailableHours)
        {
            if (totalAvailableHours <= 0) return true;
            var percentage = (workHours / totalAvailableHours) * 100;
            return percentage < 50;
        }

        public void SaveDailyPerformance(int employeeId, DateTime date, double workHours, double wastedHours, double performanceScore, int? animalRankId)
        {
            string dateStr = date.ToString("yyyy-MM-dd");
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                ExecuteNonQuery(connection, "BEGIN TRANSACTION", null);
                try
                {
                    object existingId = ExecuteScalar(connection,
                        "SELECT Id FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate = @date LIMIT 1",
                        new { empId = employeeId, date = dateStr });

                    if (existingId != null)
                    {
                        ExecuteNonQuery(connection, @"
                            UPDATE DailyPerformanceSummary
                            SET WorkHours = @workHours, WastedHours = @wastedHours, PerformanceScore = @perfScore, AnimalRankId = @animalId
                            WHERE Id = @id",
                            new
                            {
                                workHours = workHours,
                                wastedHours = wastedHours,
                                perfScore = performanceScore,
                                animalId = animalRankId,
                                id = Convert.ToInt32(existingId)
                            });
                    }
                    else
                    {
                        ExecuteNonQuery(connection, @"
                            INSERT INTO DailyPerformanceSummary
                                (EmployeeId, PerformanceDate, WorkHours, WastedHours, PerformanceScore, AnimalRankId, CreatedAt)
                            VALUES
                                (@empId, @date, @workHours, @wastedHours, @perfScore, @animalId, @now)",
                            new
                            {
                                empId = employeeId,
                                date = dateStr,
                                workHours = workHours,
                                wastedHours = wastedHours,
                                perfScore = performanceScore,
                                animalId = animalRankId,
                                now = now
                            });
                    }

                    ExecuteNonQuery(connection, "COMMIT", null);
                }
                catch
                {
                    RollbackSafe(connection);
                    throw;
                }
            }
        }

        /// <summary>
        /// Evaluates daily standard template work hours (Full Day = 5h, Half Day = 2.5h),
        /// applies optional late/absent penalties, persists DailyPerformanceSummary + EmployeeAnimalHistory,
        /// and updates Career/Military rank progression history.
        /// </summary>
        public dynamic EvaluateAndRecordDailyPerformance(int employeeId, DateTime date, double absentOrLatePenaltyPercent)
        {
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee ID is required.", "employeeId");

            string dateStr = date.ToString("yyyy-MM-dd");
            int targetMinutes = ResolveDailyTargetMinutes(date, dateStr);

            // Only standard non-rework completed tasks count toward work hours.
            long completedStdMinutes = DbHelper.ExecuteScalarLong(_connectionString, @"
                SELECT COALESCE(SUM(CASE WHEN t.StandardTimeMinutes > 0 THEN t.StandardTimeMinutes ELSE tc.ActualTimeMinutes END), 0)
                FROM TaskCompletions tc
                INNER JOIN Tasks t ON tc.TaskId = t.Id
                INNER JOIN TaskTypes tt ON t.TaskTypeId = tt.Id
                WHERE tc.EmployeeId = @empId
                  AND t.IsDeleted = 0
                  AND tt.IsStandard = 1
                  AND t.IsRework = 0
                  AND tc.IsRework = 0
                  AND substr(tc.CompletedAt, 1, 10) = @dateStr",
                new { empId = employeeId, dateStr = dateStr });

            double workHours = Math.Round(completedStdMinutes / 60.0, 2);
            double targetHours = Math.Round(targetMinutes / 60.0, 2);
            double wastedHours = targetHours > workHours ? Math.Round(targetHours - workHours, 2) : 0;

            double rawScore = targetHours > 0
                ? CalculateDailyPerformance(employeeId, date, workHours, targetHours)
                : (workHours > 0 ? 100.0 : 0.0);

            double penalty = absentOrLatePenaltyPercent > 0 ? absentOrLatePenaltyPercent : 0;
            double finalScore = Math.Max(0, Math.Round(rawScore - penalty, 2));
            bool lowPerf = targetHours > 0 && IsLowPerformance(workHours, targetHours);

            string emoji;
            string animalTitle;
            string tagline;
            GetAnimalTitle(finalScore, out emoji, out animalTitle, out tagline);

            long animalRankId = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Id FROM AnimalRanks WHERE RankName = @name LIMIT 1",
                new { name = animalTitle });
            int? nullableAnimalId = animalRankId > 0 ? (int?)Convert.ToInt32(animalRankId) : null;

            SaveDailyPerformance(employeeId, date, workHours, wastedHours, finalScore, nullableAnimalId);

            if (nullableAnimalId.HasValue)
                UpsertAnimalHistory(employeeId, nullableAnimalId.Value, dateStr, finalScore);

            UpdateCareerAndMilitaryHistory(employeeId);

            dynamic result = new ExpandoObject();
            result.Date = dateStr;
            result.WorkHours = workHours;
            result.TargetHours = targetHours;
            result.WastedHours = wastedHours;
            result.PerformanceScore = finalScore;
            result.IsLowPerformance = lowPerf;
            result.AnimalTitle = animalTitle;
            result.Tagline = tagline;
            return result;
        }

        public dynamic GetEmployeeRankSummary(int employeeId)
        {
            long careerPoints = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COALESCE(SUM(Points), 0) FROM PointLedger WHERE EmployeeId = @empId AND PointType = 'Career'",
                new { empId = employeeId });

            long filePoints = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COALESCE(SUM(Points), 0) FROM PointLedger WHERE EmployeeId = @empId AND PointType = 'File'",
                new { empId = employeeId });

            long rewardPoints = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COALESCE(SUM(Points), 0) FROM PointLedger WHERE EmployeeId = @empId AND PointType = 'Reward'",
                new { empId = employeeId });

            dynamic careerRank = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT Id, RankName FROM CareerRanks
                WHERE @pts >= MinPoints AND @pts <= MaxPoints
                ORDER BY MinPoints DESC LIMIT 1",
                new { pts = careerPoints });

            dynamic militaryRank = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT Id, RankName FROM MilitaryRanks
                WHERE @pts >= MinPoints AND @pts <= MaxPoints
                ORDER BY MinPoints DESC LIMIT 1",
                new { pts = careerPoints });

            dynamic latestAnimal = DbHelper.QueryFirstOrDefault(_connectionString, @"
                SELECT ar.RankName, eah.PerformancePercentage, eah.PerformanceDate
                FROM EmployeeAnimalHistory eah
                INNER JOIN AnimalRanks ar ON eah.AnimalRankId = ar.Id
                WHERE eah.EmployeeId = @empId
                ORDER BY eah.PerformanceDate DESC, eah.Id DESC LIMIT 1",
                new { empId = employeeId });

            long medalCount = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM AchievementHistory WHERE EmployeeId = @empId",
                new { empId = employeeId });

            dynamic summary = new ExpandoObject();
            summary.CareerPoints = careerPoints;
            summary.FilePoints = filePoints;
            summary.RewardPoints = rewardPoints;
            summary.CareerRank = careerRank != null ? Convert.ToString(careerRank.RankName) : "Junior";
            summary.MilitaryRank = militaryRank != null ? Convert.ToString(militaryRank.RankName) : "Recruit";
            summary.AnimalRank = latestAnimal != null ? Convert.ToString(latestAnimal.RankName) : "Not Evaluated";
            summary.LatestScore = latestAnimal != null ? Convert.ToDouble(latestAnimal.PerformancePercentage) : 0.0;
            summary.MedalCount = medalCount;
            return summary;
        }

        public List<dynamic> GetPerformanceReport(int employeeId, string period)
        {
            string sql;
            switch (period)
            {
                case "Today":
                    sql = @"SELECT * FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate = @date ORDER BY CreatedAt DESC";
                    break;
                case "ThisWeek":
                    sql = @"SELECT * FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate >= date('now', '-7 days') ORDER BY PerformanceDate DESC";
                    break;
                case "ThisMonth":
                    sql = @"SELECT * FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate >= date('now', 'start of month') ORDER BY PerformanceDate DESC";
                    break;
                case "ThisYear":
                default:
                    sql = @"SELECT * FROM DailyPerformanceSummary WHERE EmployeeId = @empId AND PerformanceDate >= date('now', 'start of year') ORDER BY PerformanceDate DESC";
                    break;
            }

            return DbHelper.Query(_connectionString, sql, new { empId = employeeId, date = DateTime.Today.ToString("yyyy-MM-dd") });
        }

        private int ResolveDailyTargetMinutes(DateTime date, string dateStr)
        {
            int fullDay = GetConfigInt("FullDayWorkMinutes", 300);
            int halfDay = GetConfigInt("HalfDayWorkMinutes", 150);

            dynamic holiday = DbHelper.QueryFirstOrDefault(_connectionString,
                "SELECT IsHalfDay, IsClosed FROM Holidays WHERE HolidayDate = @dateStr LIMIT 1",
                new { dateStr = dateStr });

            if (holiday != null)
            {
                if (Convert.ToInt32(holiday.IsClosed) == 1)
                    return 0;
                if (Convert.ToInt32(holiday.IsHalfDay) == 1)
                    return halfDay;
            }

            dynamic schedule = DbHelper.QueryFirstOrDefault(_connectionString,
                "SELECT DailyTaskTargetMinutes, IsWorkingDay FROM WeekdaySchedules WHERE DayOfWeek = @dow AND IsDeleted = 0 LIMIT 1",
                new { dow = (int)date.DayOfWeek });

            if (schedule != null)
            {
                if (Convert.ToInt32(schedule.IsWorkingDay) == 0)
                    return 0;

                int scheduledTarget = Convert.ToInt32(schedule.DailyTaskTargetMinutes);
                if (scheduledTarget > 0)
                    return scheduledTarget;
            }

            return date.DayOfWeek == DayOfWeek.Saturday ? halfDay : fullDay;
        }

        private int GetConfigInt(string key, int defaultValue)
        {
            long val = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT Value FROM Configuration WHERE Key = @key AND IsDeleted = 0",
                new { key = key });
            return val > 0 ? (int)val : defaultValue;
        }

        private void UpsertAnimalHistory(int employeeId, int animalRankId, string dateStr, double score)
        {
            dynamic existing = DbHelper.QueryFirstOrDefault(_connectionString,
                "SELECT Id FROM EmployeeAnimalHistory WHERE EmployeeId = @empId AND PerformanceDate = @dateStr LIMIT 1",
                new { empId = employeeId, dateStr = dateStr });

            if (existing != null)
            {
                DbHelper.Execute(_connectionString,
                    "UPDATE EmployeeAnimalHistory SET AnimalRankId = @rankId, PerformancePercentage = @score WHERE Id = @id",
                    new { rankId = animalRankId, score = score, id = Convert.ToInt32(existing.Id) });
            }
            else
            {
                DbHelper.Execute(_connectionString, @"
                    INSERT INTO EmployeeAnimalHistory (EmployeeId, AnimalRankId, PerformanceDate, PerformancePercentage)
                    VALUES (@empId, @rankId, @dateStr, @score)",
                    new { empId = employeeId, rankId = animalRankId, dateStr = dateStr, score = score });
            }
        }

        private void UpdateCareerAndMilitaryHistory(int employeeId)
        {
            long careerPoints = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COALESCE(SUM(Points), 0) FROM PointLedger WHERE EmployeeId = @empId AND PointType = 'Career'",
                new { empId = employeeId });

            long careerRankId = DbHelper.ExecuteScalarLong(_connectionString, @"
                SELECT Id FROM CareerRanks
                WHERE @pts >= MinPoints AND @pts <= MaxPoints
                ORDER BY MinPoints DESC LIMIT 1",
                new { pts = careerPoints });

            if (careerRankId > 0)
            {
                long currentCareer = DbHelper.ExecuteScalarLong(_connectionString,
                    "SELECT CareerRankId FROM EmployeeCareerHistory WHERE EmployeeId = @empId ORDER BY Id DESC LIMIT 1",
                    new { empId = employeeId });

                if (currentCareer != careerRankId)
                {
                    DbHelper.Execute(_connectionString,
                        "INSERT INTO EmployeeCareerHistory (EmployeeId, CareerRankId) VALUES (@empId, @rankId)",
                        new { empId = employeeId, rankId = (int)careerRankId });
                }
            }

            long militaryRankId = DbHelper.ExecuteScalarLong(_connectionString, @"
                SELECT Id FROM MilitaryRanks
                WHERE @pts >= MinPoints AND @pts <= MaxPoints
                ORDER BY MinPoints DESC LIMIT 1",
                new { pts = careerPoints });

            if (militaryRankId > 0)
            {
                long currentMilitary = DbHelper.ExecuteScalarLong(_connectionString,
                    "SELECT MilitaryRankId FROM EmployeeMilitaryHistory WHERE EmployeeId = @empId ORDER BY Id DESC LIMIT 1",
                    new { empId = employeeId });

                if (currentMilitary != militaryRankId)
                {
                    DbHelper.Execute(_connectionString,
                        "INSERT INTO EmployeeMilitaryHistory (EmployeeId, MilitaryRankId) VALUES (@empId, @rankId)",
                        new { empId = employeeId, rankId = (int)militaryRankId });
                }
            }
        }

        private static object ExecuteScalar(SQLiteConnection connection, string sql, object parameters)
        {
            using (var cmd = new SQLiteCommand(connection, sql))
            {
                DbHelper.BindParameters(cmd, parameters);
                return cmd.ExecuteScalar();
            }
        }

        private static void ExecuteNonQuery(SQLiteConnection connection, string sql, object parameters)
        {
            using (var cmd = new SQLiteCommand(connection, sql))
            {
                DbHelper.BindParameters(cmd, parameters);
                cmd.ExecuteNonQuery();
            }
        }

        private static void RollbackSafe(SQLiteConnection connection)
        {
            try
            {
                ExecuteNonQuery(connection, "ROLLBACK", null);
            }
            catch { }
        }
    }
}
