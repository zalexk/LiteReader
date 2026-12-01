using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using LiteReader.App;

namespace LiteReader
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string documentPath = null;
            string themeOverride = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--dark", StringComparison.OrdinalIgnoreCase)) { themeOverride = "dark"; continue; }
                if (string.Equals(args[i], "--light", StringComparison.OrdinalIgnoreCase)) { themeOverride = "light"; continue; }
                if (string.IsNullOrEmpty(args[i]) || args[i].StartsWith("-")) continue;
                if (documentPath == null && File.Exists(args[i])) documentPath = Path.GetFullPath(args[i]);
            }

            Diag.Log("start theme=" + (themeOverride == null ? "(saved)" : themeOverride) +
                     " doc=" + (documentPath == null ? "(none)" : documentPath));

            string instanceId = "LiteReader.SingleInstance";
            string overrideId = Environment.GetEnvironmentVariable("LITEREADER_INSTANCE");
            if (!string.IsNullOrEmpty(overrideId)) instanceId = overrideId;   // 测试用：可并行实例
            Mutex mutex = SingleInstance.Acquire(instanceId);
            if (mutex == null)
            {
                SingleInstance.NotifyExisting(documentPath);
                return;
            }

            string error;
            if (!ResourceDll.EnsureLoaded(out error))
            {
                MessageBox.Show(error, "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Error);
                try { mutex.Dispose(); }
                catch (Exception) { }
                return;
            }

            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                ShowFatal(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ShowFatal(e.ExceptionObject as Exception);
            };

            try
            {
                using (MainForm form = new MainForm(documentPath, themeOverride))
                {
                    Application.Run(form);
                }
            }
            finally
            {
                try
                {
                    mutex.ReleaseMutex();
                }
                catch (Exception)
                {
                }
                mutex.Dispose();
            }
        }

        private static void ShowFatal(Exception ex)
        {
            try
            {
                MessageBox.Show("LiteReader 遇到未处理的错误：\r\n\r\n" + (ex == null ? "未知错误" : ex.ToString()),
                    "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
            }
        }
    }
}
