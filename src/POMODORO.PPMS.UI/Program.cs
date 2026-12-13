using System;
using System.Windows.Forms;
using POMODORO.PPMS.Infrastructure;

namespace POMODORO.PPMS.UI
{
    static class Program
    {
        public static ILoggerService Logger { get; private set; }

        [STAThread]
        static void Main()
        {
            Logger = new LoggerService();

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Logger.Info("POMODORO PPMS starting...");

                using (var loginForm = new Forms.LoginForm())
                {
                    if (loginForm.ShowDialog() == DialogResult.OK)
                    {
                        Logger.Info(string.Format("User logged in: {0}", loginForm.LoggedInUsername));

                        using (var mainForm = new Forms.MainForm())
                        {
                            mainForm.SetLogin(loginForm.LoggedInUsername);
                            Application.Run(mainForm);
                        }
                    }
                    else
                    {
                        Logger.Info("Application closed at login screen.");
                    }
                }
            }
            catch (Exception ex)
            {
                if (Logger != null)
                    Logger.Fatal(ex, "Unhandled exception during application startup.");

                MessageBox.Show(string.Format("An error occurred: {0}", ex.Message), "POMODORO PPMS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
