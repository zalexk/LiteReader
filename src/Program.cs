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

            // 先按配置/系统语言定下界面语言：后面 ResourceDll 的启动错误、异常兜底对话框都要用它
            Settings startupSettings = Settings.Load();
            UiStrings.SetLanguage(UiLanguageUtil.Resolve(startupSettings.Language));

            Diag.Log("start theme=" + (themeOverride == null ? "(saved)" : themeOverride) +
                     " doc=" + (documentPath == null ? "(none)" : documentPath));

            string instanceId = "LiteReader.SingleInstance";
            string overrideId = Environment.GetEnvironmentVariable("LITEREADER_INSTANCE");
            if (!string.IsNullOrEmpty(overrideId)) instanceId = overrideId;   // 测试用：可并行实例
            Mutex mutex = SingleInstance.Acquire(instanceId);
            if (mutex == null)
            {
                // 已有实例在运行：把文件转交给它。它的窗口可能还没建好，短暂重试后再放弃，
                // 避免“双击 PDF 没反应”这种文件被静默丢弃的情况。
                bool forwarded = SingleInstance.NotifyExisting(documentPath);
                for (int attempt = 0; !forwarded && attempt < 20; attempt++)
                {
                    Thread.Sleep(150);
                    forwarded = SingleInstance.NotifyExisting(documentPath);
                }
                if (!forwarded)
                {
                    Diag.Log("notify existing instance failed: " +
                             (documentPath == null ? "(none)" : documentPath));
                }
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
                MessageBox.Show(UiStrings.S(UiString.FatalHeader) +
                        (ex == null ? UiStrings.S(UiString.UnknownError) : ex.ToString()),
                    "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
            }
        }
    }
}
