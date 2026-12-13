using System;
using System.Drawing;
using System.Windows.Forms;

namespace POMODORO.PPMS.UI
{
    internal static class WellnessNotificationHelper
    {
        private static NotifyIcon _trayIcon;

        public static void ShowBreakWellnessAlert(int breakMinutes)
        {
            string title = string.Format("POMODORO Break ({0} min)", breakMinutes);
            string body = "Break time! Please drink water and do light stretching before the next cycle.";
            ShowWindowsNotification(title, body);
        }

        public static void ShowWindowsNotification(string title, string message)
        {
            try
            {
                if (_trayIcon == null)
                {
                    _trayIcon = new NotifyIcon();
                    _trayIcon.Text = "POMODORO PPMS";
                    _trayIcon.Visible = true;
                }

                _trayIcon.Icon = CompanyLogoHelper.GetApplicationOrCompanyIcon();
                _trayIcon.BalloonTipIcon = ToolTipIcon.Info;
                _trayIcon.BalloonTipTitle = title;
                _trayIcon.BalloonTipText = message;
                _trayIcon.ShowBalloonTip(7000);
            }
            catch { }
        }

        public static void Cleanup()
        {
            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                catch { }
                _trayIcon = null;
            }
        }
    }
}
