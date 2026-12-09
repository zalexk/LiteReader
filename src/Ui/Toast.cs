using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using LiteReader.App;

namespace LiteReader.Ui
{
    /// <summary>无焦点的小提示条，1.8 秒后自动消失（截图结果、错误提示等）。</summary>
    internal sealed class Toast : Form
    {
        private static Toast _current;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private readonly Timer _timer;
        private readonly string _text;
        private Font _baseFont;

        private Toast(string text, Point anchor)
        {
            _text = text;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(26, 26, 28);
            ForeColor = Color.White;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            _baseFont = UiFont.Create(9f, FontStyle.Regular);
            Font = _baseFont;

            Size sz = TextRenderer.MeasureText(text, Font);
            // 超长路径/错误信息不能把提示条撑到屏幕外：限制宽度，绘制时用省略号收尾。
            int maxWidth = Math.Max(DpiUtil.Px(220), Screen.FromPoint(anchor).WorkingArea.Width / 3);
            Size = new Size(Math.Min(sz.Width + DpiUtil.Px(30), maxWidth), sz.Height + DpiUtil.Px(20));
            Location = new Point(Math.Max(0, anchor.X - Width / 2), Math.Max(0, anchor.Y - Height));

            _timer = new Timer();
            _timer.Interval = 1800;
            _timer.Tick += delegate
            {
                _timer.Stop();
                Close();
            };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;   // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080;   // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            using (Pen p = new Pen(Color.FromArgb(58, 58, 62)))
            {
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            }
            TextRenderer.DrawText(e.Graphics, _text, Font, ClientRectangle, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            if (disposing && _baseFont != null)
            {
                _baseFont.Dispose();
                _baseFont = null;
            }
            base.Dispose(disposing);
        }

        /// <summary>在 owner 窗口底部中央弹出一条提示。</summary>
        public static void ShowTip(Form owner, string text)
        {
            try
            {
                if (_current != null && !_current.IsDisposed)
                {
                    _current._timer.Stop();
                    _current.Close();
                }
                Point anchor = new Point(owner.Left + owner.Width / 2, owner.Top + owner.Height - DpiUtil.Px(56));
                Toast toast = new Toast(text, anchor);
                _current = toast;
                toast.FormClosed += delegate
                {
                    if (_current == toast) _current = null;
                };
                // 不要用 Show(owner)：带 owner 显示时 WinForms 仍可能把焦点切到提示条，
                // 导致用户紧接着按 Ctrl+C 时按键落到提示条而不是主窗口。
                bool ownerHadFocus = owner != null && owner.ContainsFocus;
                IntPtr previous = GetForegroundWindow();
                toast.Show();
                // 即使有 WS_EX_NOACTIVATE，WinForms 的 Show 仍可能把提示条设成前台窗口；
                // 只要发现前台被提示条抢走，就把前台还给刚才的窗口，保证 Ctrl+C 等快捷键继续可用。
                // 如果提示条是在别的程序前台时弹出的（例如全局截图），也不会把阅读器强行拉到前台。
                if (GetForegroundWindow() == toast.Handle)
                {
                    IntPtr target = previous != IntPtr.Zero
                        ? previous
                        : (owner != null && !owner.IsDisposed ? owner.Handle : IntPtr.Zero);
                    if (target != IntPtr.Zero) SetForegroundWindow(target);
                }
                // WS_EX_NOACTIVATE 有时只是把前台留在主窗口，键盘焦点却被提示条拿走；
                // 此时 GetForegroundWindow 仍是主窗口，上面的判断不会触发，需要显式还焦点。
                if (ownerHadFocus && owner != null && !owner.IsDisposed && !owner.ContainsFocus)
                {
                    if (GetForegroundWindow() != owner.Handle) SetForegroundWindow(owner.Handle);
                    owner.Focus();
                }
            }
            catch (Exception)
            {
                // 提示失败不影响主流程
            }
        }
    }
}
