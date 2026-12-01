using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LiteReader.Input
{
    /// <summary>
    /// 全局按键：低级键盘钩子（劫持上下方向键）+ RegisterHotKey（Ctrl+Q）。
    /// 事件统一在 UI 线程上触发。钩子始终安装，是否生效由 ArrowsActive 门控。
    /// </summary>
    internal sealed class GlobalKeys : IDisposable
    {
        public const int HotkeyId = 0x4C52;

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_HOTKEY = 0x0312;

        private const int VK_UP = 0x26;
        private const int VK_DOWN = 0x28;
        private const int VK_Q = 0x51;

        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;
        private const uint LLKHF_INJECTED = 0x10;

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookExW(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly Control _owner;
        private readonly LowLevelKeyboardProc _proc;   // 必须持有委托引用，否则被 GC 后钩子回调会崩溃
        private IntPtr _hook;
        private bool _hotkeyRegistered;
        private volatile bool _arrowsActive;
        private bool _disposed;
        private int _seenArrows;
        private int _installError;

        /// <summary>诊断输出（由 MainForm 挂到 Diag.Log）；为空时不输出。</summary>
        public Action<string> Trace;

        public event EventHandler ArrowUp;
        public event EventHandler ArrowDown;
        public event EventHandler ScreenshotHotkey;

        public GlobalKeys(Control owner)
        {
            _owner = owner;
            _proc = HookProc;
            try
            {
                _hook = SetWindowsHookExW(WH_KEYBOARD_LL, _proc, GetModuleHandleW(null), 0);
                if (_hook == IntPtr.Zero)
                {
                    _installError = Marshal.GetLastWin32Error();
                }
            }
            catch (Exception)
            {
                _hook = IntPtr.Zero;
            }
            TraceEvent(_hook == IntPtr.Zero
                ? "hook install FAILED err=" + _installError
                : "hook installed");
        }

        /// <summary>钩子安装失败的 Win32 错误码（0 = 成功或未记录）。</summary>
        public int InstallError
        {
            get { return _installError; }
        }

        private void TraceEvent(string text)
        {
            Action<string> trace = Trace;
            if (trace != null)
            {
                try { trace(text); }
                catch (Exception) { }
            }
        }

        /// <summary>钩子是否安装成功（失败时全局方向键功能自动退化为仅窗口内）。</summary>
        public bool HookInstalled
        {
            get { return _hook != IntPtr.Zero; }
        }

        /// <summary>是否劫持上下方向键（由 MainForm 根据"全局"开关 + 窗口是否可见维护）。</summary>
        public bool ArrowsActive
        {
            get { return _arrowsActive; }
            set { _arrowsActive = value; }
        }

        public bool ScreenshotHotkeyRegistered
        {
            get { return _hotkeyRegistered; }
        }

        /// <summary>启用/禁用 Ctrl+Q 全局热键；返回注册是否成功。</summary>
        public bool SetScreenshotHotkey(bool enable)
        {
            if (_disposed) return false;
            if (!_owner.IsHandleCreated) return false;
            IntPtr handle = _owner.Handle;
            if (enable)
            {
                if (_hotkeyRegistered) return true;
                _hotkeyRegistered = RegisterHotKey(handle, HotkeyId, MOD_CONTROL | MOD_NOREPEAT, VK_Q);
                return _hotkeyRegistered;
            }
            if (_hotkeyRegistered)
            {
                UnregisterHotKey(handle, HotkeyId);
                _hotkeyRegistered = false;
            }
            return true;
        }

        /// <summary>MainForm.WndProc 调用：处理 WM_HOTKEY。</summary>
        public bool TryHandleMessage(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                EventHandler h = ScreenshotHotkey;
                if (h != null) h(this, EventArgs.Empty);
                return true;
            }
            return false;
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _arrowsActive)
            {
                int msg = wParam.ToInt32();
                bool isDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                bool isUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;
                if (isDown || isUp)
                {
                    KBDLLHOOKSTRUCT info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    if ((info.vkCode == VK_UP || info.vkCode == VK_DOWN))
                    {
                        _seenArrows++;
                        if (_seenArrows <= 6 || (_seenArrows % 40) == 0)
                        {
                            TraceEvent("hook saw vk=" + info.vkCode + " flags=0x" + info.flags.ToString("x")
                                + " down=" + (isDown ? 1 : 0) + " injected=" + ((info.flags & LLKHF_INJECTED) != 0 ? 1 : 0)
                                + " count=" + _seenArrows);
                        }
                    }
                    if ((info.flags & LLKHF_INJECTED) == 0 && (info.vkCode == VK_UP || info.vkCode == VK_DOWN))
                    {
                        if (isDown) PostArrow(info.vkCode == VK_UP);
                        return (IntPtr)1;   // 吞掉按键：不再传给当前前台窗口
                    }
                }
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private void PostArrow(bool isUp)
        {
            if (_owner.IsDisposed || !_owner.IsHandleCreated) return;
            try
            {
                _owner.BeginInvoke(new Action(delegate
                {
                    EventHandler h = isUp ? ArrowUp : ArrowDown;
                    if (h != null) h(this, EventArgs.Empty);
                }));
            }
            catch (Exception)
            {
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _arrowsActive = false;
            try
            {
                if (_hotkeyRegistered && _owner.IsHandleCreated) UnregisterHotKey(_owner.Handle, HotkeyId);
            }
            catch (Exception)
            {
            }
            _hotkeyRegistered = false;
            try
            {
                if (_hook != IntPtr.Zero) UnhookWindowsHookEx(_hook);
            }
            catch (Exception)
            {
            }
            _hook = IntPtr.Zero;
        }
    }
}
