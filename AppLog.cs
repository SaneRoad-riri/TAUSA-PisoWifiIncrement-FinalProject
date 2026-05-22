using System;
using System.IO;
using System.Text;

namespace PisoWifiIncrement
{
    internal static class AppLog
    {
        private static readonly object _lock = new();

        private static string LogDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PisoWifiIncrement", "logs");

        public static string LogFilePath => Path.Combine(LogDirectory, "app.log");

        public static void Info(string message) => Write("INFO", message, null);
        public static void Warn(string message) => Write("WARN", message, null);
        public static void Error(Exception ex, string message) => Write("ERROR", message, ex);

        private static void Write(string level, string message, Exception? ex)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);

                var sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                sb.Append(" [").Append(level).Append("] ");
                sb.Append(message);
                if (ex != null)
                {
                    sb.AppendLine();
                    sb.Append(ex);
                }
                sb.AppendLine();

                lock (_lock)
                {
                    File.AppendAllText(LogFilePath, sb.ToString());
                }
            }
            catch
            {
                // Last resort: never crash the app due to logging.
            }
        }
    }
}

