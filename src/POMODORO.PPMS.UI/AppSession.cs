using System;
using POMODORO.PPMS.Business;

namespace POMODORO.PPMS.UI
{
    /// <summary>
    /// Holds the authenticated user for the lifetime of the process. Populated only
    /// after a successful password check in LoginForm.
    /// </summary>
    internal static class AppSession
    {
        public static int UserId { get; private set; }
        public static int EmployeeId { get; private set; }
        public static string Username { get; private set; }
        public static string RoleName { get; private set; }

        static AppSession()
        {
            Username = string.Empty;
            RoleName = string.Empty;
        }

        public static bool IsSignedIn
        {
            get { return UserId > 0; }
        }

        public static bool IsAdministrator
        {
            get { return string.Equals(RoleName, "Administrator", StringComparison.OrdinalIgnoreCase); }
        }

        public static void SignIn(int userId, int employeeId, string username, string roleName)
        {
            UserId = userId;
            EmployeeId = employeeId;
            Username = username;
            RoleName = roleName;
        }

        public static void SignOut()
        {
            UserId = 0;
            EmployeeId = 0;
            Username = string.Empty;
            RoleName = string.Empty;
        }
    }
}
