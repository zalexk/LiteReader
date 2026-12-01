using System;
using System.Drawing;
using System.Windows.Forms;

namespace LiteReader.Ui
{
    /// <summary>无焦点的小提示条，1.8 秒后自动消失（截图结果、错误提示等）。</summary>
    internal sealed class Toast : Form
    {
        private static Toast _current;

        private readonly Timer _timer;
        private readonly string _text;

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
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

            Size sz = TextRenderer.MeasureText(text, Font);
            Size = new Size(sz.Width + 30, sz.Height + 20);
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
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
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
                Point anchor = new Point(owner.Left + owner.Width / 2, owner.Top + owner.Height - 56);
                Toast toast = new Toast(text, anchor);
                _current = toast;
                toast.FormClosed += delegate
                {
                    if (_current == toast) _current = null;
                };
                toast.Show(owner);
            }
            catch (Exception)
            {
                // 提示失败不影响主流程
            }
        }
    }
}
