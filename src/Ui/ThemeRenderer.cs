using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LiteReader.Ui
{
    /// <summary>右键菜单的浅色/深色自绘渲染器，让原生 ToolStrip 跟随应用主题。</summary>
    internal static class ThemeRenderer
    {
        public static ToolStripRenderer Create(bool dark)
        {
            return new Renderer(new Palette(dark), dark);
        }

        private sealed class Palette : ProfessionalColorTable
        {
            private readonly bool _dark;

            public Palette(bool dark)
            {
                _dark = dark;
                UseSystemColors = false;
            }

            public override Color ToolStripDropDownBackground
            {
                get { return _dark ? Color.FromArgb(45, 45, 49) : Color.FromArgb(252, 252, 253); }
            }

            public override Color ImageMarginGradientBegin
            {
                get { return _dark ? Color.FromArgb(45, 45, 49) : Color.FromArgb(247, 247, 250); }
            }

            public override Color ImageMarginGradientMiddle
            {
                get { return ImageMarginGradientBegin; }
            }

            public override Color ImageMarginGradientEnd
            {
                get { return ImageMarginGradientBegin; }
            }

            public override Color MenuBorder
            {
                get { return _dark ? Color.FromArgb(72, 72, 78) : Color.FromArgb(208, 208, 215); }
            }

            public override Color MenuItemBorder
            {
                get { return Color.Transparent; }
            }

            public override Color MenuItemSelected
            {
                get { return _dark ? Color.FromArgb(63, 63, 69) : Color.FromArgb(233, 233, 239); }
            }

            public override Color MenuItemSelectedGradientBegin
            {
                get { return MenuItemSelected; }
            }

            public override Color MenuItemSelectedGradientEnd
            {
                get { return MenuItemSelected; }
            }

            public override Color SeparatorDark
            {
                get { return _dark ? Color.FromArgb(66, 66, 72) : Color.FromArgb(221, 221, 227); }
            }

            public override Color SeparatorLight
            {
                get { return _dark ? Color.FromArgb(52, 52, 56) : Color.FromArgb(241, 241, 245); }
            }
        }

        private sealed class Renderer : ToolStripProfessionalRenderer
        {
            private readonly Color _text;
            private readonly Color _dim;
            private readonly Color _disabled;
            private readonly Color _accent;

            public Renderer(Palette palette, bool dark) : base(palette)
            {
                RoundedEdges = false;
                _text = dark ? Color.FromArgb(232, 232, 236) : Color.FromArgb(40, 40, 45);
                _dim = dark ? Color.FromArgb(150, 150, 156) : Color.FromArgb(126, 126, 134);
                _disabled = dark ? Color.FromArgb(106, 106, 112) : Color.FromArgb(168, 168, 175);
                _accent = dark ? Color.FromArgb(120, 180, 255) : Color.FromArgb(26, 110, 210);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? _text : _disabled;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = _dim;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                // 手绘一个粗勾（而不是小圆点）：菜单项很多，勾要一眼可见。
                Rectangle r = e.ImageRectangle;
                int x0 = r.Left + (int)(r.Width * 0.16);
                int x1 = r.Left + (int)(r.Width * 0.42);
                int x2 = r.Left + (int)(r.Width * 0.88);
                int y0 = r.Top + (int)(r.Height * 0.50);
                int y1 = r.Top + (int)(r.Height * 0.74);
                int y2 = r.Top + (int)(r.Height * 0.22);
                using (Pen pen = new Pen(_accent, System.Math.Max(2f, r.Width / 7f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawLines(pen, new Point[]
                    {
                        new Point(x0, y0),
                        new Point(x1, y1),
                        new Point(x2, y2)
                    });
                }
            }
        }
    }
}
