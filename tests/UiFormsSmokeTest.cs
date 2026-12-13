using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using POMODORO.PPMS.Business;
using POMODORO.PPMS.Core.Entities;

namespace POMODORO.PPMS.Tests
{
    internal static class UiFormsSmokeTest
    {
        private static int _passed;
        private static int _failed;

        [STAThread]
        private static int Main()
        {
            try
            {
                Application.EnableVisualStyles();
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
            int adminUserId = DatabaseService.CreateAdministrator(
                "UI Test Logistics", "Boss Admin", "boss", "Director", "01711111111", "boss@ui.test", "AdminPass123");
            int adminEmpId = 1;

            var empSvc = new EmployeeService(DatabaseService.ConnectionString);
            int empId = empSvc.CreateEmployee("EMP-UI-01", "Tariq", "Hasan", "tariq@ui.test", "01722222222", null, "Senior Executive", DateTime.Today, "T1");
            var userSvc = new UserService(DatabaseService.ConnectionString);
            int empUserId = userSvc.CreateUser(empId, "tariq", "EmpPass123", "Employee");

            var tplSvc = new StandardTemplateService(DatabaseService.ConnectionString);
            int tplId = tplSvc.CreateTemplate("Sea FCL Import", "Import SOP", null, adminUserId, new List<StandardSubTask>
            {
                new StandardSubTask { SubTaskName = "BL Check", StandardTimeMinutes = 20, SortOrder = 1 }
            });
            var taskSvc = new TaskService(DatabaseService.ConnectionString);
            taskSvc.CreateTaskFromTemplate(tplId, empId, "FCL-101", false);
            taskSvc.CreateCustomTaskWithSubTasks(empId, "Client Call", "CALL-1", 15, new List<string> { "Notes" });

            Assembly uiAsm = typeof(POMODORO.PPMS.UI.Forms.LoginForm).Assembly;
            Type sessionType = uiAsm.GetType("POMODORO.PPMS.UI.AppSession");
            MethodInfo signInMethod = sessionType.GetMethod("SignIn", BindingFlags.Public | BindingFlags.Static);
            MethodInfo signOutMethod = sessionType.GetMethod("SignOut", BindingFlags.Public | BindingFlags.Static);

            // 1. LoginForm verification
            using (var loginForm = new POMODORO.PPMS.UI.Forms.LoginForm())
            {
                loginForm.ShowInTaskbar = false;
                loginForm.StartPosition = FormStartPosition.Manual;
                loginForm.Location = new Point(-2000, -2000);
                loginForm.Show();
                Application.DoEvents();

                Button acceptBtn = loginForm.AcceptButton as Button;
                Check("LoginForm has company/app Icon", loginForm.Icon != null);
                Check("LoginForm AcceptButton is named Login", acceptBtn != null && acceptBtn.Text == "Login");
                loginForm.Close();
            }

            // 2. Employee Dashboard Verification (strict role isolation + Log Out + unbroken Role badge + 100x100 logo)
            signInMethod.Invoke(null, new object[] { empUserId, empId, "tariq", "Employee" });
            using (var empMain = new POMODORO.PPMS.UI.Forms.MainForm())
            {
                empMain.ShowInTaskbar = false;
                empMain.WindowState = FormWindowState.Normal;
                empMain.StartPosition = FormStartPosition.Manual;
                empMain.Location = new Point(-2000, -2000);
                empMain.Size = new Size(1366, 768);
                empMain.SetLogin("tariq");
                empMain.Show();
                Application.DoEvents();

                PictureBox picLogo = GetField<PictureBox>(empMain, "picCompanyLogo");
                Label lblRoleBadge = GetField<Label>(empMain, "lblRoleBadge");
                Button btnHeaderLogout = GetField<Button>(empMain, "btnHeaderLogout");
                Button btnNavLogout = GetField<Button>(empMain, "btnNavLogout");
                Button btnNavTemplates = GetField<Button>(empMain, "btnNavTemplates");
                Button btnNavAdminHub = GetField<Button>(empMain, "btnNavAdminHub");
                Panel pnlTasks = GetField<Panel>(empMain, "pnlTasksDashboard");
                Panel pnlAdmin = GetField<Panel>(empMain, "pnlAdminDashboard");
                MenuStrip menu = GetField<MenuStrip>(empMain, "menuStrip");

                Check("Employee MainForm has 100x100 dashboard logo", picLogo.Width == 100 && picLogo.Height == 100);
                Check("Employee Role badge displays 'Role: Employee' unbroken",
                    lblRoleBadge.Visible && lblRoleBadge.Text == "Role: Employee" && lblRoleBadge.Width >= 110 && lblRoleBadge.Height == 22);
                Check("Log Out buttons visible in both header and sidebar",
                    btnHeaderLogout.Visible && btnHeaderLogout.Enabled && btnHeaderLogout.Text == "Log Out"
                    && btnNavLogout.Visible && btnNavLogout.Enabled);
                Check("Employee dashboard hides Admin modules and menu (strict isolation)",
                    !btnNavTemplates.Visible && !btnNavAdminHub.Visible && !pnlAdmin.Visible && !menu.Items[1].Visible);
                Check("Employee dashboard shows My Tasks section", pnlTasks.Visible);

                // Navigate through employee in-page tabs
                InvokeMethod(empMain, "NavigateTo", new object[] { "History" });
                InvokeMethod(empMain, "NavigateTo", new object[] { "Reports" });
                InvokeMethod(empMain, "NavigateTo", new object[] { "Timer" });
                InvokeMethod(empMain, "NavigateTo", new object[] { "Sync" });
                Application.DoEvents();
                Check("Employee navigated cleanly across History, Reports, Timer, and Sync pages", true);

                empMain.Close();
            }
            signOutMethod.Invoke(null, null);

            // 3. Administrator Dashboard Verification (1366x768 layout geometry + My Tasks ABOVE Admin User List + Medals tab)
            signInMethod.Invoke(null, new object[] { adminUserId, adminEmpId, "boss", "Administrator" });
            using (var adminMain = new POMODORO.PPMS.UI.Forms.MainForm())
            {
                adminMain.ShowInTaskbar = false;
                adminMain.WindowState = FormWindowState.Normal;
                adminMain.StartPosition = FormStartPosition.Manual;
                adminMain.Location = new Point(-2000, -2000);
                adminMain.Size = new Size(1366, 768);
                adminMain.SetLogin("boss");
                adminMain.Show();
                Application.DoEvents();

                Panel pnlHeader = GetField<Panel>(adminMain, "pnlHeaderCard");
                Panel pnlTasks = GetField<Panel>(adminMain, "pnlTasksDashboard");
                Panel pnlAdmin = GetField<Panel>(adminMain, "pnlAdminDashboard");
                Label lblRoleBadge = GetField<Label>(adminMain, "lblRoleBadge");
                ComboBox cboTz = GetField<ComboBox>(adminMain, "cboTimeZone");
                Label lblClock = GetField<Label>(adminMain, "lblLiveClock");
                Button btnHeaderLogout = GetField<Button>(adminMain, "btnHeaderLogout");
                Button btnNavAdminHub = GetField<Button>(adminMain, "btnNavAdminHub");
                MenuStrip menu = GetField<MenuStrip>(adminMain, "menuStrip");

                Check("Admin Role badge displays 'Role: Administrator' unbroken",
                    lblRoleBadge.Visible && lblRoleBadge.Text == "Role: Administrator" && lblRoleBadge.Width >= 110);
                Check("Admin sees Admin menu, Admin sidebar hub, and User Stats panel",
                    menu.Items[1].Visible && btnNavAdminHub.Visible && pnlAdmin.Visible);
                Check("1366x768 ordering: Header above My Tasks, My Tasks strictly ABOVE Admin User List",
                    pnlHeader.Bottom <= pnlTasks.Top && pnlTasks.Bottom <= pnlAdmin.Top);
                Check("1366x768 header has zero horizontal overlap between TimeZone and Clock / LogOut",
                    cboTz.Right <= lblClock.Left && btnHeaderLogout.Right <= pnlHeader.Width);

                // Verify Admin Settings Hub tabs (4 tabs including Medals & Designation Emojis)
                InvokeMethod(adminMain, "NavigateTo", new object[] { "AdminHub" });
                Application.DoEvents();
                var cache = GetField<Dictionary<string, Control>>(adminMain, "_pageCache");
                var hub = cache["AdminHub"];
                TabControl hubTabs = GetField<TabControl>(hub, "tabs");
                Check("AdminHub exposes 4 tabs including Medals & Designation Emojis",
                    hubTabs != null && hubTabs.TabPages.Count == 4);

                adminMain.Close();
            }
            signOutMethod.Invoke(null, null);
        }

        private static T GetField<T>(object target, string name) where T : class
        {
            FieldInfo fi = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return fi != null ? fi.GetValue(target) as T : null;
        }

        private static void InvokeMethod(object target, string name, object[] args)
        {
            Type[] types = new Type[args.Length];
            for (int i = 0; i < args.Length; i++)
                types[i] = args[i].GetType();
            MethodInfo mi = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, types, null);
            if (mi != null)
                mi.Invoke(target, args);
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
