using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using LiteReader.App;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {
        // ---------------- 首页（空状态）----------------
        // 布局：640px 窄列、顶部对齐、左对齐；主操作是实心按钮；最近文件带首页缩略图。
        private const int HomeColumnWidth = 640;
        private const int HomeRowHeight = 72;
        private const int HomeMaxRows = 6;

        private sealed class HomeRow
        {
            public string FilePath;
            public Rectangle Bounds;
            public Rectangle Delete;
        }

        private readonly List<HomeRow> _homeRows = new List<HomeRow>();
        private Rectangle _homeColumn;
        private Rectangle _homeOpenButton;
        private int _homeHoverRow = -1;
        private bool _homeHoverOpen;
        private bool _homeHoverDelete;
        private bool _dragHover;
        private ThumbnailLoader _thumbs;

        private Font _homeWordFont;
        private Font _homeTagFont;
        private Font _homeLabelFont;
        private Font _homeNameFont;
        private Font _homePathFont;
        private Font _homeBtnFont;
        private Font _homeEmptyFont;
        private Font _homeIconSmall;
        private Font _homeIconRow;

        // Segoe MDL2 / Fluent 字形（Windows 10/11 自带，避免手绘线框图标）
        private const int GlyphFolder = 0xE8B7;
        private const int GlyphPage = 0xE7C3;
        private const int GlyphCancel = 0xE711;

        private void EnsureHomeFonts()
        {
            if (_homeWordFont != null) return;
            FontFamily family = Font.FontFamily;
            _homeWordFont = new Font(family, 18f, FontStyle.Bold, GraphicsUnit.Point);
            _homeTagFont = new Font(family, 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _homeLabelFont = new Font(family, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            _homeNameFont = new Font(family, 11.5f, FontStyle.Regular, GraphicsUnit.Point);
            _homePathFont = new Font(family, 9f, FontStyle.Regular, GraphicsUnit.Point);
            _homeBtnFont = new Font(family, 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _homeEmptyFont = new Font(family, 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _homeIconSmall = CreateIconFont(11f);
            _homeIconRow = CreateIconFont(9f);
        }

        private static Font CreateIconFont(float size)
        {
            string[] families = new string[] { "Segoe Fluent Icons", "Segoe MDL2 Assets", "Segoe UI Symbol" };
            for (int i = 0; i < families.Length; i++)
            {
                try
                {
                    return new Font(families[i], size, FontStyle.Regular, GraphicsUnit.Point);
                }
                catch (Exception)
                {
                }
            }
            return new Font(FontFamily.GenericSansSerif, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        private static string Glyph(int code)
        {
            return ((char)code).ToString();
        }

        private static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            int r = Math.Max(0, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2));
            GraphicsPath path = new GraphicsPath();
            if (r <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            int d = r * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void LayoutHome()
        {
            int cw = ClientSize.Width;
            int ch = ClientSize.Height;
            int columnWidth = Math.Min(DpiUtil.Px(HomeColumnWidth), Math.Max(DpiUtil.Px(280), cw - DpiUtil.Px(96)));
            int left = (cw - columnWidth) / 2;

            // 顶部对齐，不再垂直居中：窗口缩放时内容不会上下漂移
            int top = Math.Max(DpiUtil.Px(64), (int)(ch * 0.16f));
            if (top > ch / 3) top = Math.Max(DpiUtil.Px(48), ch / 3);
            _homeColumn = new Rectangle(left, top, columnWidth, Math.Max(0, ch - top));

            int y = top;
            y += DpiUtil.Px(34);                       // 标题行
            y += DpiUtil.Px(6);
            y += DpiUtil.Px(20);                       // 副标题行
            y += DpiUtil.Px(24);
            _homeOpenButton = new Rectangle(left, y, DpiUtil.Px(136), DpiUtil.Px(40));
            y += DpiUtil.Px(40) + DpiUtil.Px(22);      // 按钮 + 到分隔线的间距
            y += DpiUtil.Px(18);                       // 分隔线 + 小标题
            y += DpiUtil.Px(24);                       // 小标题到第一行

            int rowHeight = DpiUtil.Px(HomeRowHeight);
            int available = Math.Max(0, ch - y - DpiUtil.Px(24));
            int maxRows = Math.Min(HomeMaxRows, available / Math.Max(1, rowHeight));
            if (maxRows > _settings.Recent.Count) maxRows = _settings.Recent.Count;

            _homeRows.Clear();
            for (int i = 0; i < maxRows; i++)
            {
                string path = _settings.Recent[i];
                if (string.IsNullOrEmpty(path)) continue;
                HomeRow row = new HomeRow();
                row.FilePath = path;
                row.Bounds = new Rectangle(left, y, columnWidth, rowHeight);
                row.Delete = new Rectangle(row.Bounds.Right - DpiUtil.Px(40), row.Bounds.Y + (rowHeight - DpiUtil.Px(28)) / 2,
                                           DpiUtil.Px(28), DpiUtil.Px(28));
                _homeRows.Add(row);
                y += rowHeight;
            }
        }

        private void DrawHome(Graphics g)
        {
            EnsureHomeFonts();
            if (_thumbs == null) _thumbs = new ThumbnailLoader(this);
            LayoutHome();

            int x = _homeColumn.X;
            int y = _homeColumn.Y;
            int wordHeight = DpiUtil.Px(34);

            // 标题 + 副标题（左对齐，不做居中大 hero）
            TextRenderer.DrawText(g, "LiteReader", _homeWordFont,
                new Rectangle(x, y, _homeColumn.Width, wordHeight), TextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            y += wordHeight + DpiUtil.Px(6);
            TextRenderer.DrawText(g, "轻量 PDF 阅读器　·　拖入文件即可打开", _homeTagFont,
                new Rectangle(x, y, _homeColumn.Width, DpiUtil.Px(20)), DimTextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            DrawHomeOpenButton(g);
            DrawHomeRecents(g);

            if (_dragHover)
            {
                DrawHomeDropHint(g);
            }
        }

        private void DrawHomeOpenButton(Graphics g)
        {
            Rectangle button = _homeOpenButton;
            Color fill = _homeHoverOpen ? Lighten(AccentColor, 0.16f) : AccentColor;

            using (GraphicsPath path = RoundRect(button, DpiUtil.Px(8)))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            // 图标 + 文案，整体居中
            string glyph = Glyph(GlyphFolder);
            string text = "打开 PDF";
            Size glyphSize = TextRenderer.MeasureText(g, glyph, _homeIconSmall, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Size textSize = TextRenderer.MeasureText(g, text, _homeBtnFont, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int contentWidth = glyphSize.Width + DpiUtil.Px(8) + textSize.Width;
            int contentLeft = button.X + (button.Width - contentWidth) / 2;
            TextRenderer.DrawText(g, glyph, _homeIconSmall,
                new Rectangle(contentLeft, button.Y, glyphSize.Width, button.Height), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, text, _homeBtnFont,
                new Rectangle(contentLeft + glyphSize.Width + DpiUtil.Px(8), button.Y,
                              textSize.Width + DpiUtil.Px(2), button.Height), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            // 右侧快捷键提示
            TextRenderer.DrawText(g, "Ctrl O", _homePathFont,
                new Rectangle(button.Right + DpiUtil.Px(12), button.Y, DpiUtil.Px(90), button.Height), DimTextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            // 分隔线
            int lineY = button.Bottom + DpiUtil.Px(22);
            using (Pen pen = new Pen(StripLineColor))
            {
                g.DrawLine(pen, _homeColumn.X, lineY, _homeColumn.Right, lineY);
            }

            // 小标题
            TextRenderer.DrawText(g, "最近打开", _homeLabelFont,
                new Rectangle(_homeColumn.X, lineY + DpiUtil.Px(10), _homeColumn.Width, DpiUtil.Px(18)), DimTextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private void DrawHomeRecents(Graphics g)
        {
            if (_homeRows.Count == 0)
            {
                int emptyY = _homeOpenButton.Bottom + DpiUtil.Px(22) + DpiUtil.Px(18) + DpiUtil.Px(24);
                TextRenderer.DrawText(g, "还没有打开过文件", _homeEmptyFont,
                    new Rectangle(_homeColumn.X, emptyY, _homeColumn.Width, DpiUtil.Px(24)), DimTextColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                return;
            }

            int thumbWidth = DpiUtil.Px(46);
            int thumbHeight = DpiUtil.Px(64);
            for (int i = 0; i < _homeRows.Count; i++)
            {
                HomeRow row = _homeRows[i];
                bool hover = i == _homeHoverRow;

                if (hover)
                {
                    Rectangle highlight = new Rectangle(row.Bounds.X, row.Bounds.Y + DpiUtil.Px(2),
                                                       row.Bounds.Width, row.Bounds.Height - DpiUtil.Px(4));
                    using (GraphicsPath path = RoundRect(highlight, DpiUtil.Px(8)))
                    using (SolidBrush brush = new SolidBrush(HoverColor))
                    {
                        g.FillPath(brush, path);
                    }
                }

                Rectangle thumb = new Rectangle(row.Bounds.X + DpiUtil.Px(4),
                                                row.Bounds.Y + (row.Bounds.Height - thumbHeight) / 2,
                                                thumbWidth, thumbHeight);
                DrawHomeThumb(g, row.FilePath, thumb);

                int textLeft = thumb.Right + DpiUtil.Px(12);
                int textWidth = Math.Max(DpiUtil.Px(40), row.Delete.Left - textLeft - DpiUtil.Px(8));
                int nameHeight = DpiUtil.Px(22);
                int pathHeight = DpiUtil.Px(18);
                int textTop = row.Bounds.Y + (row.Bounds.Height - nameHeight - pathHeight) / 2;

                TextRenderer.DrawText(g, SafeFileName(row.FilePath), _homeNameFont,
                    new Rectangle(textLeft, textTop, textWidth, nameHeight), TextColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, SafeDirectory(row.FilePath), _homePathFont,
                    new Rectangle(textLeft, textTop + nameHeight, textWidth, pathHeight), DimTextColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

                if (hover)
                {
                    Color deleteColor = _homeHoverDelete ? Color.FromArgb(232, 96, 96) : DimTextColor;
                    if (_homeIconRow != null)
                    {
                        TextRenderer.DrawText(g, Glyph(GlyphCancel), _homeIconRow,
                            row.Delete, deleteColor,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    }
                }
            }
        }

        private void DrawHomeThumb(Graphics g, string path, Rectangle box)
        {
            Bitmap bitmap = _thumbs != null ? _thumbs.Get(path) : null;
            if (bitmap == null)
            {
                using (GraphicsPath path2 = RoundRect(box, DpiUtil.Px(4)))
                {
                    using (SolidBrush brush = new SolidBrush(HoverColor))
                    {
                        g.FillPath(brush, path2);
                    }
                    using (Pen border = new Pen(PageBorderColor))
                    {
                        g.DrawPath(border, path2);
                    }
                }
                if (_homeIconRow != null)
                {
                    TextRenderer.DrawText(g, Glyph(GlyphPage), _homeIconRow, box, DimTextColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
                if (_thumbs != null) _thumbs.Request(path);
                return;
            }

            double scale = Math.Min((double)box.Width / bitmap.Width, (double)box.Height / bitmap.Height);
            int drawWidth = Math.Max(1, (int)Math.Round(bitmap.Width * scale));
            int drawHeight = Math.Max(1, (int)Math.Round(bitmap.Height * scale));
            Rectangle target = new Rectangle(box.X + (box.Width - drawWidth) / 2,
                                             box.Y + (box.Height - drawHeight) / 2,
                                             drawWidth, drawHeight);

            GraphicsState state = g.Save();
            try
            {
                using (GraphicsPath clip = RoundRect(target, DpiUtil.Px(3)))
                {
                    g.SetClip(clip, CombineMode.Replace);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(bitmap, target);
                    g.ResetClip();
                    using (Pen border = new Pen(PageBorderColor))
                    {
                        g.DrawPath(border, clip);
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void DrawHomeDropHint(Graphics g)
        {
            Rectangle client = ClientRectangle;
            Rectangle inset = new Rectangle(client.X + DpiUtil.Px(4), client.Y + DpiUtil.Px(4),
                                            client.Width - DpiUtil.Px(8), client.Height - DpiUtil.Px(8));
            using (Pen pen = new Pen(AccentColor, DpiUtil.Px(2)))
            {
                pen.DashStyle = DashStyle.Dash;
                g.DrawRectangle(pen, inset);
            }

            string hint = "松开以打开 PDF";
            Size size = TextRenderer.MeasureText(g, hint, _homeNameFont, Size.Empty,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            Rectangle banner = new Rectangle(ClientSize.Width / 2 - size.Width / 2 - DpiUtil.Px(18),
                                            ClientSize.Height / 2 - DpiUtil.Px(18),
                                            size.Width + DpiUtil.Px(36), DpiUtil.Px(36));
            using (GraphicsPath path = RoundRect(banner, DpiUtil.Px(10)))
            using (SolidBrush brush = new SolidBrush(AccentColor))
            {
                g.FillPath(brush, path);
            }
            TextRenderer.DrawText(g, hint, _homeNameFont, banner, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private bool HomeHit(Point location, out int rowIndex, out bool onDelete, out bool onOpen)
        {
            rowIndex = -1;
            onDelete = false;
            onOpen = _homeOpenButton.Contains(location);
            for (int i = 0; i < _homeRows.Count; i++)
            {
                if (!_homeRows[i].Bounds.Contains(location)) continue;
                rowIndex = i;
                onDelete = _homeRows[i].Delete.Contains(location);
                break;
            }
            return onOpen || rowIndex >= 0;
        }

        private bool HomeMouseMove(Point location)
        {
            if (_engine == null || _engine.PageCount > 0) return false;
            LayoutHome();

            int row;
            bool onDelete;
            bool onOpen;
            HomeHit(location, out row, out onDelete, out onOpen);

            bool changed = row != _homeHoverRow || onOpen != _homeHoverOpen || onDelete != _homeHoverDelete;
            _homeHoverRow = row;
            _homeHoverOpen = onOpen;
            _homeHoverDelete = onDelete;

            Cursor desired = (onOpen || row >= 0) ? Cursors.Hand : Cursors.Default;
            if (Cursor != desired) Cursor = desired;
            if (changed) Invalidate();
            return true;
        }

        private bool HomeMouseDown(Point location)
        {
            if (_engine == null || _engine.PageCount > 0) return false;
            LayoutHome();

            int row;
            bool onDelete;
            bool onOpen;
            HomeHit(location, out row, out onDelete, out onOpen);

            if (onOpen)
            {
                ShowOpenDialog();
                return true;
            }
            if (row >= 0)
            {
                HomeRow item = _homeRows[row];
                if (onDelete)
                {
                    RemoveRecent(row);
                }
                else
                {
                    OpenDocument(item.FilePath);
                }
                return true;
            }
            return false;
        }

        private void RemoveRecent(int index)
        {
            if (index < 0 || index >= _settings.Recent.Count) return;
            string removed = _settings.Recent[index];
            _settings.Recent.RemoveAt(index);
            _settings.Save();
            _homeHoverRow = -1;
            _homeHoverDelete = false;
            Invalidate();
            Toast.ShowTip(this, "已从最近打开中移除：" + SafeFileName(removed));
        }

        private void SetDragHover(bool active)
        {
            if (_dragHover == active) return;
            _dragHover = active;
            Invalidate();
        }

        private void DisposeHomeFonts()
        {
            Font[] fonts = new Font[] { _homeWordFont, _homeTagFont, _homeLabelFont, _homeNameFont,
                                        _homePathFont, _homeBtnFont, _homeEmptyFont, _homeIconSmall, _homeIconRow };
            for (int i = 0; i < fonts.Length; i++)
            {
                if (fonts[i] == null) continue;
                try
                {
                    fonts[i].Dispose();
                }
                catch (Exception)
                {
                }
            }
            _homeWordFont = null;
            if (_thumbs != null)
            {
                _thumbs.Dispose();
                _thumbs = null;
            }
        }

        private static string SafeFileName(string path)
        {
            try
            {
                string name = Path.GetFileName(path);
                return string.IsNullOrEmpty(name) ? path : name;
            }
            catch (Exception)
            {
                return path;
            }
        }

        private static string SafeDirectory(string path)
        {
            try
            {
                string directory = Path.GetDirectoryName(path);
                return string.IsNullOrEmpty(directory) ? "" : directory;
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static Color Lighten(Color color, float amount)
        {
            int r = (int)Math.Min(255, color.R + (255 - color.R) * amount);
            int g = (int)Math.Min(255, color.G + (255 - color.G) * amount);
            int b = (int)Math.Min(255, color.B + (255 - color.B) * amount);
            return Color.FromArgb(color.A, r, g, b);
        }

        private Color HoverColor
        {
            get { return Dark ? Color.FromArgb(255, 48, 48, 52) : Color.FromArgb(255, 232, 232, 238); }
        }
    }
}
