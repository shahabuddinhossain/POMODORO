using System;
using System.Runtime.InteropServices;

namespace POMODORO.PPMS.Infrastructure
{
    /// <summary>
    /// Detects user keyboard/mouse inactivity via Windows GetLastInputInfo (Windows 7 SP1+).
    /// </summary>
    public static class UserActivityMonitor
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public static int GetIdleSeconds()
        {
            try
            {
                var info = new LASTINPUTINFO();
                info.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (!GetLastInputInfo(ref info))
                    return 0;

                uint currentTicks = (uint)Environment.TickCount;
                uint elapsedMs = unchecked(currentTicks - info.dwTime);
                return (int)(elapsedMs / 1000U);
            }
            catch
            {
                return 0;
            }
        }
    }
}
