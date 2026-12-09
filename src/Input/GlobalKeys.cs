using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LiteReader.Input
{
    /// <summary>
    /// 全局热键：目前只有 Ctrl+Q（截取页面区域）。
    /// 使用 RegisterHotKey 实现，不安装键盘钩子——全局方向键翻页已移除，
    /// 避免常驻低级钩子被安全软件当成键盘记录器，也避免和用户其他程序抢按键。
    /// 事件在 UI 线程触发。
    /// </summary>
    internal sealed class GlobalKeys : IDisposable
    {
        public const int HotkeyId = 0x4C52;

        private const int WM_HOTKEY = 0x0312;
        private const int VK_Q = 0x51;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly Control _owner;
        private bool _hotkeyRegistered;
        private bool _disposed;

        /// <summary>诊断输出（由 MainForm 挂到 Diag.Log）；为空时不输出。</summary>
        public Action<string> Trace;

        public event EventHandler ScreenshotHotkey;

        private IntPtr _hotkeyHandle = IntPtr.Zero;

        public GlobalKeys(Control owner)
        {
            _owner = owner;
        }

        /// <summary>Ctrl+Q 全局热键当前是否注册成功。</summary>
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
                // 窗口句柄可能被重建（主题/边框切换），旧句柄上的注册已经失效，
                // 必须换到新句柄重新注册，不能只看 _hotkeyRegistered。
                if (_hotkeyRegistered && _hotkeyHandle == handle) return true;
                if (_hotkeyRegistered)
                {
                    UnregisterHotKey(_hotkeyHandle, HotkeyId);
                    _hotkeyRegistered = false;
                    _hotkeyHandle = IntPtr.Zero;
                }
                _hotkeyRegistered = RegisterHotKey(handle, HotkeyId, MOD_CONTROL | MOD_NOREPEAT, VK_Q);
                if (_hotkeyRegistered) _hotkeyHandle = handle;
                TraceEvent(_hotkeyRegistered ? "screenshot hotkey registered" : "screenshot hotkey FAILED");
                return _hotkeyRegistered;
            }
            if (_hotkeyRegistered)
            {
                UnregisterHotKey(_hotkeyHandle == IntPtr.Zero ? handle : _hotkeyHandle, HotkeyId);
                _hotkeyRegistered = false;
                _hotkeyHandle = IntPtr.Zero;
                TraceEvent("screenshot hotkey unregistered");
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

        private void TraceEvent(string text)
        {
            if (Trace != null) Trace(text);
        }

        public void Dispose()
        {
            if (_disposed) return;
            if (_hotkeyRegistered)
            {
                // 句柄已记录时直接用记录值；否则退回 owner 句柄（此时不再强制创建句柄）。
                IntPtr handle = _hotkeyHandle;
                if (handle == IntPtr.Zero && _owner.IsHandleCreated) handle = _owner.Handle;
                if (handle != IntPtr.Zero) UnregisterHotKey(handle, HotkeyId);
                _hotkeyRegistered = false;
                _hotkeyHandle = IntPtr.Zero;
            }
            _disposed = true;
        }
    }
}
