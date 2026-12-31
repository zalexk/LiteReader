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
        private int _homeRowsTop;
        private int _homeSeparatorY;
        private Rectangle _homeRecentsLabel = Rectangle.Empty;
        private int _homeHoverRow = -1;
        private bool _homeHoverOpen;
        private bool _homeHoverDelete;
        private bool _dragHover;
        private ThumbnailLoader _thumbs;

        // 首页内容可滚动：窗口矮/窄时不再压缩行高，而是像文档一样给出上下、左右滚动条
        private double _homeScrollX;
        private double _homeScrollY;
        private int _homeContentHeight;
        private int _homeContentWidth;
        private bool _homeHasVScroll;
        private bool _homeHasHScroll;
        private Rectangle _homeScrollV;
        private Rectangle _homeScrollH;
        private bool _homeScrollVDrag;
        private bool _homeScrollHDrag;
        private int _homeScrollDragStart;
        private double _homeScrollDragValue;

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
            int padSide = DpiUtil.Px(48);
            int columnWidth = Math.Min(DpiUtil.Px(HomeColumnWidth), Math.Max(DpiUtil.Px(280), cw - DpiUtil.Px(96)));
            // 内容比窗口更宽时允许横向滚动，不再把列继续压窄
            _homeContentWidth = Math.Max(cw, columnWidth + padSide * 2);
            int left = (_homeContentWidth - columnWidth) / 2;

            // 窗口矮时收紧纵向节奏；再矮就交给滚动条，不再把最近列表压没
            bool compact = ch < DpiUtil.Px(640);
            // 顶部条是悬浮层，标题要落在它下方，不能被压住
            int top = compact
                ? Math.Max(DpiUtil.Px(22), StripHeight + DpiUtil.Px(12))
                : Math.Max(Math.Max(DpiUtil.Px(64), StripHeight + DpiUtil.Px(20)), (int)(ch * 0.16f));
            if (top > ch / 4) top = Math.Max(DpiUtil.Px(16) + StripHeight, ch / 4);
            _homeColumn = new Rectangle(left - (int)Math.Round(_homeScrollX), top - (int)Math.Round(_homeScrollY),
                                        columnWidth, Math.Max(0, ch - top));

            int y = top;
            y += DpiUtil.Px(34);                       // 标题行
            y += DpiUtil.Px(compact ? 2 : 6);
            y += DpiUtil.Px(20);                       // 副标题行
            y += DpiUtil.Px(compact ? 14 : 24);
            _homeOpenButton = new Rectangle(left - (int)Math.Round(_homeScrollX), y - (int)Math.Round(_homeScrollY),
                                            DpiUtil.Px(136), DpiUtil.Px(40));
            y += DpiUtil.Px(40);                                   // 按钮
            y += DpiUtil.Px(compact ? 14 : 22);                    // 按钮到分隔线
            _homeSeparatorY = y - (int)Math.Round(_homeScrollY);
            y += DpiUtil.Px(compact ? 10 : 14);                    // 分隔线到小标题
            int labelHeight = DpiUtil.Px(compact ? 18 : 22);
            _homeRecentsLabel = new Rectangle(left - (int)Math.Round(_homeScrollX),
                                             y - (int)Math.Round(_homeScrollY),
                                             columnWidth, labelHeight);
            y += labelHeight + DpiUtil.Px(compact ? 8 : 12);       // 小标题到第一行
            _homeRowsTop = y - (int)Math.Round(_homeScrollY);

            int rowHeight = DpiUtil.Px(compact ? 58 : HomeRowHeight);
            int count = Math.Min(HomeMaxRows, _settings.Recent.Count);

            _homeRows.Clear();
            for (int i = 0; i < count; i++)
            {
                string path = _settings.Recent[i];
                if (string.IsNullOrEmpty(path)) continue;
                HomeRow row = new HomeRow();
                row.FilePath = path;
                row.Bounds = new Rectangle(left - (int)Math.Round(_homeScrollX), y - (int)Math.Round(_homeScrollY),
                                           columnWidth, rowHeight);
                row.Delete = new Rectangle(row.Bounds.Right - DpiUtil.Px(40), row.Bounds.Y + (rowHeight - DpiUtil.Px(28)) / 2,
                                           DpiUtil.Px(28), DpiUtil.Px(28));
                _homeRows.Add(row);
                y += rowHeight;
            }

            _homeContentHeight = Math.Max(ch, y + DpiUtil.Px(24));
            ClampHomeScroll();
            UpdateHomeScrollbars();
            if (Diag.Enabled)
            {
                Diag.Log(string.Format("home rows={0} recent={1} content={2}x{3} client={4}x{5} hasV={6} scrollY={7:F0}",
                    _homeRows.Count, _settings.Recent.Count, _homeContentWidth, _homeContentHeight,
                    ClientSize.Width, ClientSize.Height, _homeHasVScroll, _homeScrollY));
            }
        }

        private void ClampHomeScroll()
        {
            double maxX = Math.Max(0, _homeContentWidth - ClientSize.Width);
            double maxY = Math.Max(0, _homeContentHeight - ClientSize.Height);
            if (_homeScrollX < 0) _homeScrollX = 0;
            else if (_homeScrollX > maxX) _homeScrollX = maxX;
            if (_homeScrollY < 0) _homeScrollY = 0;
            else if (_homeScrollY > maxY) _homeScrollY = maxY;
        }

        private void UpdateHomeScrollbars()
        {
            int bar = DpiUtil.Px(8);
            int gap = DpiUtil.Px(2);
            _homeHasVScroll = _homeContentHeight > ClientSize.Height;
            _homeHasHScroll = _homeContentWidth > ClientSize.Width;

            if (_homeHasVScroll)
            {
                int h = ClientSize.Height - gap * 2 - (_homeHasHScroll ? bar : 0);
                _homeScrollV = new Rectangle(ClientSize.Width - gap - bar, gap, bar, Math.Max(bar, h));
            }
            else
            {
                _homeScrollV = Rectangle.Empty;
            }
            if (_homeHasHScroll)
            {
                int w = ClientSize.Width - gap * 2 - (_homeHasVScroll ? bar : 0);
                _homeScrollH = new Rectangle(gap, ClientSize.Height - gap - bar, Math.Max(bar, w), bar);
            }
            else
            {
                _homeScrollH = Rectangle.Empty;
            }
        }

        private void ScrollHomeByWheel(int delta)
        {
            LayoutHome();
            double maxY = Math.Max(0, _homeContentHeight - ClientSize.Height);
            _homeScrollY -= delta / 120.0 * DpiUtil.Px(64);
            if (_homeScrollY < 0) _homeScrollY = 0;
            else if (_homeScrollY > maxY) _homeScrollY = maxY;
            Invalidate();
        }

        private void DrawHome(Graphics g)
        {
            EnsureHomeFonts();
            if (_thumbs == null)
            {
                _thumbs = new ThumbnailLoader(this);
                // 绘制目标是 Px(64) 高，渲染 1.25 倍留余量；固定 156 在 250% DPI 下会发虚。
                _thumbs.RenderHeight = DpiUtil.Px(80);
            }
            LayoutHome();

            // 注意：不能对 Graphics 使用 TranslateTransform——TextRenderer 走 GDI，
            // 不认 GDI+ 的世界变换，滚动后文字与缩略图会错位。
            // LayoutHome 已经把滚动偏移直接算进各矩形坐标里。
            int x = _homeColumn.X;
            int y = _homeColumn.Y;
            int wordHeight = DpiUtil.Px(34);

            // 标题 + 副标题（左对齐，不做居中大 hero）
            TextRenderer.DrawText(g, "LiteReader", _homeWordFont,
                new Rectangle(x, y, _homeColumn.Width, wordHeight), TextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            y += wordHeight + DpiUtil.Px(6);
            TextRenderer.DrawText(g, UiStrings.S(UiString.HomeTagline), _homeTagFont,
                new Rectangle(x, y, _homeColumn.Width, DpiUtil.Px(20)), DimTextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            DrawHomeOpenButton(g);
            DrawHomeRecents(g);

            DrawHomeScrollbars(g);

            if (_dragHover)
            {
                DrawHomeDropHint(g);
            }
        }

        private void DrawHomeScrollbars(Graphics g)
        {
            if (_homeHasVScroll && _homeScrollV.Height > 0)
            {
                using (SolidBrush track = new SolidBrush(Color.FromArgb(18, TextColor)))
                using (GraphicsPath trackPath = RoundRect(_homeScrollV, _homeScrollV.Width / 2))
                {
                    g.FillPath(track, trackPath);
                }
                double view = ClientSize.Height;
                int thumbH = Math.Max(DpiUtil.Px(24), (int)Math.Round(_homeScrollV.Height * view / Math.Max(1, _homeContentHeight)));
                double maxScroll = Math.Max(1, _homeContentHeight - view);
                int thumbY = _homeScrollV.Y + (int)Math.Round((_homeScrollV.Height - thumbH) * (_homeScrollY / maxScroll));
                Rectangle thumb = new Rectangle(_homeScrollV.X, thumbY, _homeScrollV.Width, thumbH);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(150, TextColor)))
                using (GraphicsPath thumbPath = RoundRect(thumb, thumb.Width / 2))
                {
                    g.FillPath(brush, thumbPath);
                }
            }

            if (_homeHasHScroll && _homeScrollH.Width > 0)
            {
                using (SolidBrush track = new SolidBrush(Color.FromArgb(18, TextColor)))
                using (GraphicsPath trackPath = RoundRect(_homeScrollH, _homeScrollH.Height / 2))
                {
                    g.FillPath(track, trackPath);
                }
                double view = ClientSize.Width;
                int thumbW = Math.Max(DpiUtil.Px(24), (int)Math.Round(_homeScrollH.Width * view / Math.Max(1, _homeContentWidth)));
                double maxScroll = Math.Max(1, _homeContentWidth - view);
                int thumbX = _homeScrollH.X + (int)Math.Round((_homeScrollH.Width - thumbW) * (_homeScrollX / maxScroll));
                Rectangle thumb = new Rectangle(thumbX, _homeScrollH.Y, thumbW, _homeScrollH.Height);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(150, TextColor)))
                using (GraphicsPath thumbPath = RoundRect(thumb, thumb.Height / 2))
                {
                    g.FillPath(brush, thumbPath);
                }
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
            string text = UiStrings.S(UiString.OpenPdf);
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

            // 右侧快捷键提示（与“关于”里的键位保持同一份文案）
            TextRenderer.DrawText(g, UiStrings.S(UiString.AboutKeyOpen), _homePathFont,
                new Rectangle(button.Right + DpiUtil.Px(12), button.Y, DpiUtil.Px(90), button.Height), DimTextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private void DrawHomeRecents(Graphics g)
        {
            // 分隔线与“最近打开”的坐标统一由 LayoutHome 计算，保证列表不会盖住小标题
            using (Pen pen = new Pen(StripLineColor))
            {
                g.DrawLine(pen, _homeColumn.X, _homeSeparatorY, _homeColumn.Right, _homeSeparatorY);
            }
            TextRenderer.DrawText(g, UiStrings.S(UiString.HomeRecent), _homeLabelFont, _homeRecentsLabel, DimTextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (_homeRows.Count == 0)
            {
                string emptyText = (_settings.Recent == null || _settings.Recent.Count == 0)
                    ? UiStrings.S(UiString.HomeEmpty)
                    : UiStrings.S(UiString.HomeRecentError);
                TextRenderer.DrawText(g, emptyText, _homeEmptyFont,
                    new Rectangle(_homeColumn.X, _homeRowsTop, _homeColumn.Width, DpiUtil.Px(24)), DimTextColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                return;
            }

            int thumbHeight = DpiUtil.Px(64);
            int thumbWidth = DpiUtil.Px(46);
            for (int i = 0; i < _homeRows.Count; i++)
            {
                HomeRow row = _homeRows[i];
                bool hover = i == _homeHoverRow;
                bool missing = !File.Exists(row.FilePath);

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

                // 紧凑布局下行高会变小，缩略图跟着压缩，避免溢出到相邻行
                int rowThumbHeight = Math.Min(thumbHeight, Math.Max(DpiUtil.Px(24), row.Bounds.Height - DpiUtil.Px(8)));
                int rowThumbWidth = Math.Max(DpiUtil.Px(18), rowThumbHeight * thumbWidth / Math.Max(1, thumbHeight));
                Rectangle thumb = new Rectangle(row.Bounds.X + DpiUtil.Px(4),
                                                row.Bounds.Y + (row.Bounds.Height - rowThumbHeight) / 2,
                                                rowThumbWidth, rowThumbHeight);
                DrawHomeThumb(g, row.FilePath, thumb);

                int textLeft = thumb.Right + DpiUtil.Px(12);
                int textWidth = Math.Max(DpiUtil.Px(40), row.Delete.Left - textLeft - DpiUtil.Px(8));
                int nameHeight = DpiUtil.Px(22);
                int pathHeight = DpiUtil.Px(18);
                int textTop = row.Bounds.Y + (row.Bounds.Height - nameHeight - pathHeight) / 2;

                TextRenderer.DrawText(g, SafeFileName(row.FilePath), _homeNameFont,
                    new Rectangle(textLeft, textTop, textWidth, nameHeight), missing ? DimTextColor : TextColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                string pathLine = missing
                    ? UiStrings.S(UiString.HomeRecentMissing) + " · " + SafeDirectory(row.FilePath)
                    : SafeDirectory(row.FilePath);
                Color pathColor = missing
                    ? (Dark ? Color.FromArgb(224, 166, 82) : Color.FromArgb(176, 110, 20))
                    : DimTextColor;
                TextRenderer.DrawText(g, pathLine, _homePathFont,
                    new Rectangle(textLeft, textTop + nameHeight, textWidth, pathHeight), pathColor,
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

            string hint = UiStrings.S(UiString.HomeDropHint);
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
            Point p = location;
            onOpen = _homeOpenButton.Contains(p);
            for (int i = 0; i < _homeRows.Count; i++)
            {
                if (!_homeRows[i].Bounds.Contains(p)) continue;
                rowIndex = i;
                onDelete = _homeRows[i].Delete.Contains(p);
                break;
            }
            return onOpen || rowIndex >= 0;
        }

        private bool HomeMouseMove(Point location)
        {
            if (_engine == null || _engine.PageCount > 0) return false;
            LayoutHome();

            if (_homeScrollVDrag)
            {
                DragHomeScrollV(location);
                return true;
            }
            if (_homeScrollHDrag)
            {
                DragHomeScrollH(location);
                return true;
            }

            int row;
            bool onDelete;
            bool onOpen;
            HomeHit(location, out row, out onDelete, out onOpen);
            bool onBar = (_homeHasVScroll && _homeScrollV.Contains(location)) ||
                         (_homeHasHScroll && _homeScrollH.Contains(location));

            bool changed = row != _homeHoverRow || onOpen != _homeHoverOpen || onDelete != _homeHoverDelete;
            _homeHoverRow = row;
            _homeHoverOpen = onOpen;
            _homeHoverDelete = onDelete;

            Cursor desired = (onOpen || row >= 0 || onBar) ? Cursors.Hand : Cursors.Default;
            if (Cursor != desired) Cursor = desired;
            if (changed) Invalidate();
            return true;
        }

        private bool HomeMouseDown(Point location)
        {
            if (_engine == null || _engine.PageCount > 0) return false;
            LayoutHome();

            if (_homeHasVScroll && _homeScrollV.Contains(location))
            {
                _homeScrollVDrag = true;
                _homeScrollDragStart = location.Y;
                _homeScrollDragValue = _homeScrollY;
                return true;
            }
            if (_homeHasHScroll && _homeScrollH.Contains(location))
            {
                _homeScrollHDrag = true;
                _homeScrollDragStart = location.X;
                _homeScrollDragValue = _homeScrollX;
                return true;
            }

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
                    OpenRecentEntry(item.FilePath);
                }
                return true;
            }
            return false;
        }

        private void HomeMouseUp()
        {
            _homeScrollVDrag = false;
            _homeScrollHDrag = false;
        }

        private void DragHomeScrollV(Point location)
        {
            double range = Math.Max(1, _homeContentHeight - ClientSize.Height);
            int track = Math.Max(1, _homeScrollV.Height - DpiUtil.Px(24));
            _homeScrollY = _homeScrollDragValue + (location.Y - _homeScrollDragStart) * range / track;
            ClampHomeScroll();
            Invalidate();
        }

        private void DragHomeScrollH(Point location)
        {
            double range = Math.Max(1, _homeContentWidth - ClientSize.Width);
            int track = Math.Max(1, _homeScrollH.Width - DpiUtil.Px(24));
            _homeScrollX = _homeScrollDragValue + (location.X - _homeScrollDragStart) * range / track;
            ClampHomeScroll();
            Invalidate();
        }

        // 最近打开入口专用：文件已被删除/移动时给出明确弹窗，避免底部 1.8 秒 Toast 被忽略而误以为无反应。
        private void OpenRecentEntry(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (!File.Exists(path))
            {
                DialogResult choice = MessageBox.Show(this,
                    UiStrings.F(UiString.RecentMissingPrompt, path),
                    "LiteReader", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (choice == DialogResult.Yes) RemoveRecentPath(path);
                return;
            }
            OpenDocument(path);
        }

        private bool RemoveRecentPath(string path)
        {
            int index = _settings.Recent.FindIndex(delegate(string p)
            {
                return string.Equals(p, path, StringComparison.OrdinalIgnoreCase);
            });
            if (index < 0) return false;
            _settings.Recent.RemoveAt(index);
            _settings.Save();
            _homeHoverRow = -1;
            _homeHoverDelete = false;
            LayoutHome();
            Invalidate();
            return true;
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
            Toast.ShowTip(this, UiStrings.F(UiString.RecentRemoved, SafeFileName(removed)));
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
            _homeTagFont = null;
            _homeLabelFont = null;
            _homeNameFont = null;
            _homePathFont = null;
            _homeBtnFont = null;
            _homeEmptyFont = null;
            _homeIconSmall = null;
            _homeIconRow = null;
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
