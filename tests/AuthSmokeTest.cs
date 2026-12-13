using System;
using System.IO;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class AuthSmokeTest
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            try
            {
                RunTests();
            }
            catch (Exception ex)
            {
                Console.WriteLine("FATAL: " + ex);
                _failed++;
            }

            Console.WriteLine();
            Console.WriteLine(string.Format("RESULT: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTests()
        {
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            string dbPath = Path.Combine(dataDir, "local_user.db");

            if (File.Exists(dbPath))
                File.Delete(dbPath);

            DatabaseService.Initialize();

            Check("Database file created", File.Exists(dbPath));
            Check("Migrations applied (Roles table populated)",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM Roles") == 3);
            Check("Configuration seeded",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM Configuration") > 0);
            Check("Scalar helper returns real COUNT (not rowid)",
                DbHelper.ExecuteScalarLong(DatabaseService.ConnectionString, "SELECT COUNT(*) FROM Users") == 0);
            Check("No administrator before setup", !DatabaseService.AdminExists());

            int userId = DatabaseService.CreateAdministrator(
                "Acme Packaging", "Rahim Uddin", "rahim", "Admin", "01700000000", "rahim@example.com", "Secret123");
            Check("Administrator user created", userId > 0);
            Check("Administrator detected after setup", DatabaseService.AdminExists());

            var auth = new AuthService(DatabaseService.ConnectionString);

            Check("Correct username and password accepted", auth.ValidateUser("rahim", "Secret123"));
            Check("Wrong password rejected", !auth.ValidateUser("rahim", "wrong-password"));
            Check("Empty password rejected", !auth.ValidateUser("rahim", ""));
            Check("Unknown username rejected", !auth.ValidateUser("nobody", "Secret123"));
            Check("Username is case-insensitive", auth.ValidateUser("RAHIM", "Secret123"));

            dynamic stored = DbHelper.QueryFirstOrDefault(
                DatabaseService.ConnectionString,
                "SELECT Username, PasswordHash, Salt, RoleId FROM Users WHERE Username = @u",
                new { u = "rahim" });

            Check("Password is not stored in plain text", stored != null && Convert.ToString(stored.PasswordHash) != "Secret123");
            Check("Password hash uses salt:iterations:hash format",
                stored != null && Convert.ToString(stored.PasswordHash).Split(':').Length == 3);
            Check("Salt column is populated", stored != null && !string.IsNullOrEmpty(Convert.ToString(stored.Salt)));
            Check("Administrator role assigned",
                stored != null && (int)DatabaseService.GetRoleId("Administrator") == (int)stored.RoleId);

            try
            {
                DatabaseService.CreateAdministrator("Second Co", "Other", "other", "", "", "", "Secret123");
                Check("Second administrator blocked", false);
            }
            catch (InvalidOperationException)
            {
                Check("Second administrator blocked", true);
            }

            // Lockout after repeated failures must persist and block a correct password.
            var lockedAuth = new AuthService(DatabaseService.ConnectionString);
            for (int i = 0; i < 5; i++)
                lockedAuth.ValidateUser("rahim", "bad");

            Check("Account locked out after 5 failures", !lockedAuth.ValidateUser("rahim", "Secret123"));
        }

        private static void Check(string name, bool condition)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine("PASS: " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("FAIL: " + name);
            }
        }
    }
}
