// LiteReader - 轻量 PDF 阅读器
// 诊断日志：仅当环境变量 LITEREADER_DIAG=1 时写文件，供自动化 UI 验证使用（正常运行零开销）。
using System;
using System.IO;
using System.Text;

namespace LiteReader.App
{
    internal static class Diag
    {
        private static readonly object Gate = new object();
        private static readonly bool Active = string.Equals(
            Environment.GetEnvironmentVariable("LITEREADER_DIAG"), "1", StringComparison.Ordinal);
        private static readonly string LogPath;
        private static readonly DateTime Start = DateTime.Now;

        static Diag()
        {
            if (!Active) return;
            try
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".cache");
                Directory.CreateDirectory(dir);
                LogPath = Path.Combine(dir, "diag.log");
                File.WriteAllText(LogPath,
                    "# LiteReader diag " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch (Exception) { LogPath = null; }
        }

        public static bool Enabled { get { return LogPath != null; } }

        public static void Log(string message)
        {
            if (LogPath == null) return;
            try
            {
                lock (Gate)
                {
                    File.AppendAllText(LogPath,
                        ((long)(DateTime.Now - Start).TotalMilliseconds).ToString().PadLeft(6) + "ms " + message + Environment.NewLine,
                        new UTF8Encoding(false));
                }
            }
            catch (Exception) { }
        }
    }
}
