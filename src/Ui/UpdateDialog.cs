using System;
using System.Drawing;
using System.Windows.Forms;
using LiteReader.App;

namespace LiteReader.Ui
{
    /// <summary>发现新版本时的主题化提示框；主按钮跳到 GitHub Release 页面。</summary>
    internal sealed class UpdateDialog : Form
    {
        private readonly Color _accentColor;
        private readonly Color _textColor;
        private readonly Color _dimColor;
        private readonly string _latestTag;
        private readonly string _currentTag;
        private readonly bool _atExit;
        private readonly Font _titleFont;
        private readonly Font _versionFont;
        private readonly Font _bodyFont;
        private Font _baseFont;

        public UpdateDialog(string latestTag, string currentTag,
            Color backColor, Color textColor, Color dimColor, Color accentColor)
            : this(latestTag, currentTag, false, backColor, textColor, dimColor, accentColor)
        {
        }

        /// <summary>atExit 为 true 时用于“关闭窗口前”的提示：两个按钮都会结束程序。</summary>
        public UpdateDialog(string latestTag, string currentTag, bool atExit,
            Color backColor, Color textColor, Color dimColor, Color accentColor)
        {
            _latestTag = latestTag ?? "";
            _currentTag = currentTag ?? "";
            _atExit = atExit;
            _textColor = textColor;
            _dimColor = dimColor;
            _accentColor = accentColor;

            Text = UiStrings.S(UiString.UpdateAvailableTitle);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            BackColor = backColor;
            ForeColor = textColor;
            _baseFont = UiFont.Create(9.5f, FontStyle.Regular);
            Font = _baseFont;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            _titleFont = UiFont.Create(15.5f, FontStyle.Bold);
            _versionFont = UiFont.Create(10.5f, FontStyle.Bold);
            _bodyFont = UiFont.Create(9.5f, FontStyle.Regular);

            // 按正文实际行数决定高度，避免中文两行、英文三行时留下大片空白。
            int pad = DpiUtil.Px(24);
            int buttonHeight = DpiUtil.Px(32);
            string bodyText = UiStrings.S(atExit ? UiString.UpdateExitBody : UiString.UpdateAvailableBody);
            Size bodySize = TextRenderer.MeasureText(bodyText, _bodyFont,
                new Size(DpiUtil.Px(480) - pad * 2, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int bodyHeight = Math.Max(DpiUtil.Px(32), bodySize.Height + DpiUtil.Px(2));
            int height = pad + _titleFont.Height + DpiUtil.Px(6) + _versionFont.Height +
                DpiUtil.Px(12) + DpiUtil.Px(14) + bodyHeight + DpiUtil.Px(18) + buttonHeight + pad;
            ClientSize = new Size(DpiUtil.Px(480), height);

            int buttonTop = ClientSize.Height - pad - buttonHeight;

            Button openButton = new Button();
            openButton.Text = UiStrings.S(atExit ? UiString.UpdateExitOpen : UiString.UpdateOpenPage);
            openButton.DialogResult = DialogResult.OK;
            openButton.FlatStyle = FlatStyle.System;
            openButton.UseVisualStyleBackColor = true;
            openButton.Height = buttonHeight;
            openButton.Width = DpiUtil.Px(atExit ? 156 : 124);
            openButton.Left = ClientSize.Width - pad - openButton.Width;
            openButton.Top = buttonTop;
            Controls.Add(openButton);

            Button laterButton = new Button();
            laterButton.Text = UiStrings.S(atExit ? UiString.UpdateExitSkip : UiString.UpdateLater);
            laterButton.DialogResult = DialogResult.Cancel;
            laterButton.FlatStyle = FlatStyle.System;
            laterButton.UseVisualStyleBackColor = true;
            laterButton.Height = buttonHeight;
            laterButton.Width = DpiUtil.Px(atExit ? 124 : 80);
            laterButton.Left = openButton.Left - DpiUtil.Px(8) - laterButton.Width;
            laterButton.Top = buttonTop;
            Controls.Add(laterButton);

            AcceptButton = openButton;
            CancelButton = laterButton;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int pad = DpiUtil.Px(24);
            int width = ClientSize.Width - pad * 2;
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            int y = pad;

            TextRenderer.DrawText(g, UiStrings.S(UiString.UpdateAvailableTitle), _titleFont,
                new Rectangle(pad, y, width, _titleFont.Height + DpiUtil.Px(4)),
                _textColor, flags | TextFormatFlags.SingleLine);
            y += _titleFont.Height + DpiUtil.Px(6);

            string versionText = UiStrings.F(UiString.UpdateAvailableVersion, _latestTag, _currentTag);
            TextRenderer.DrawText(g, versionText, _versionFont,
                new Rectangle(pad, y, width, _versionFont.Height + DpiUtil.Px(4)),
                _accentColor, flags | TextFormatFlags.SingleLine);
            y += _versionFont.Height + DpiUtil.Px(12);

            using (Pen pen = new Pen(Color.FromArgb(48, _dimColor)))
            {
                g.DrawLine(pen, pad, y, ClientSize.Width - pad, y);
            }
            y += DpiUtil.Px(14);

            int bodyHeight = ClientSize.Height - y - DpiUtil.Px(24) - DpiUtil.Px(32) - DpiUtil.Px(18);
            TextRenderer.DrawText(g, UiStrings.S(_atExit ? UiString.UpdateExitBody : UiString.UpdateAvailableBody),
                _bodyFont, new Rectangle(pad, y, width, Math.Max(DpiUtil.Px(20), bodyHeight)), _dimColor,
                flags | TextFormatFlags.WordBreak | TextFormatFlags.Top);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _versionFont.Dispose();
                _bodyFont.Dispose();
                if (_baseFont != null)
                {
                    _baseFont.Dispose();
                    _baseFont = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
