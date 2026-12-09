using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace LiteReader.App
{
    /// <summary>
    /// 单实例：命名互斥体保证只跑一个；第二个实例通过 WM_COPYDATA 把待打开的文件路径
    /// 发给第一个实例，并把它的窗口带到前台。这样全局键盘钩子/热键不会被多个实例重复安装。
    /// </summary>
    internal static class SingleInstance
    {
        public const int WM_COPYDATA = 0x004A;
        private const int SW_RESTORE = 9;

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, ref COPYDATASTRUCT lParam);

        private const uint GW_OWNER = 4;

        /// <summary>尝试获取单实例锁。返回 null 表示已有实例在运行。</summary>
        public static Mutex Acquire(string appId)
        {
            bool createdNew;
            Mutex mutex = new Mutex(true, "Local\\" + appId, out createdNew);
            if (!createdNew)
            {
                mutex.Dispose();
                return null;
            }
            return mutex;
        }

        /// <summary>把请求转交给已运行的实例。</summary>
        public static bool NotifyExisting(string filePath)
        {
            IntPtr target = FindExistingWindow();
            if (target == IntPtr.Zero) return false;
            ShowWindow(target, SW_RESTORE);
            SetForegroundWindow(target);
            if (!string.IsNullOrEmpty(filePath))
            {
                byte[] bytes = Encoding.Unicode.GetBytes(filePath);
                IntPtr buffer = Marshal.AllocHGlobal(bytes.Length + 2);
                try
                {
                    Marshal.Copy(bytes, 0, buffer, bytes.Length);
                    Marshal.WriteInt16(buffer, bytes.Length, 0);
                    COPYDATASTRUCT data = new COPYDATASTRUCT();
                    data.dwData = new IntPtr(1);
                    data.cbData = bytes.Length + 2;
                    data.lpData = buffer;
                    IntPtr handled = SendMessageW(target, WM_COPYDATA, IntPtr.Zero, ref data);
                    if (handled == IntPtr.Zero)
                    {
                        // 接收方没接受（窗口刚销毁或处理出错）：调用方需要知道文件没送出去。
                        Diag.Log("notify: WM_COPYDATA not handled by " + target.ToString());
                        return false;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            return true;
        }

        private static IntPtr FindExistingWindow()
        {
            IntPtr found = IntPtr.Zero;
            using (Process current = Process.GetCurrentProcess())
            {
                int currentId = current.Id;
                string currentName = current.ProcessName;
                EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
                {
                    try
                    {
                        if (!IsWindowVisible(hWnd)) return true;
                        if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero) return true;   // 跳过子窗口
                        if (GetWindowTextLengthW(hWnd) == 0) return true;
                        uint pid;
                        GetWindowThreadProcessId(hWnd, out pid);
                        if (pid == 0 || pid == (uint)currentId) return true;
                        string name;
                        using (Process p = Process.GetProcessById((int)pid))
                        {
                            name = p.ProcessName;
                        }
                        if (string.Equals(name, currentName, StringComparison.OrdinalIgnoreCase))
                        {
                            found = hWnd;
                            return false;
                        }
                    }
                    catch (Exception)
                    {
                        // 无权访问的进程直接跳过
                    }
                    return true;
                }, IntPtr.Zero);
            }
            return found;
        }
    }
}
