using System;
using System.Drawing;
using System.Windows.Forms;

namespace LiteReader.Ui
{
    /// <summary>
    /// 关于对话框：两栏对齐排版（左栏快捷键右对齐，右栏说明左对齐），
    /// 用 TextRenderer 实测宽度排版，避免比例字体 + 中文宽度导致错位。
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

        private const string AppTitle = "LiteReader 1.0";

        private static readonly string[] Intro =
        {
            "轻量、便携、无边框的 PDF 阅读器",
            "单文件 exe，不写注册表，设置保存在 exe 同目录",
            "渲染引擎：pdfium（BSD-3-Clause，内置在 exe 中）"
        };

        private const string SectionTitle = "常用操作与快捷键";
        private const string Footer = "主题、启动行为与全局快捷键，都可以在右键菜单里调整。";

        private static readonly Row[] Rows =
        {
            new Row("右键", "打开全部功能菜单"),
            new Row("Ctrl+O", "打开 PDF"),
            new Row("M", "连续滚动 / 单页演示 切换"),
            new Row("↑ / ↓", "翻页或滚动"),
            new Row("Ctrl+Q", "截图当前页面区域到剪贴板"),
            new Row("双击", "选中单词，拖动可跨页选择"),
            new Row("Ctrl+滚轮", "缩放"),
            new Row("F11", "全屏"),
            new Row("Esc", "退出全屏"),
            new Row("顶部细条", "拖动窗口 / 双击最大化")
        };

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

            Text = "关于 LiteReader";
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
            FontFamily family = SystemFonts.MessageBoxFont.FontFamily;
            _titleFont = new Font(family, 15.5f, FontStyle.Bold);
            _bodyFont = new Font(family, 9.5f, FontStyle.Regular);
            _sectionFont = new Font(family, 9f, FontStyle.Bold);
            _smallFont = new Font(family, 8.75f, FontStyle.Regular);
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
            for (int i = 0; i < Rows.Length; i++)
            {
                int w = Measure(Rows[i].Key, _bodyFont);
                if (w > colWidth) colWidth = w;
            }
            int descWidth = 0;
            for (int i = 0; i < Rows.Length; i++)
            {
                int w = Measure(Rows[i].Desc, _bodyFont);
                if (w > descWidth) descWidth = w;
            }
            int introWidth = 0;
            for (int i = 0; i < Intro.Length; i++)
            {
                int w = Measure(Intro[i], _bodyFont);
                if (w > introWidth) introWidth = w;
            }

            int titleWidth = Measure(AppTitle, _titleFont);
            int footerWidth = Measure(Footer, _smallFont);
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
            y += Intro.Length * (_bodyFont.Height + App.DpiUtil.Px(2));

            y += App.DpiUtil.Px(18);
            _ySection = y;
            y += _sectionFont.Height + App.DpiUtil.Px(10);

            _yRows = y;
            y += Rows.Length * rowHeight;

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
            ok.Text = "确定";
            ok.FlatStyle = FlatStyle.System;
            ok.UseVisualStyleBackColor = true;
            ok.SetBounds(ClientSize.Width - _pad - App.DpiUtil.Px(96), ClientSize.Height - _pad - _buttonHeight, App.DpiUtil.Px(96), _buttonHeight);
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(_backColor);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            TextRenderer.DrawText(g, AppTitle, _titleFont, new Point(_pad, _yTitle), _textColor, Fmt);

            int y = _yIntro;
            for (int i = 0; i < Intro.Length; i++)
            {
                TextRenderer.DrawText(g, Intro[i], _bodyFont, new Point(_pad, y), i == 0 ? _textColor : _dimColor, Fmt);
                y += _bodyFont.Height + App.DpiUtil.Px(2);
            }

            TextRenderer.DrawText(g, SectionTitle, _sectionFont, new Point(_pad, _ySection), _dimColor, Fmt);

            int rowHeight = _bodyFont.Height + App.DpiUtil.Px(9);
            for (int i = 0; i < Rows.Length; i++)
            {
                int rowY = _yRows + i * rowHeight;
                int keyWidth = Measure(Rows[i].Key, _bodyFont);
                TextRenderer.DrawText(g, Rows[i].Key, _bodyFont, new Point(_colRight - keyWidth, rowY), _accentColor, Fmt);
                TextRenderer.DrawText(g, Rows[i].Desc, _bodyFont, new Point(_descX, rowY), _textColor, Fmt);
            }

            TextRenderer.DrawText(g, Footer, _smallFont, new Point(_pad, _yFooter), _dimColor, Fmt);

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
