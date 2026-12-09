using System;
using System.Drawing;
using System.Windows.Forms;
using LiteReader.App;

namespace LiteReader.Ui
{
    /// <summary>
    /// 关于对话框：两栏对齐排版（左栏快捷键右对齐，右栏说明左对齐），
    /// 用 TextRenderer 实测宽度排版，避免比例字体 + 中文宽度导致错位。
    /// 文案按当前界面语言在构造时取一次，语言切换后重新打开即可。
    /// </summary>
    internal sealed class AboutDialog : Form
    {
        private sealed class Row
        {
            public string Key;
            public string Desc;
            public Row(string key, string desc)
            {
                Key = key;
                Desc = desc;
            }
        }

        private static readonly string AppTitle =
            "LiteReader " + typeof(AboutDialog).Assembly.GetName().Version.ToString(2);

        private readonly string[] _intro;
        private readonly string _sectionTitle;
        private readonly string _footer;
        private readonly Row[] _rows;

        private readonly Color _backColor;
        private readonly Color _textColor;
        private readonly Color _dimColor;
        private readonly Color _accentColor;

        private Font _titleFont;
        private Font _bodyFont;
        private Font _sectionFont;
        private Font _smallFont;

        private const TextFormatFlags Fmt = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        private int _pad;
        private int _gap;
        private int _colRight;
        private int _descX;
        private int _yTitle;
        private int _yIntro;
        private int _ySection;
        private int _yRows;
        private int _yFooter;
        private int _ySeparator;
        private int _buttonHeight;

        public AboutDialog(bool dark, Color backColor, Color textColor, Color dimColor, Color accentColor)
        {
            _backColor = backColor;
            _textColor = textColor;
            _dimColor = dimColor;
            _accentColor = accentColor;

            _intro = new string[]
            {
                UiStrings.S(UiString.AboutIntro1),
                UiStrings.S(UiString.AboutIntro2),
                UiStrings.S(UiString.AboutIntro3)
            };
            _sectionTitle = UiStrings.S(UiString.AboutSection);
            _footer = UiStrings.S(UiString.AboutFooter);
            _rows = new Row[]
            {
                new Row(UiStrings.S(UiString.AboutKeyRightClick), UiStrings.S(UiString.AboutDescMenu)),
                new Row(UiStrings.S(UiString.AboutKeyOpen), UiStrings.S(UiString.OpenPdf)),
                new Row(UiStrings.S(UiString.AboutKeyMode), UiStrings.S(UiString.AboutDescToggleMode)),
                new Row(UiStrings.S(UiString.AboutKeyPaging), UiStrings.S(UiString.AboutDescPaging)),
                new Row(UiStrings.S(UiString.AboutKeyScreenshot), UiStrings.S(UiString.AboutDescScreenshot)),
                new Row(UiStrings.S(UiString.AboutKeyDoubleClick), UiStrings.S(UiString.AboutDescSelectWord)),
                new Row(UiStrings.S(UiString.AboutKeyCtrlWheel), UiStrings.S(UiString.Zoom)),
                new Row(UiStrings.S(UiString.AboutKeyFullscreen), UiStrings.S(UiString.Fullscreen)),
                new Row(UiStrings.S(UiString.AboutKeyEscape), UiStrings.S(UiString.ExitFullscreen)),
                new Row(UiStrings.S(UiString.AboutKeyTopStrip), UiStrings.S(UiString.AboutDescDragWindow))
            };

            Text = UiStrings.S(UiString.AboutTitle);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = _backColor;
            ForeColor = _textColor;
            DoubleBuffered = true;

            CreateFonts();
            MeasureLayout();
            CreateOkButton();
        }

        private void CreateFonts()
        {
            _titleFont = UiFont.Create(15.5f, FontStyle.Bold);
            _bodyFont = UiFont.Create(9.5f, FontStyle.Regular);
            _sectionFont = UiFont.Create(9f, FontStyle.Bold);
            _smallFont = UiFont.Create(8.75f, FontStyle.Regular);
        }

        private int Measure(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), Fmt).Width;
        }

        private void MeasureLayout()
        {
            _pad = App.DpiUtil.Px(24);
            _gap = App.DpiUtil.Px(26);

            int colWidth = 0;
            for (int i = 0; i < _rows.Length; i++)
            {
                int w = Measure(_rows[i].Key, _bodyFont);
                if (w > colWidth) colWidth = w;
            }
            int descWidth = 0;
            for (int i = 0; i < _rows.Length; i++)
            {
                int w = Measure(_rows[i].Desc, _bodyFont);
                if (w > descWidth) descWidth = w;
            }
            int introWidth = 0;
            for (int i = 0; i < _intro.Length; i++)
            {
                int w = Measure(_intro[i], _bodyFont);
                if (w > introWidth) introWidth = w;
            }

            int titleWidth = Measure(AppTitle, _titleFont);
            int footerWidth = Measure(_footer, _smallFont);
            int rowBlockWidth = colWidth + _gap + descWidth;
            int contentWidth = Math.Max(Math.Max(titleWidth, introWidth), Math.Max(rowBlockWidth, footerWidth));
            contentWidth = Math.Max(contentWidth, App.DpiUtil.Px(360));

            int rowHeight = _bodyFont.Height + App.DpiUtil.Px(9);
            _colRight = _pad + colWidth;
            _descX = _colRight + _gap;

            int y = _pad;
            _yTitle = y;
            y += _titleFont.Height + App.DpiUtil.Px(12);

            _yIntro = y;
            y += _intro.Length * (_bodyFont.Height + App.DpiUtil.Px(2));

            y += App.DpiUtil.Px(18);
            _ySection = y;
            y += _sectionFont.Height + App.DpiUtil.Px(10);

            _yRows = y;
            y += _rows.Length * rowHeight;

            y += App.DpiUtil.Px(16);
            _yFooter = y;
            y += _smallFont.Height;

            _buttonHeight = App.DpiUtil.Px(32);
            y += App.DpiUtil.Px(14);
            _ySeparator = y;
            y += App.DpiUtil.Px(12) + _buttonHeight + _pad;

            int clientWidth = contentWidth + _pad * 2;
            ClientSize = new Size(clientWidth, y);
        }

        private void CreateOkButton()
        {
            Button ok = new Button();
            ok.Text = UiStrings.S(UiString.Ok);
            ok.FlatStyle = FlatStyle.System;
            ok.UseVisualStyleBackColor = true;
            ok.SetBounds(ClientSize.Width - _pad - App.DpiUtil.Px(96), ClientSize.Height - _pad - _buttonHeight, App.DpiUtil.Px(96), _buttonHeight);
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
            ok.DialogResult = DialogResult.OK;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(_backColor);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            TextRenderer.DrawText(g, AppTitle, _titleFont, new Point(_pad, _yTitle), _textColor, Fmt);

            int y = _yIntro;
            for (int i = 0; i < _intro.Length; i++)
            {
                TextRenderer.DrawText(g, _intro[i], _bodyFont, new Point(_pad, y), i == 0 ? _textColor : _dimColor, Fmt);
                y += _bodyFont.Height + App.DpiUtil.Px(2);
            }

            TextRenderer.DrawText(g, _sectionTitle, _sectionFont, new Point(_pad, _ySection), _dimColor, Fmt);

            int rowHeight = _bodyFont.Height + App.DpiUtil.Px(9);
            for (int i = 0; i < _rows.Length; i++)
            {
                int rowY = _yRows + i * rowHeight;
                int keyWidth = Measure(_rows[i].Key, _bodyFont);
                TextRenderer.DrawText(g, _rows[i].Key, _bodyFont, new Point(_colRight - keyWidth, rowY), _accentColor, Fmt);
                TextRenderer.DrawText(g, _rows[i].Desc, _bodyFont, new Point(_descX, rowY), _textColor, Fmt);
            }

            TextRenderer.DrawText(g, _footer, _smallFont, new Point(_pad, _yFooter), _dimColor, Fmt);

            using (Pen pen = new Pen(Color.FromArgb(48, _dimColor), 1f))
            {
                g.DrawLine(pen, _pad, _ySeparator, ClientSize.Width - _pad, _ySeparator);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Font f = _titleFont; _titleFont = null; if (f != null) f.Dispose();
                f = _bodyFont; _bodyFont = null; if (f != null) f.Dispose();
                f = _sectionFont; _sectionFont = null; if (f != null) f.Dispose();
                f = _smallFont; _smallFont = null; if (f != null) f.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
