using System;
using System.Collections.Generic;
using System.IO;
using POMODORO.PPMS.Data;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Owns database bootstrapping: locating the portable data folder, applying schema
    /// migrations, seeding reference data and creating the first administrator account.
    /// Every UI entry point must call Initialize() before touching the database.
    /// </summary>
    public static class DatabaseService
    {
        private const string DbFileName = "local_user.db";
        private const int DefaultHashIterations = 100000;

        private static bool _initialized = false;

        public static string BaseDirectory
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string DataDirectory
        {
            get { return Path.Combine(BaseDirectory, "data"); }
        }

        public static string DatabasePath
        {
            get { return Path.Combine(DataDirectory, DbFileName); }
        }

        public static string MigrationsDirectory
        {
            get { return Path.Combine(DataDirectory, "migrations"); }
        }

        public static string ConnectionString
        {
            get { return "DataSource=" + DatabasePath; }
        }

        /// <summary>
        /// Creates the data folder, applies pending migrations and seeds reference data.
        /// Safe to call repeatedly; migrations are versioned and seeding is idempotent.
        /// </summary>
        public static void Initialize()
        {
            if (_initialized)
                return;

            if (!Directory.Exists(DataDirectory))
                Directory.CreateDirectory(DataDirectory);

            if (!Directory.Exists(MigrationsDirectory) || Directory.GetFiles(MigrationsDirectory, "*.sql").Length == 0)
                throw new Exception(string.Format(
                    "Database migration scripts were not found in '{0}'. The 'data\\migrations' folder must ship with the application.",
                    MigrationsDirectory));

            var migrationManager = new MigrationManager(ConnectionString, MigrationsDirectory);
            migrationManager.Migrate();

            SeedReferenceData();
            _initialized = true;
        }

        public static bool AdminExists()
        {
            Initialize();

            string sql = @"
                SELECT COUNT(*)
                FROM Users u
                INNER JOIN Roles r ON u.RoleId = r.Id
                WHERE r.Name = 'Administrator' AND u.IsDeleted = 0 AND u.PasswordHash <> ''";

            return DbHelper.ExecuteScalarLong(ConnectionString, sql) > 0;
        }

        public static int GetRoleId(string roleName)
        {
            string sql = "SELECT Id FROM Roles WHERE Name = @name AND IsDeleted = 0";
            long id = DbHelper.ExecuteScalarLong(ConnectionString, sql, new { name = roleName });
            return (int)id;
        }

        public static int GetPasswordIterations()
        {
            long value = DbHelper.ExecuteScalarLong(ConnectionString,
                "SELECT Value FROM Configuration WHERE Key = 'PasswordHashIterations'");

            if (value <= 0)
                return DefaultHashIterations;

            return (int)value;
        }

        /// <summary>
        /// Creates the first administrator: employee record, login account with a PBKDF2
        /// password hash, company configuration and an audit entry - all in one transaction.
        /// </summary>
        public static int CreateAdministrator(
            string companyName,
            string adminName,
            string username,
            string designation,
            string mobile,
            string email,
            string password)
        {
            Initialize();

            if (string.IsNullOrEmpty(companyName))
                throw new ArgumentException("Company name is required.", "companyName");
            if (string.IsNullOrEmpty(adminName))
                throw new ArgumentException("Administrator name is required.", "adminName");
            if (string.IsNullOrEmpty(username))
                throw new ArgumentException("Login username is required.", "username");
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password is required.", "password");
            if (password.Length < 6)
                throw new ArgumentException("Password must be at least 6 characters long.", "password");

            if (AdminExists())
                throw new InvalidOperationException("An administrator account already exists. Use the login screen instead.");

            username = username.Trim();

            long existingUser = DbHelper.ExecuteScalarLong(ConnectionString,
                "SELECT COUNT(*) FROM Users WHERE Username = @username", new { username = username });
            if (existingUser > 0)
                throw new InvalidOperationException("That username is already taken. Choose another one.");

            int administratorRoleId = GetRoleId("Administrator");
            if (administratorRoleId <= 0)
                throw new Exception("The 'Administrator' role is missing from the database.");

            var hasher = new PasswordHasher();
            string passwordHash = hasher.Hash(password, DefaultHashIterations);
            string salt = passwordHash.Split(':')[0];

            string employeeCode = BuildUniqueEmployeeCode(username);
            string now = DateTime.Now.ToString("o");

            using (var connection = new SQLiteConnection(ConnectionString))
            {
                using (var begin = new SQLiteCommand(connection, "BEGIN TRANSACTION"))
                    begin.ExecuteNonQuery();

                try
                {
                    long departmentId = EnsureDepartment(connection, "General", "Default department");
                    long employeeId;

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO Employees
                            (EmployeeCode, FirstName, LastName, Email, Mobile, DepartmentId, Designation, JoiningDate, IsActive)
                        VALUES
                            (@code, @firstName, '', @email, @mobile, @departmentId, @designation, @joining, 1)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            code = employeeCode,
                            firstName = adminName,
                            email = email,
                            mobile = mobile,
                            departmentId = departmentId,
                            designation = designation,
                            joining = now
                        });
                        cmd.ExecuteNonQuery();
                        employeeId = cmd.LastInsertRowId();
                    }

                    long userId;

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO Users
                            (Username, PasswordHash, Salt, IterationCount, EmployeeId, RoleId,
                             IsLockedOut, FailedLoginAttempts)
                        VALUES
                            (@username, @hash, @salt, @iterations, @employeeId, @roleId, 0, 0)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            username = username,
                            hash = passwordHash,
                            salt = salt,
                            iterations = DefaultHashIterations,
                            employeeId = employeeId,
                            roleId = administratorRoleId
                        });
                        cmd.ExecuteNonQuery();
                        userId = cmd.LastInsertRowId();
                    }

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT OR REPLACE INTO Configuration (Key, Value, Description)
                        VALUES ('CompanyName', @company, 'Company name captured during admin setup')"))
                    {
                        DbHelper.BindParameters(cmd, new { company = companyName });
                        cmd.ExecuteNonQuery();
                    }

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO CompanyInfo (CompanyName, AdminName, Designation, Mobile, Email, UpdatedAt)
                        VALUES (@company, @adminName, @designation, @mobile, @email, @now)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            company = companyName,
                            adminName = adminName,
                            designation = designation ?? string.Empty,
                            mobile = mobile ?? string.Empty,
                            email = email ?? string.Empty,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                    }

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO AuditLog (UserId, Action, Entity, NewValues, Machine)
                        VALUES (@userId, 'CREATE_ADMIN', 'Users', @newValues, @machine)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            userId = userId,
                            newValues = "Username=" + username + ";EmployeeCode=" + employeeCode,
                            machine = Environment.MachineName
                        });
                        cmd.ExecuteNonQuery();
                    }

                    using (var commit = new SQLiteCommand(connection, "COMMIT"))
                        commit.ExecuteNonQuery();

                    return (int)userId;
                }
                catch
                {
                    try
                    {
                        using (var rollback = new SQLiteCommand(connection, "ROLLBACK"))
                            rollback.ExecuteNonQuery();
                    }
                    catch { }

                    throw;
                }
            }
        }

        private static long EnsureDepartment(SQLiteConnection connection, string name, string description)
        {
            using (var cmd = new SQLiteCommand(connection, "SELECT Id FROM Departments WHERE Name = @name LIMIT 1"))
            {
                DbHelper.BindParameters(cmd, new { name = name });
                object existing = cmd.ExecuteScalar();
                if (existing != null)
                    return Convert.ToInt64(existing);
            }

            using (var cmd = new SQLiteCommand(connection,
                "INSERT INTO Departments (Name, Description) VALUES (@name, @description)"))
            {
                DbHelper.BindParameters(cmd, new { name = name, description = description });
                cmd.ExecuteNonQuery();
                return cmd.LastInsertRowId();
            }
        }

        private static string BuildUniqueEmployeeCode(string username)        {
            string baseCode = "ADM-" + SanitizeCode(username).ToUpperInvariant();
            string candidate = baseCode;
            int suffix = 1;

            while (DbHelper.ExecuteScalarLong(ConnectionString,
                       "SELECT COUNT(*) FROM Employees WHERE EmployeeCode = @code", new { code = candidate }) > 0)
            {
                suffix++;
                candidate = baseCode + "-" + suffix;
            }

            return candidate;
        }

        private static string SanitizeCode(string value)
        {
            var builder = new System.Text.StringBuilder();
            foreach (char c in value)
            {
                if (char.IsLetterOrDigit(c))
                    builder.Append(c);
                else if (builder.Length > 0 && builder[builder.Length - 1] != '-')
                    builder.Append('-');
            }
            return builder.Length == 0 ? "USER" : builder.ToString().Trim('-');
        }

        /// <summary>
        /// Seeds roles, permissions and configurable defaults. Uses INSERT OR IGNORE so the
        /// method can run on every startup without touching existing data.
        /// </summary>
        private static void SeedReferenceData()
        {
            var statements = new List<string>();

            statements.Add("INSERT OR IGNORE INTO Roles (Name, Description) VALUES ('Administrator', 'Full system access')");
            statements.Add("INSERT OR IGNORE INTO Roles (Name, Description) VALUES ('Manager', 'Team level access')");
            statements.Add("INSERT OR IGNORE INTO Roles (Name, Description) VALUES ('Employee', 'Standard user access')");

            statements.Add("INSERT OR IGNORE INTO Departments (Name, Description) VALUES ('General', 'Default department')");

            statements.Add("INSERT OR IGNORE INTO Permissions (Name, Code, Description) VALUES ('Manage Users', 'USER_MANAGE', 'Create and edit users')");
            statements.Add("INSERT OR IGNORE INTO Permissions (Name, Code, Description) VALUES ('Manage Tasks', 'TASK_MANAGE', 'Create and complete tasks')");
            statements.Add("INSERT OR IGNORE INTO Permissions (Name, Code, Description) VALUES ('View Reports', 'REPORT_VIEW', 'View performance reports')");
            statements.Add("INSERT OR IGNORE INTO Permissions (Name, Code, Description) VALUES ('Manage Settings', 'ADMIN_SETTINGS', 'Change system configuration')");
            statements.Add("INSERT OR IGNORE INTO Permissions (Name, Code, Description) VALUES ('Export Data', 'DATA_EXPORT', 'Export encrypted data')");

            statements.Add(@"
                INSERT OR IGNORE INTO RolePermissions (RoleId, PermissionId)
                SELECT r.Id, p.Id FROM Roles r CROSS JOIN Permissions p
                WHERE r.Name = 'Administrator'");

            statements.Add(@"
                INSERT OR IGNORE INTO RolePermissions (RoleId, PermissionId)
                SELECT r.Id, p.Id FROM Roles r CROSS JOIN Permissions p
                WHERE r.Name = 'Manager' AND p.Code IN ('TASK_MANAGE', 'REPORT_VIEW')");

            statements.Add(@"
                INSERT OR IGNORE INTO RolePermissions (RoleId, PermissionId)
                SELECT r.Id, p.Id FROM Roles r CROSS JOIN Permissions p
                WHERE r.Name = 'Employee' AND p.Code IN ('TASK_MANAGE')");

            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('PomodoroWorkMinutes', '50', 'Pomodoro work duration in minutes')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('PomodoroBreakMinutes', '10', 'Pomodoro break duration in minutes')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('PomodoroTotalMinutes', '60', 'Work plus break must equal 60 minutes')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('PasswordHashIterations', '100000', 'PBKDF2 iteration count')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('LowPerformanceThreshold', '60', 'Performance percentage that triggers a warning')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('StandardTaskMinutesPerPoint', '10', 'Minutes of standard task work required per earned point')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('StandardTaskMinPoints', '1', 'Minimum points awarded for a valid standard task completion')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('FullDayWorkMinutes', '300', 'Full day ideal standard task minutes (5 hours = 100%)')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('HalfDayWorkMinutes', '150', 'Half day ideal standard task minutes (2.5 hours = 100%)')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('MinStandardWorkPercent', '60', 'Minimum percentage of workday minutes expected on standard tasks')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('LowPerformanceWorkPercent', '50', 'Threshold below which daily work hours indicate Low Performance')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('MaxClockSkewMinutes', '5', 'Maximum allowed difference in minutes between system clock and online UTC time')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('SelectedTimeZoneId', '', 'Preferred Windows TimeZoneInfo ID for local and internet clock display')");
            statements.Add("INSERT OR IGNORE INTO Configuration (Key, Value, Description) VALUES ('IdleTimeoutMinutes', '5', 'Minutes of inactivity before active Pomodoro work auto-pauses (0 disables)')");

            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Fat Beaver', 'FB', 0, 19, 'Busy Eating, Not Producing'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Fat Beaver')");
            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Cow', 'CW', 20, 39, 'Too Slow To Compete'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Cow')");
            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Panda', 'PD', 40, 59, 'Working, But Below Expectations'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Panda')");
            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Deer', 'DR', 60, 79, 'On The Right Track'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Deer')");
            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Tiger', 'TG', 80, 94, 'Strong Performer'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Tiger')");
            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Lion', 'LN', 95, 109, 'Top Performer'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Lion')");
            statements.Add(@"
                INSERT INTO AnimalRanks (RankName, Emoji, MinPercentage, MaxPercentage, Tagline)
                SELECT 'Dragon', 'DG', 110, 9999, 'Benchmark Breaker'
                WHERE NOT EXISTS (SELECT 1 FROM AnimalRanks WHERE RankName = 'Dragon')");

            statements.Add(@"
                INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description)
                SELECT 'Early Hero', 'Hero', 10, 'Completed a standard task at least 10% faster than standard time'
                WHERE NOT EXISTS (SELECT 1 FROM Achievements WHERE EarlyCompletionPercent = 10 AND BadgeType = 'Hero')");
            statements.Add(@"
                INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description)
                SELECT 'Bronze Medal', 'Medal', 20, 'Completed a standard task at least 20% faster than standard time'
                WHERE NOT EXISTS (SELECT 1 FROM Achievements WHERE EarlyCompletionPercent = 20 AND BadgeType = 'Medal')");
            statements.Add(@"
                INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description)
                SELECT 'Silver Medal', 'Medal', 30, 'Completed a standard task at least 30% faster than standard time'
                WHERE NOT EXISTS (SELECT 1 FROM Achievements WHERE EarlyCompletionPercent = 30 AND BadgeType = 'Medal')");
            statements.Add(@"
                INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description)
                SELECT 'Golden Trophy', 'Trophy', 40, 'Completed a standard task at least 40% faster than standard time'
                WHERE NOT EXISTS (SELECT 1 FROM Achievements WHERE EarlyCompletionPercent = 40 AND BadgeType = 'Trophy')");
            statements.Add(@"
                INSERT INTO Achievements (AchievementName, BadgeType, EarlyCompletionPercent, Description)
                SELECT 'Sword of Speed', 'Sword', 50, 'Completed a standard task at least 50% faster than standard time'
                WHERE NOT EXISTS (SELECT 1 FROM Achievements WHERE EarlyCompletionPercent = 50 AND BadgeType = 'Sword')");

            statements.Add(@"
                INSERT INTO TaskCategories (Name, Description)
                SELECT 'Freight Forwarding', 'Standard freight-forwarding shipment tasks'
                WHERE NOT EXISTS (SELECT 1 FROM TaskCategories WHERE Name = 'Freight Forwarding' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskCategories (Name, Description)
                SELECT 'Custom', 'Ad-hoc and non-standard custom tasks'
                WHERE NOT EXISTS (SELECT 1 FROM TaskCategories WHERE Name = 'Custom' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Air Import', 60, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Air Import' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Air Export', 60, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Air Export' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Sea FCL Import', 90, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Sea FCL Import' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Sea FCL Export', 90, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Sea FCL Export' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Sea LCL Import', 75, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Sea LCL Import' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Sea LCL Export', 75, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Sea LCL Export' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Standard File Task', 60, 1 FROM TaskCategories c
                WHERE c.Name = 'Freight Forwarding' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Standard File Task' AND IsDeleted = 0)");

            statements.Add(@"
                INSERT INTO TaskTypes (CategoryId, Name, StandardTimeMinutes, IsStandard)
                SELECT c.Id, 'Custom Task', 0, 0 FROM TaskCategories c
                WHERE c.Name = 'Custom' AND c.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM TaskTypes WHERE Name = 'Custom Task' AND IsDeleted = 0)");

            int[] defaultTargets = new int[] { 300, 300, 300, 300, 300, 0, 150 };
            int[] defaultWorking = new int[] { 1, 1, 1, 1, 1, 0, 1 };
            for (int dow = 0; dow <= 6; dow++)
            {
                statements.Add(string.Format(@"
                    INSERT INTO WeekdaySchedules (DayOfWeek, DailyTaskTargetMinutes, IsWorkingDay)
                    SELECT {0}, {1}, {2}
                    WHERE NOT EXISTS (SELECT 1 FROM WeekdaySchedules WHERE DayOfWeek = {0} AND IsDeleted = 0)",
                    dow, defaultTargets[dow], defaultWorking[dow]));
            }

            statements.Add("INSERT OR IGNORE INTO CareerRanks (RankName, MinPoints, MaxPoints) VALUES ('Junior', 0, 499)");
            statements.Add("INSERT OR IGNORE INTO CareerRanks (RankName, MinPoints, MaxPoints) VALUES ('Senior', 500, 1999)");
            statements.Add("INSERT OR IGNORE INTO CareerRanks (RankName, MinPoints, MaxPoints) VALUES ('Elite', 2000, 999999)");

            statements.Add("INSERT OR IGNORE INTO MilitaryRanks (RankName, MinPoints, MaxPoints) VALUES ('Recruit', 0, 99)");
            statements.Add("INSERT OR IGNORE INTO MilitaryRanks (RankName, MinPoints, MaxPoints) VALUES ('Corporal', 100, 299)");
            statements.Add("INSERT OR IGNORE INTO MilitaryRanks (RankName, MinPoints, MaxPoints) VALUES ('Sergeant', 300, 999)");
            statements.Add("INSERT OR IGNORE INTO MilitaryRanks (RankName, MinPoints, MaxPoints) VALUES ('Captain', 1000, 999999)");

            using (var connection = new SQLiteConnection(ConnectionString))
            {
                using (var begin = new SQLiteCommand(connection, "BEGIN TRANSACTION"))
                    begin.ExecuteNonQuery();

                try
                {
                    foreach (string sql in statements)
                    {
                        connection.ExecuteScript(sql);
                    }

                    using (var commit = new SQLiteCommand(connection, "COMMIT"))
                        commit.ExecuteNonQuery();
                }
                catch
                {
                    try
                    {
                        using (var rollback = new SQLiteCommand(connection, "ROLLBACK"))
                            rollback.ExecuteNonQuery();
                    }
                    catch { }

                    throw;
                }
            }
        }
    }
}
