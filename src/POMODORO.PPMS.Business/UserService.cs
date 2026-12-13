using System;
using System.Collections.Generic;
using POMODORO.PPMS.Data;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Business
{
    /// <summary>
    /// Manages login accounts (username, password hash, role) independently of the
    /// employee record they belong to.
    /// </summary>
    public class UserService
    {
        private readonly string _connectionString;

        public UserService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<dynamic> GetRoles()
        {
            return DbHelper.Query(_connectionString,
                "SELECT Id, Name FROM Roles WHERE IsDeleted = 0 ORDER BY Name");
        }

        public List<dynamic> GetUsers()
        {
            string sql = @"
                SELECT u.Id, u.Username, r.Name as RoleName,
                       e.Id as EmployeeId, e.EmployeeCode,
                       e.FirstName || ' ' || e.LastName as EmployeeName,
                       u.IsLockedOut, u.LastLoginAt
                FROM Users u
                INNER JOIN Roles r ON u.RoleId = r.Id
                INNER JOIN Employees e ON u.EmployeeId = e.Id
                WHERE u.IsDeleted = 0
                ORDER BY u.Username";

            return DbHelper.Query(_connectionString, sql);
        }

        public bool IsUsernameAvailable(string username)
        {
            if (string.IsNullOrEmpty(username))
                return false;

            long count = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM Users WHERE Username = @username COLLATE NOCASE",
                new { username = username.Trim() });

            return count == 0;
        }

        public dynamic GetUserByUsername(string username)        {
            string sql = @"
                SELECT u.Id, u.Username, u.EmployeeId, u.RoleId, r.Name as RoleName,
                       e.FirstName, e.LastName, e.EmployeeCode
                FROM Users u
                INNER JOIN Roles r ON u.RoleId = r.Id
                INNER JOIN Employees e ON u.EmployeeId = e.Id
                WHERE u.Username = @username COLLATE NOCASE
                  AND u.IsDeleted = 0";

            return DbHelper.QueryFirstOrDefault(_connectionString, sql, new { username = username });
        }

        /// <summary>
        /// Creates a login account for an existing employee. Passwords are stored as
        /// PBKDF2-SHA256 hashes; the plain text value is never persisted or logged.
        /// </summary>
        public int CreateUser(int employeeId, string username, string password, string roleName)
        {
            if (employeeId <= 0)
                throw new ArgumentException("A valid employee is required.", "employeeId");
            if (string.IsNullOrEmpty(username))
                throw new ArgumentException("Username is required.", "username");
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password is required.", "password");
            if (password.Length < 6)
                throw new ArgumentException("Password must be at least 6 characters long.", "password");

            username = username.Trim();

            long duplicate = DbHelper.ExecuteScalarLong(_connectionString,
                "SELECT COUNT(*) FROM Users WHERE Username = @username COLLATE NOCASE",
                new { username = username });
            if (duplicate > 0)
                throw new InvalidOperationException("That username is already taken.");

            int roleId = DatabaseService.GetRoleId(roleName);
            if (roleId <= 0)
                throw new Exception(string.Format("Role '{0}' was not found.", roleName));

            int iterations = DatabaseService.GetPasswordIterations();
            var hasher = new PasswordHasher();
            string passwordHash = hasher.Hash(password, iterations);
            string salt = passwordHash.Split(':')[0];
            string now = DateTime.UtcNow.ToString("o");

            using (var connection = new SQLiteConnection(_connectionString))
            {
                using (var begin = new SQLiteCommand(connection, "BEGIN TRANSACTION"))
                    begin.ExecuteNonQuery();

                try
                {
                    long userId;

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO Users
                            (Username, PasswordHash, Salt, IterationCount, EmployeeId, RoleId,
                             IsLockedOut, FailedLoginAttempts, CreatedAt)
                        VALUES
                            (@username, @hash, @salt, @iterations, @employeeId, @roleId, 0, 0, @now)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            username = username,
                            hash = passwordHash,
                            salt = salt,
                            iterations = iterations,
                            employeeId = employeeId,
                            roleId = roleId,
                            now = now
                        });
                        cmd.ExecuteNonQuery();
                        userId = cmd.LastInsertRowId();
                    }

                    using (var cmd = new SQLiteCommand(connection, @"
                        INSERT INTO AuditLog (UserId, Action, Entity, NewValues, Machine)
                        VALUES (@userId, 'CREATE_USER', 'Users', @newValues, @machine)"))
                    {
                        DbHelper.BindParameters(cmd, new
                        {
                            userId = userId,
                            newValues = "Username=" + username + ";Role=" + roleName + ";EmployeeId=" + employeeId,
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

        public bool ChangePassword(int userId, string newPassword)
        {
            if (userId <= 0)
                throw new ArgumentException("A valid user is required.", "userId");
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
                throw new ArgumentException("Password must be at least 6 characters long.", "newPassword");

            int iterations = DatabaseService.GetPasswordIterations();
            var hasher = new PasswordHasher();
            string passwordHash = hasher.Hash(newPassword, iterations);
            string salt = passwordHash.Split(':')[0];

            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE Users
                SET PasswordHash = @hash, Salt = @salt, IterationCount = @iterations,
                    FailedLoginAttempts = 0, IsLockedOut = 0, LockoutEnd = NULL,
                    UpdatedAt = @now
                WHERE Id = @id AND IsDeleted = 0",
                new
                {
                    hash = passwordHash,
                    salt = salt,
                    iterations = iterations,
                    now = DateTime.UtcNow.ToString("o"),
                    id = userId
                });

            if (rows > 0)
            {
                DbHelper.Execute(_connectionString, @"
                    INSERT INTO AuditLog (UserId, Action, Entity, NewValues, Machine)
                    VALUES (@userId, 'CHANGE_PASSWORD', 'Users', 'Password changed', @machine)",
                    new { userId = userId, machine = Environment.MachineName });
            }

            return rows > 0;
        }

        public bool SetLocked(int userId, bool locked)
        {
            int rows = DbHelper.Execute(_connectionString, @"
                UPDATE Users
                SET IsLockedOut = @locked, FailedLoginAttempts = 0, LockoutEnd = NULL, UpdatedAt = @now
                WHERE Id = @id",
                new
                {
                    locked = locked ? 1 : 0,
                    now = DateTime.UtcNow.ToString("o"),
                    id = userId
                });

            return rows > 0;
        }
    }
}
