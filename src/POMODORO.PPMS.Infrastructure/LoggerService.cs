using System;
using System.IO;

namespace POMODORO.PPMS.Infrastructure
{
    public class LoggerService : ILoggerService
    {
        private static readonly string _logPath = Path.Combine(
            Path.GetDirectoryName(AppContext.BaseDirectory) ?? "",
            "logs",
            "pomodoropms.log");

        static LoggerService()
        {
            try
            {
                var dir = Path.GetDirectoryName(_logPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
            }
            catch { }
        }

        public void Debug(string message)
        {
            WriteLog("DEBUG", message);
        }

        public void Info(string message)
        {
            WriteLog("INFO", message);
        }

        public void Warn(string message)
        {
            WriteLog("WARN", message);
        }

        public void Error(string message)
        {
            WriteLog("ERROR", message);
        }

        public void Error(Exception exception, string message)
        {
            WriteLog("ERROR", message + " | " + exception);
        }

        public void Fatal(string message)
        {
            WriteLog("FATAL", message);
        }

        public void Fatal(Exception exception, string message)
        {
            WriteLog("FATAL", message + " | " + exception);
        }

        private static void WriteLog(string level, string message)
        {
            try
            {
                var line = string.Format("{0} | {1} | {2}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), level, message);
                File.AppendAllText(_logPath, line + Environment.NewLine);
            }
            catch { }
        }
    }

    public interface ILoggerService
    {
        void Debug(string message);
        void Info(string message);
        void Warn(string message);
        void Error(string message);
        void Error(Exception exception, string message);
        void Fatal(string message);
        void Fatal(Exception exception, string message);
    }
}
