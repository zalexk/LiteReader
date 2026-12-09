using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LiteReader.App
{
    /// <summary>Win11 圆角 / 深色标题栏等 DWM 外观小工具（失败静默）。</summary>
    internal static class WindowFx
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;
        private const int DWMWCP_DONOTROUND = 1;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private static bool _unsupported;

        public static void ApplyRoundedCorners(Form form, bool rounded)
        {
            if (form == null || _unsupported) return;
            try
            {
                int value = rounded ? DWMWCP_ROUND : DWMWCP_DONOTROUND;
                int hr = DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int));
                // 失败多半是窗口还没建好或系统版本不支持；不要一次失败就永久放弃，下次再试。
                if (hr != 0) Diag.Log("rounded corners: hr=" + hr);
            }
            catch (EntryPointNotFoundException)
            {
                _unsupported = true;   // 系统根本没有这个 API
            }
            catch (DllNotFoundException)
            {
                _unsupported = true;
            }
            catch (Exception)
            {
                // 其它异常按瞬时失败处理，留给下次调用重试
            }
        }

        /// <summary>让系统标题栏跟随深色/浅色主题（无边框模式下不可见，但切换回系统边框时生效）。</summary>
        public static void ApplyDarkTitleBar(IntPtr hwnd, bool dark)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int value = dark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
                {
                    // 旧版 Windows 10 用的是 19 号属性
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref value, sizeof(int));
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
