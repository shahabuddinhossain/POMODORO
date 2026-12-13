using System;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.Tests
{
    /// <summary>
    /// Seeds an administrator into the database that sits next to this executable.
    /// Used by the UI end-to-end test.
    /// </summary>
    internal static class SeedAdmin
    {
        private static int Main(string[] args)
        {
            string username = args.Length > 0 ? args[0] : "testuser";
            string password = args.Length > 1 ? args[1] : "Secret123";

            try
            {
                DatabaseService.Initialize();

                if (!DatabaseService.AdminExists())
                {
                    DatabaseService.CreateAdministrator(
                        "E2E Company", "E2E Admin", username, "Administrator",
                        "01700000000", "e2e@example.com", password);
                }

                Console.WriteLine("SEEDED:" + username);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("SEED_FAILED: " + ex.Message);
                return 1;
            }
        }
    }
}
