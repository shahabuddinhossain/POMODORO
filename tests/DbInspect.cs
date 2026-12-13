using System;
using POMODORO.PPMS.Data;

namespace POMODORO.PPMS.Tests
{
    internal static class DbInspect
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: DbInspect.exe <path-to-database>");
                return 1;
            }

            string connectionString = "DataSource=" + args[0];

            Console.WriteLine("Database: " + args[0]);
            Console.WriteLine("SchemaVersion rows: " + DbHelper.ExecuteScalarLong(connectionString, "SELECT COUNT(*) FROM SchemaVersion"));
            Console.WriteLine("SchemaVersion:      " + DbHelper.ExecuteScalarLong(connectionString, "SELECT MAX(Version) FROM SchemaVersion"));
            Console.WriteLine("Roles:              " + DbHelper.ExecuteScalarLong(connectionString, "SELECT COUNT(*) FROM Roles"));
            Console.WriteLine("Permissions:        " + DbHelper.ExecuteScalarLong(connectionString, "SELECT COUNT(*) FROM Permissions"));
            Console.WriteLine("RolePermissions:    " + DbHelper.ExecuteScalarLong(connectionString, "SELECT COUNT(*) FROM RolePermissions"));
            Console.WriteLine("Configuration:      " + DbHelper.ExecuteScalarLong(connectionString, "SELECT COUNT(*) FROM Configuration"));
            Console.WriteLine("Users:              " + DbHelper.ExecuteScalarLong(connectionString, "SELECT COUNT(*) FROM Users"));

            foreach (dynamic role in DbHelper.Query(connectionString, "SELECT Id, Name FROM Roles ORDER BY Id"))
                Console.WriteLine(string.Format("  Role {0}: {1}", role.Id, role.Name));

            return 0;
        }
    }
}
