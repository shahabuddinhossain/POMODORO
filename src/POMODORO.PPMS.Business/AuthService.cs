using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using POMODORO.PPMS.Data;
using POMODORO.PPMS.Security;

namespace POMODORO.PPMS.Business
{
    public class AuthService
    {
        private string _connectionString;
        private PasswordHasher _passwordHasher = new PasswordHasher();

        public AuthService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public bool ValidateUser(string username, string password)
        {
            string sql = @"
                SELECT u.Id, u.Username, u.PasswordHash, u.Salt, u.IterationCount, u.IsLockedOut, u.FailedLoginAttempts, u.LockoutEnd, r.Name as RoleName
                FROM Users u
                INNER JOIN Roles r ON u.RoleId = r.Id
                WHERE u.Username = @user COLLATE NOCASE AND u.IsDeleted = 0";

            dynamic user = DbHelper.QueryFirstOrDefault(_connectionString, sql, new { user = username });
            if (user == null) return false;

            if (user.IsLockedOut == 1)
            {
                if (user.LockoutEnd != null && DateTime.Parse(user.LockoutEnd) > DateTime.UtcNow)
                    return false;
                ResetFailedAttempts((int)user.Id);
            }

            bool isValid = _passwordHasher.Verify(password, user.PasswordHash);

            if (isValid)
            {
                ResetFailedAttempts((int)user.Id);
                UpdateLastLogin((int)user.Id);
                return true;
            }

            IncrementFailedAttempts((int)user.Id);
            return false;
        }

        private void ResetFailedAttempts(int userId)
        {
            DbHelper.Execute(_connectionString, "UPDATE Users SET FailedLoginAttempts = 0, IsLockedOut = 0, LockoutEnd = NULL WHERE Id = @id", new { id = userId });
        }

        private void IncrementFailedAttempts(int userId)
        {
            dynamic user = DbHelper.QueryFirstOrDefault(_connectionString, "SELECT FailedLoginAttempts FROM Users WHERE Id = @id", new { id = userId });
            if (user == null) return;

            int attempts = (int)user.FailedLoginAttempts + 1;
            if (attempts >= 5)
            {
                DbHelper.Execute(_connectionString, @"
                    UPDATE Users SET FailedLoginAttempts = @att, IsLockedOut = 1, LockoutEnd = @lockout WHERE Id = @id",
                    new { att = attempts, lockout = DateTime.UtcNow.AddMinutes(30).ToString("o"), id = userId });
            }
            else
            {
                DbHelper.Execute(_connectionString, "UPDATE Users SET FailedLoginAttempts = @att WHERE Id = @id", new { att = attempts, id = userId });
            }
        }

        private void UpdateLastLogin(int userId)
        {
            DbHelper.Execute(_connectionString, "UPDATE Users SET LastLoginAt = @now WHERE Id = @id", new { now = DateTime.UtcNow.ToString("o"), id = userId });
        }

        public bool UserHasPermission(int userId, string permissionCode)
        {
            string sql = @"
                SELECT COUNT(*) FROM Users u
                INNER JOIN RolePermissions rp ON u.RoleId = rp.RoleId
                INNER JOIN Permissions p ON rp.PermissionId = p.Id
                WHERE u.Id = @userId AND p.Code = @perm AND u.IsDeleted = 0 AND p.IsDeleted = 0";

            var count = DbHelper.ExecuteScalarLong(_connectionString, sql, new { userId, perm = permissionCode });
            return count > 0;
        }

        public bool IsAdminExists()
        {
            string sql = "SELECT COUNT(*) FROM Users u INNER JOIN Roles r ON u.RoleId = r.Id WHERE r.Name = 'Administrator' AND u.IsDeleted = 0";
            var count = DbHelper.ExecuteScalarLong(_connectionString, sql);
            return count > 0;
        }
    }
}
