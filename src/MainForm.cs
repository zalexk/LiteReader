using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using LiteReader.App;
using LiteReader.Input;
using LiteReader.Pdf;
using LiteReader.Ui;

namespace LiteReader
{
    /// <summary>
    /// 单窗口无边框 PDF 阅读器。
    /// 渲染：后台线程按 512x512 瓦片渲染，UI 线程从 LRU 缓存贴图；所有 pdfium 调用都在 PdfEngine 内串行化。
    /// </summary>
    internal sealed partial class MainForm : Form
    {
        internal const int TileSize = 512;

        // 主题：默认浅色（页面贴边时不出现深色相框）；可在右键菜单切换深色
        private bool Dark
        {
            get
            {
                if (_settings == null) return false;
                string theme = _settings.Theme;
                if (theme == "dark") return true;
                if (theme == "light") return false;
                return SystemTheme.IsDark();
            }
        }

        private Color BackgroundColor
        {
            get { return Dark ? Color.FromArgb(30, 30, 32) : Color.FromArgb(242, 242, 244); }
        }

        private Color PageBorderColor
        {
            get { return Dark ? Color.FromArgb(74, 74, 78) : Color.FromArgb(70, 208, 208, 214); }
        }

        private Color StripColor
        {
            get { return Dark ? Color.FromArgb(228, 22, 22, 24) : Color.FromArgb(238, 252, 252, 253); }
        }

        private Color StripLineColor
        {
            get { return Dark ? Color.FromArgb(58, 58, 62) : Color.FromArgb(226, 226, 231); }
        }

        private Color TextColor
        {
            get { return Dark ? Color.FromArgb(226, 226, 230) : Color.FromArgb(40, 40, 45); }
        }

        private Color DimTextColor
        {
            get { return Dark ? Color.FromArgb(148, 148, 154) : Color.FromArgb(126, 126, 134); }
        }

        private Color AccentColor
        {
            get { return Dark ? Color.FromArgb(96, 164, 255) : Color.FromArgb(26, 110, 210); }
        }

        /// <summary>顶部条图标按钮的悬停底色；深色/浅色主题各一套，不能写死深色。</summary>
        private Color IconHoverColor
        {
            get { return Dark ? Color.FromArgb(46, 46, 50) : Color.FromArgb(226, 226, 232); }
        }

        private Color SelectionColor
        {
            get { return Dark ? Color.FromArgb(92, 52, 120, 210) : Color.FromArgb(86, 64, 150, 240); }
        }

        private Color ScrollThumbColor
        {
            get { return Dark ? Color.FromArgb(205, 205, 212) : Color.FromArgb(150, 150, 158); }
        }

        private struct SelectionPiece
        {
            public int Page;
            public RectangleF Rect;
        }

        private readonly Settings _settings;
        private string _themeBeforeOverride;
        private readonly PdfEngine _engine;
        private readonly PageLayout _layout = new PageLayout();
        private readonly TileCache _cache;
        private readonly GlobalKeys _globalKeys;
        private readonly Dictionary<TileKey, bool> _pending = new Dictionary<TileKey, bool>();
        private readonly List<SelectionPiece> _selRects = new List<SelectionPiece>();
        private readonly Timer _chromeTimer;
        private readonly Timer _resizeTimer;
        private readonly Timer _selScrollTimer;

        private string _docPath = "";
        private float _scale = 1f;
        private int _lastBucket = int.MinValue;
        // 文档代次：每次成功打开或关闭文档时递增；只有当前代次的异步瓦片结果允许进缓存。
        private long _docGeneration;
        private bool _suspendTiles;
        private bool _menuOpen;
        private bool _chromeVisible = true;
        private bool _fullscreen;
        private bool _applyingAspect;
        private bool _needAspectOnShow;
        private bool _inUserSizing;
        private bool _skipNextEnforce;
        private int _aspectFixes;
        private double _aspectRatio;
        private int _aspectLastClientW;
        private int _aspectLastClientH;
        private FormBorderStyle _restoreBorder = FormBorderStyle.None;
        private Rectangle _restoreBounds = Rectangle.Empty;
        private FormWindowState _restoreState = FormWindowState.Normal;

        // 鼠标交互状态
        private bool _mouseInside;
        private Point _lastMouse;
        private int _lastScrollTick;
        private bool _scrollNearRight;
        private bool _scrollDrag;
        private int _scrollDragStartY;
        private double _scrollDragStartValue;
        private bool _selecting;
        private bool _selectionMoved;
        private Point _selStartPoint;
        private int _selScrollDir;
        private int _selAnchorPage = -1;
        private int _selAnchorChar = -1;
        private int _selFocusPage = -1;
        private int _selFocusChar = -1;
        private int _wheelAccum;

        // 可点击区域（每次绘制时刷新）
        private Rectangle _btnPin = Rectangle.Empty;
        private Rectangle _btnMin = Rectangle.Empty;
        private Rectangle _btnMax = Rectangle.Empty;
        private Rectangle _btnClose = Rectangle.Empty;
        private Rectangle _scrollThumb = Rectangle.Empty;
        private Rectangle _scrollHit = Rectangle.Empty;
        private int _hoverButton;

        public MainForm(string initialFile, string themeOverride)
        {
            _settings = Settings.Load();
            if (!string.IsNullOrEmpty(themeOverride))
            {
                // --dark/--light 只影响本次运行；退出时恢复用户原来的设置。
                _themeBeforeOverride = _settings.Theme;
                _settings.Theme = themeOverride;
            }
            InitializeLanguage();
            _scale = DpiUtil.Scale;

            SuspendLayout();
            Text = "LiteReader";
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = BackgroundColor;
            MinimumSize = new Size(DpiUtil.Px(380), DpiUtil.Px(280));
            AllowDrop = true;
            AutoScaleMode = AutoScaleMode.None;

            ApplyWindowOptions();

            _cache = new TileCache(_settings.CacheLimitMb * 1024L * 1024L);
            _engine = new PdfEngine();
            _engine.TileReady += OnTileReady;

            _globalKeys = new GlobalKeys(this);
            _globalKeys.Trace = App.Diag.Log;
            _globalKeys.ScreenshotHotkey += delegate { TakeScreenshot(); };

            // 全局方向键默认关闭；只有用户显式开启过，才在启动时安装键盘钩子（否则完全不留钩子）。

            _chromeTimer = new Timer();
            _chromeTimer.Interval = 2400;
            _chromeTimer.Tick += OnChromeTimerTick;

            _resizeTimer = new Timer();
            _resizeTimer.Interval = 150;
            _resizeTimer.Tick += OnResizeTimerTick;

            _selScrollTimer = new Timer();
            _selScrollTimer.Interval = 30;
            _selScrollTimer.Tick += OnSelectionScrollTick;

            _layout.Dpi = _scale;
            _layout.SinglePage = _settings.SinglePageMode;
            _layout.ZoomMode = _settings.ZoomMode;
            _layout.CustomZoom = _settings.CustomZoom;

            DragEnter += OnDragEnterFiles;
            DragDrop += OnDragDropFiles;
            DragLeave += OnDragLeaveFiles;

            UpdateLayout();
            ResumeLayout(false);

            string start = initialFile;
            if (string.IsNullOrEmpty(start) && _settings.OpenLastOnStart && !string.IsNullOrEmpty(_settings.LastFile))
            {
                if (File.Exists(_settings.LastFile)) start = _settings.LastFile;
            }
            if (!string.IsNullOrEmpty(start)) OpenDocument(start);
        }

        // ---------------- 窗口属性 ----------------

        private void ApplyWindowOptions()
        {
            FormBorderStyle = _settings.Borderless ? FormBorderStyle.None : FormBorderStyle.Sizable;
            TopMost = _settings.TopMost;

            Rectangle screenArea = Screen.PrimaryScreen.WorkingArea;
            if (_settings.FirstRun)
            {
                // 首次运行：按屏幕工作区的比例给一个舒服的默认尺寸
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(
                    Math.Max(MinimumSize.Width, (int)(screenArea.Width * 0.74)),
                    Math.Max(MinimumSize.Height, (int)(screenArea.Height * 0.82)));
                return;
            }

            int w = Math.Max(MinimumSize.Width, _settings.Width);
            int h = Math.Max(MinimumSize.Height, _settings.Height);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Rectangle bounds = new Rectangle(_settings.X, _settings.Y, w, h);
            Rectangle visible = Screen.GetWorkingArea(bounds);
            bool onScreen = _settings.X >= 0 && _settings.Y >= 0 &&
                            bounds.Right > visible.Left + 40 && bounds.Left < visible.Right - 40 &&
                            bounds.Bottom > visible.Top + 40 && bounds.Top < visible.Bottom - 40;
            if (onScreen)
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = bounds;
            }
            else
            {
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(Math.Min(w, (int)(wa.Width * 0.9)), Math.Min(h, (int)(wa.Height * 0.9)));
            }
            if (_settings.Maximized) WindowState = FormWindowState.Maximized;
        }

        private void LogWindowState()
        {
            if (!Diag.Enabled) return;
            using (Graphics g = CreateGraphics())
            {
                Diag.Log(string.Format("window bounds={0}x{1}+{2}+{3} client={4}x{5} dpi={6:F2} borderless={7} topmost={8} scale={9:F2}",
                    Bounds.Width, Bounds.Height, Bounds.X, Bounds.Y, ClientSize.Width, ClientSize.Height,
                    g.DpiX, _settings.Borderless, TopMost, DpiUtil.Scale));
            }
        }

        private void SaveWindowState()
        {
            _settings.TopMost = TopMost;
            _settings.SinglePageMode = _layout.SinglePage;
            _settings.ZoomMode = _layout.ZoomMode;
            _settings.CustomZoom = _layout.CustomZoom;
            _settings.Maximized = WindowState == FormWindowState.Maximized;
            Rectangle b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (b.Width >= MinimumSize.Width && b.Height >= MinimumSize.Height)
            {
                _settings.X = b.X;
                _settings.Y = b.Y;
                _settings.Width = b.Width;
                _settings.Height = b.Height;
            }
            if (!string.IsNullOrEmpty(_docPath)) _settings.LastFile = _docPath;
            RememberCurrentPage();
        }

        // ---------------- 尺寸/布局 ----------------

        private int StripHeight
        {
            get { return _settings.Borderless ? DpiUtil.Px(26) : 0; }
        }

        private bool ChromeAutoHide
        {
            // 顶部条贴靠悬浮：有文档时不占页面位置，鼠标靠近顶部才出现；
            // 首页没有文档，保留顶部条（否则找不到关闭/最小化按钮）
            get { return _engine != null && _engine.PageCount > 0; }
        }

        private int CurrentBucket()
        {
            return (int)Math.Round(_layout.Zoom * 1000.0);
        }

        private int CurrentPageIndex()
        {
            if (_engine.PageCount <= 0) return 0;
            if (_layout.SinglePage) return _layout.SingleIndex;
            return _layout.CurrentPageByViewport;
        }

        private void UpdateLayout()
        {
            if (_engine == null || _cache == null) return; // 构造期间控件尺寸变化会先于引擎就绪
            // 最小化时客户区是 0×0；不能让 1×1 的视口重算缩放并把连续阅读位置夹回第一页
            if (WindowState == FormWindowState.Minimized || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            _scale = DpiUtil.Scale;
            _layout.ViewportWidth = Math.Max(1, ClientSize.Width);
            _layout.ViewportHeight = Math.Max(1, ClientSize.Height);
            _layout.Dpi = _scale;
            _layout.SinglePage = _settings.SinglePageMode;
            _layout.ZoomMode = _settings.ZoomMode;
            _layout.CustomZoom = _settings.CustomZoom;
            _layout.TopInset = 0;   // 顶部条为悬浮层，页面从窗口顶端开始（真正无框贴边）
            _layout.Recompute();

            int bucket = CurrentBucket();
            if (bucket != _lastBucket)
            {
                _lastBucket = bucket;
                _cache.Clear();
                _pending.Clear();
            }
            if (Diag.Enabled)
            {
                RectangleF p0 = _layout.PageCount > 0 ? _layout.PageScreenRect(0) : RectangleF.Empty;
                Diag.Log(string.Format(
                    "layout vp={0}x{1} client={2}x{3} zoom={4:F4} content={5:F1}x{6:F1} scroll={7:F1},{8:F1} mode={9} pages={10} p0={11:F1},{12:F1} {13:F1}x{14:F1}",
                    _layout.ViewportWidth, _layout.ViewportHeight, ClientSize.Width, ClientSize.Height, _layout.Zoom,
                    _layout.ContentWidth, _layout.ContentHeight, _layout.ScrollX, _layout.ScrollY,
                    _settings.SinglePageMode ? "single" : "cont", _layout.PageCount,
                    p0.X, p0.Y, p0.Width, p0.Height));
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            EnforceAspectRatio();
            UpdateLayout();
            _suspendTiles = true;
            if (_resizeTimer != null)
            {
                _resizeTimer.Stop();
                _resizeTimer.Start();
            }
            Invalidate();
        }

        private void EnforceAspectRatio()
        {
            if (_skipNextEnforce)
            {
                // 用户刚结束拖拽：映射与最小尺寸已由 WM_SIZING 处理，这里只同步基线
                _skipNextEnforce = false;
                _aspectLastClientW = ClientSize.Width;
                _aspectLastClientH = ClientSize.Height;
                return;
            }
            if (_applyingAspect || _inUserSizing || !_settings.LockAspect) return;
            // 连续滚动模式：缩放后不把窗口纠正回页面比例，保持用户拖出来的尺寸
            if (!_settings.SinglePageMode) return;
            if (_aspectFixes > 8)
            {
                Diag.Log("enforce suppressed after " + _aspectFixes + " fixes (avoid resize loop)");
                return;
            }
            if (_fullscreen || WindowState != FormWindowState.Normal) return;
            if (_engine == null || _engine.PageCount <= 0) return;
            if (_aspectRatio < 0.05) return;
            if (_aspectLastClientW <= 0 || _aspectLastClientH <= 0)
            {
                _aspectLastClientW = ClientSize.Width;
                _aspectLastClientH = ClientSize.Height;
                return;
            }
            Size c = ClientSize;
            if (c.Width <= 0 || c.Height <= 0) return;
            int dw = Math.Abs(c.Width - _aspectLastClientW);
            int dh = Math.Abs(c.Height - _aspectLastClientH);
            int newW, newH;
            if (dw >= dh)
            {
                newW = c.Width;
                newH = (int)Math.Round(c.Width / _aspectRatio);
            }
            else
            {
                newH = c.Height;
                newW = (int)Math.Round(c.Height * _aspectRatio);
            }
            // 最小尺寸也要等比：以前宽高分别 clamp 会把页面比例夹坏，单页模式出现黑边
            int minW = Math.Max(1, MinimumSize.Width);
            int minH = Math.Max(1, MinimumSize.Height);
            if (newW < minW) { newW = minW; newH = (int)Math.Round(newW / _aspectRatio); }
            if (newH < minH) { newH = minH; newW = (int)Math.Round(newH * _aspectRatio); }
            if (newW < minW) { newW = minW; newH = (int)Math.Round(newW / _aspectRatio); }
            if (Math.Abs(newW - c.Width) <= 1 && Math.Abs(newH - c.Height) <= 1)
            {
                _aspectLastClientW = c.Width;
                _aspectLastClientH = c.Height;
                return;
            }
            Rectangle work = Screen.FromControl(this).WorkingArea;
            int maxW = (int)Math.Round(work.Width * 0.92);
            int maxH = (int)Math.Round(work.Height * 0.92);
            if (newW > maxW) { newW = maxW; newH = (int)Math.Round(newW / _aspectRatio); }
            if (newH > maxH) { newH = maxH; newW = (int)Math.Round(newH * _aspectRatio); }
            Diag.Log(string.Format("enforce client={0}x{1} last={2}x{3} dw={4} dh={5} -> {6}x{7}",
                c.Width, c.Height, _aspectLastClientW, _aspectLastClientH, dw, dh, newW, newH));
            _aspectFixes++;
            _applyingAspect = true;
            try
            {
                ClientSize = new Size(newW, newH);
            }
            finally
            {
                _applyingAspect = false;
            }
            _aspectLastClientW = ClientSize.Width;
            _aspectLastClientH = ClientSize.Height;
        }

        private void OnResizeTimerTick(object sender, EventArgs e)
        {
            _resizeTimer.Stop();
            _suspendTiles = false;
            _aspectFixes = 0;
            UpdateLayout();
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyScreenshotHotkey(_settings.GlobalScreenshot, false);
            if (_settings.Borderless) App.WindowFx.ApplyRoundedCorners(this, true);
            ApplyTitleBarTheme();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateLayout();
            if (_needAspectOnShow)
            {
                _needAspectOnShow = false;
                ApplyDocumentAspect();
                if (_layout.SinglePage) ApplyPageAspect();
            }
            Invalidate();
            if (ChromeAutoHide) _chromeTimer.Start();   // 启动后 2.4s 收起顶部条
            LogWindowState();
            StartUpdateCheckTimer();
            MaybeAutoCheckUpdate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            // 拖动中切走（Alt+Tab 等）时可能收不到 MouseUp，停掉自动滚动，
            // 避免窗口在后台继续滚动、把选区扩到整篇文档。
            if (_selecting)
            {
                _selecting = false;
                Capture = false;
                StopSelectionAutoScroll();
            }
            base.OnDeactivate(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (ShouldPromptUpdateOnClose(e))
            {
                e.Cancel = true;
                _closeConfirmed = true;
                PromptUpdateOnClose();
                return;
            }
            _closing = true;
            if (_themeBeforeOverride != null) _settings.Theme = _themeBeforeOverride;
            SaveWindowState();
            _settings.Save();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_engine != null) _engine.Dispose();
                if (_cache != null) _cache.Dispose();
                if (_globalKeys != null) _globalKeys.Dispose();
                if (_chromeTimer != null) _chromeTimer.Dispose();
                if (_resizeTimer != null) _resizeTimer.Dispose();
                if (_selScrollTimer != null) _selScrollTimer.Dispose();
                StopUpdateCheckTimer();
                DisposeContextMenu();
                DisposeHomeFonts();
                DisposeRetiredFonts();
                if (_pinIconFont != null)
                {
                    _pinIconFont.Dispose();
                    _pinIconFont = null;
                }
            }
            base.Dispose(disposing);
        }

        // ---------------- 绘制 ----------------

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush brush = new SolidBrush(BackgroundColor))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_engine == null) return;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            if (_engine.PageCount <= 0)
            {
                DrawHome(g);
                DrawChrome(g);
                return;
            }

            int first = _layout.FirstVisiblePage;
            int last = _layout.LastVisiblePage;
            for (int i = first; i <= last; i++) DrawPage(g, i);
            DrawSelection(g);
            DrawChrome(g);

            ScheduleTiles(ClientRectangle);
            if (Diag.Enabled)
            {
                Diag.Log(string.Format("paint pages={0}..{1} cache={2} tiles {3:F1}/{4:F1}MB pending={5}",
                    first, last, _cache.Count, _cache.UsedBytes / 1048576.0, _cache.BudgetBytes / 1048576.0, _pending.Count));
            }
        }

        private void DrawPage(Graphics g, int page)
        {
            RectangleF pr = _layout.PageScreenRect(page);
            Rectangle bounds = Rectangle.Round(pr);
            Rectangle visible = Rectangle.Intersect(bounds, ClientRectangle);
            if (visible.Width <= 0 || visible.Height <= 0) return;

            using (SolidBrush white = new SolidBrush(Color.White))
            {
                g.FillRectangle(white, visible);
            }

            int bucket = CurrentBucket();
            int devW = Math.Max(1, (int)Math.Round(pr.Width));
            int devH = Math.Max(1, (int)Math.Round(pr.Height));
            int cols = (devW + TileSize - 1) / TileSize;
            int rows = (devH + TileSize - 1) / TileSize;
            int ox = (int)Math.Round(pr.Left);
            int oy = (int)Math.Round(pr.Top);

            int c0 = Math.Max(0, (visible.Left - ox) / TileSize);
            int c1 = Math.Min(cols - 1, (visible.Right - 1 - ox) / TileSize);
            int r0 = Math.Max(0, (visible.Top - oy) / TileSize);
            int r1 = Math.Min(rows - 1, (visible.Bottom - 1 - oy) / TileSize);

            for (int row = r0; row <= r1; row++)
            {
                for (int col = c0; col <= c1; col++)
                {
                    Bitmap tile;
                    if (!_cache.TryGet(new TileKey(page, bucket, col, row), out tile)) continue;
                    Rectangle dest = new Rectangle(ox + col * TileSize, oy + row * TileSize, tile.Width, tile.Height);
                    Rectangle clip = Rectangle.Intersect(Rectangle.Intersect(dest, visible), ClientRectangle);
                    if (clip.Width <= 0 || clip.Height <= 0) continue;
                    Rectangle src = new Rectangle(clip.X - dest.X, clip.Y - dest.Y, clip.Width, clip.Height);
                    g.DrawImage(tile, clip, src, GraphicsUnit.Pixel);
                }
            }

            using (Pen pen = new Pen(PageBorderColor))
            {
                g.DrawRectangle(pen, bounds.X, bounds.Y, Math.Max(0, bounds.Width - 1), Math.Max(0, bounds.Height - 1));
            }
        }

        private void DrawSelection(Graphics g)
        {
            if (_selRects.Count == 0) return;
            float zoom = (float)_layout.Zoom;
            using (SolidBrush brush = new SolidBrush(SelectionColor))
            {
                for (int i = 0; i < _selRects.Count; i++)
                {
                    SelectionPiece piece = _selRects[i];
                    RectangleF pr = _layout.PageScreenRect(piece.Page);
                    RectangleF r = new RectangleF(
                        pr.X + (float)(piece.Rect.X * zoom),
                        pr.Y + (float)(piece.Rect.Y * zoom),
                        Math.Max(1f, (float)(piece.Rect.Width * zoom)),
                        Math.Max(1f, (float)(piece.Rect.Height * zoom)));
                    g.FillRectangle(brush, r);
                }
            }
        }

        private void DrawChrome(Graphics g)
        {
            DrawScrollbar(g);
            if (!_settings.Borderless) return;
            if (_engine.PageCount <= 0) _chromeVisible = true;   // 首页始终显示顶部条（关闭/最小化入口）
            if (!_chromeVisible) return;

            int h = StripHeight;
            if (h <= 0) return;
            int width = ClientSize.Width;
            using (SolidBrush brush = new SolidBrush(StripColor))
            {
                g.FillRectangle(brush, new Rectangle(0, 0, width, h));
            }
            using (Pen pen = new Pen(StripLineColor))
            {
                g.DrawLine(pen, 0, h - 1, width, h - 1);
            }

            int size = h - DpiUtil.Px(8);
            int gap = DpiUtil.Px(2);
            int margin = DpiUtil.Px(10);
            // 自右向左：关闭、最大化/还原、最小化、置顶；实际从左到右即 置顶、最小化、最大化、关闭
            _btnClose = new Rectangle(width - margin - size, DpiUtil.Px(4), size, size);
            _btnMax = new Rectangle(_btnClose.Left - size - gap, DpiUtil.Px(4), size, size);
            _btnMin = new Rectangle(_btnMax.Left - size - gap, DpiUtil.Px(4), size, size);
            _btnPin = new Rectangle(_btnMin.Left - size - gap, DpiUtil.Px(4), size, size);

            DrawIconButton(g, _btnPin, 1, TopMost);
            DrawIconButton(g, _btnMin, 2, false);
            DrawIconButton(g, _btnMax, 4, false);
            DrawIconButton(g, _btnClose, 3, false);

            int pageX = _btnPin.Left - DpiUtil.Px(12);
            if (_engine.PageCount > 0)
            {
                string pageText = (CurrentPageIndex() + 1).ToString(CultureInfo.InvariantCulture) +
                                  " / " + _engine.PageCount.ToString(CultureInfo.InvariantCulture);
                Size pageSize = TextRenderer.MeasureText(g, pageText, Font, Size.Empty, TextFormatFlags.NoPrefix);
                pageX -= pageSize.Width;
                TextRenderer.DrawText(g, pageText, Font,
                    new Rectangle(pageX, 0, pageSize.Width, h), DimTextColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            // 首页不重复显示标题（页面里已有 LiteReader 字样），只在打开文档后显示文件名
            if (_engine.PageCount > 0)
            {
                string title = Path.GetFileName(_docPath);
                int titleWidth = Math.Max(DpiUtil.Px(20), pageX - DpiUtil.Px(24));
                TextRenderer.DrawText(g, title, Font,
                    new Rectangle(DpiUtil.Px(12), 0, titleWidth, h), TextColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }

        }

        private Font _pinIconFont;

        // 置顶图标使用系统自带图标字体（Segoe Fluent Icons / Segoe MDL2 Assets 的 E718 图钉字形），
        // 按像素创建一次并缓存，避免每次绘制都新建字体。
        private Font PinIconFont()
        {
            if (_pinIconFont != null) return _pinIconFont;
            int buttonSize = Math.Max(1, StripHeight - DpiUtil.Px(8));
            float px = Math.Max(10f, buttonSize * 0.8f);
            string[] families = new string[] { "Segoe Fluent Icons", "Segoe MDL2 Assets", "Segoe UI Symbol" };
            for (int i = 0; i < families.Length; i++)
            {
                try
                {
                    _pinIconFont = new Font(families[i], px, FontStyle.Regular, GraphicsUnit.Pixel);
                    break;
                }
                catch (Exception)
                {
                }
            }
            if (_pinIconFont == null)
            {
                _pinIconFont = new Font(FontFamily.GenericSansSerif, px, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            return _pinIconFont;
        }

        private void DrawIconButton(Graphics g, Rectangle rect, int kind, bool active)
        {
            if (rect.Width <= 0) return;
            bool hover = _mouseInside && _hoverButton == kind;
            if (hover)
            {
                using (SolidBrush b = new SolidBrush(IconHoverColor))
                {
                    g.FillRectangle(b, rect);
                }
            }
            Color color = active ? AccentColor : (kind == 3 && hover ? Color.FromArgb(236, 122, 122) : DimTextColor);
            int cx = rect.Left + rect.Width / 2;
            int cy = rect.Top + rect.Height / 2;
            int s = Math.Max(3, rect.Width / 6);

            using (Pen pen = new Pen(color, Math.Max(1f, _scale)))
            {
                if (kind == 1)
                {
                    // 置顶：使用 Segoe Fluent Icons / Segoe MDL2 Assets 的图钉字形（E718），
                    // 轮廓清晰，比自绘“圆圈+柄”更容易认出是图钉。
                    TextRenderer.DrawText(g, Glyph(0xE718), PinIconFont(), rect, color,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
                else if (kind == 2)
                {
                    // 最小化
                    g.DrawLine(pen, cx - s * 2, cy + s * 2, cx + s * 2, cy + s * 2);
                }
                else if (kind == 4)
                {
                    // 最大化 / 还原：窗口态单个方框，最大化态两个错位方框
                    bool maximized = WindowState == FormWindowState.Maximized;
                    int side = s * 2 + 2;
                    int half = side / 2;
                    if (!maximized)
                    {
                        g.DrawRectangle(pen, cx - half, cy - half, side, side);
                    }
                    else
                    {
                        int off = Math.Max(2, s);
                        Rectangle back = new Rectangle(cx - half + off, cy - half - off, side, side);
                        Rectangle front = new Rectangle(cx - half, cy - half, side, side);
                        g.DrawRectangle(pen, back);
                        Color fill = hover ? IconHoverColor : StripColor;
                        using (SolidBrush bg = new SolidBrush(fill))
                        {
                            g.FillRectangle(bg, new Rectangle(front.X - 1, front.Y - 1, front.Width + 2, front.Height + 2));
                        }
                        g.DrawRectangle(pen, front);
                    }
                }
                else
                {
                    // 关闭
                    int d = s * 2;
                    g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(pen, cx + d, cy - d, cx - d, cy + d);
                }
            }
        }

        private void DrawScrollbar(Graphics g)
        {
            _scrollThumb = Rectangle.Empty;
            _scrollHit = Rectangle.Empty;
            if (_layout.SinglePage || _engine.PageCount <= 0) return;
            if (_layout.ContentHeight <= _layout.ViewportHeight + 1) return;

            if (!ScrollbarVisible()) return;
            int w = DpiUtil.Px(10);
            int x = ClientSize.Width - w;
            _scrollHit = new Rectangle(x, 0, w, ClientSize.Height);

            double ratio = _layout.ViewportHeight / _layout.ContentHeight;
            int thumbH = Math.Max(DpiUtil.Px(36), (int)Math.Round(ClientSize.Height * ratio));
            if (thumbH > ClientSize.Height) thumbH = ClientSize.Height;
            double maxScroll = _layout.ContentHeight - _layout.ViewportHeight;
            double pos = maxScroll > 1e-6 ? _layout.ScrollY / maxScroll : 0;
            int thumbY = (int)Math.Round((ClientSize.Height - thumbH) * pos);
            int thumbW = Math.Max(DpiUtil.Px(4), w / 2);
            _scrollThumb = new Rectangle(x + (w - thumbW) / 2, thumbY, thumbW, thumbH);

            int alpha = _scrollDrag ? 160 : (_scrollHit.Contains(_lastMouse) ? 120 : 70);
            Color thumb = ScrollThumbColor;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, thumb.R, thumb.G, thumb.B)))
            {
                g.FillRectangle(b, _scrollThumb);
            }
        }

        /// <summary>滚动条是悬浮层：拖动中、刚滚动过、或鼠标靠近右缘时才出现。</summary>
        private bool ScrollbarVisible()
        {
            if (_scrollDrag) return true;
            if (Environment.TickCount - _lastScrollTick < 1200) return true;
            return _mouseInside && _lastMouse.X >= ClientSize.Width - DpiUtil.Px(64);
        }

        // ---------------- 瓦片调度 ----------------

        private TileRequest MakeRequest(int page, int bucket, int col, int row, int devW, int devH)
        {
            int destW = Math.Min(TileSize, devW - col * TileSize);
            int destH = Math.Min(TileSize, devH - row * TileSize);
            double zoom = _layout.Zoom;
            TileRequest request = new TileRequest();
            request.Generation = _docGeneration;
            request.Key = new TileKey(page, bucket, col, row);
            request.Page = page;
            request.Col = col;
            request.Row = row;
            request.SrcX = (float)(col * TileSize / zoom);
            request.SrcY = (float)(row * TileSize / zoom);
            request.SrcW = (float)(destW / zoom);
            request.SrcH = (float)(destH / zoom);
            request.DestW = destW;
            request.DestH = destH;
            return request;
        }

        private void ScheduleTiles(Rectangle area)
        {
            if (_engine.PageCount <= 0 || _suspendTiles) return;
            int bucket = CurrentBucket();
            int first = _layout.FirstVisiblePage;
            int last = _layout.LastVisiblePage;
            int prefetch = DpiUtil.Px(360);
            int budget = 6;

            for (int page = first; page <= last && budget > 0; page++)
            {
                RectangleF pr = _layout.PageScreenRect(page);
                int devW = Math.Max(1, (int)Math.Round(pr.Width));
                int devH = Math.Max(1, (int)Math.Round(pr.Height));
                int cols = (devW + TileSize - 1) / TileSize;
                int rows = (devH + TileSize - 1) / TileSize;
                int ox = (int)Math.Round(pr.Left);
                int oy = (int)Math.Round(pr.Top);

                int top = Math.Max(area.Top, oy) - prefetch;
                int bottom = Math.Min(area.Bottom, oy + devH) + prefetch;
                int left = Math.Max(area.Left, ox) - prefetch;
                int right = Math.Min(area.Right, ox + devW) + prefetch;

                int r0 = Math.Max(0, (top - oy) / TileSize);
                int r1 = Math.Min(rows - 1, Math.Max(0, (bottom - 1 - oy)) / TileSize);
                int c0 = Math.Max(0, (left - ox) / TileSize);
                int c1 = Math.Min(cols - 1, Math.Max(0, (right - 1 - ox)) / TileSize);
                if (bottom <= oy || top >= oy + devH) continue;

                for (int row = r0; row <= r1 && budget > 0; row++)
                {
                    for (int col = c0; col <= c1 && budget > 0; col++)
                    {
                        TileKey key = new TileKey(page, bucket, col, row);
                        Bitmap existing;
                        if (_cache.TryGet(key, out existing)) continue;
                        if (_pending.ContainsKey(key)) continue;
                        _pending[key] = true;
                        _engine.RequestRender(MakeRequest(page, bucket, col, row, devW, devH));
                        budget--;
                    }
                }
            }
        }

        private void OnTileReady(TileResult result)
        {
            if (result == null || result.Request == null) return;
            if (IsDisposed || !IsHandleCreated)
            {
                if (result.Bitmap != null) result.Bitmap.Dispose();
                return;
            }
            try
            {
                BeginInvoke(new Action<TileResult>(HandleTileReady), result);
            }
            catch (Exception)
            {
                if (result.Bitmap != null) result.Bitmap.Dispose();
            }
        }

        private void HandleTileReady(TileResult result)
        {
            if (result == null || result.Request == null) return;
            if (IsDisposed)
            {
                if (result.Bitmap != null) result.Bitmap.Dispose();
                return;
            }
            // 旧文档的迟到结果直接丢弃：既不能进新文档缓存，也不能清掉新文档同键瓦片的 pending 标记。
            if (result.Request.Generation != _docGeneration)
            {
                if (result.Bitmap != null) result.Bitmap.Dispose();
                return;
            }
            _pending.Remove(result.Request.Key);
            if (result.Bitmap == null) return;   // 渲染失败：清 pending，等下次重绘再试
            if (result.Request.Key.Bucket != CurrentBucket())
            {
                result.Bitmap.Dispose();
                return;
            }
            Bitmap existing;
            if (_cache.TryGet(result.Request.Key, out existing))
            {
                result.Bitmap.Dispose();
                return;
            }
            _cache.Put(result.Request.Key, result.Bitmap);
            if (Diag.Enabled)
            {
                Diag.Log(string.Format("tile p={0} c={1} r={2} bucket={3} cache={4} {5:F1}MB",
                    result.Request.Page, result.Request.Col, result.Request.Row, result.Request.Key.Bucket,
                    _cache.Count, _cache.UsedBytes / 1048576.0));
            }
            Invalidate();
        }

        // ---------------- 计时器 ----------------

        private void OnChromeTimerTick(object sender, EventArgs e)
        {
            _chromeTimer.Stop();
            if (ChromeAutoHide && _mouseInside && _lastMouse.Y >= 0 && _lastMouse.Y < StripHeight && !_menuOpen)
            {
                _chromeTimer.Start();
                return;
            }
            if (ChromeAutoHide)
            {
                _chromeVisible = false;
                Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
            }
            else if (!_chromeVisible)
            {
                // 首页（或单页模式下已收起）的顶部条是关闭/最小化按钮的唯一入口，
                // 不能一直藏着；计时器走到这里就恢复显示。
                _chromeVisible = true;
                Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
            }
        }

        private void OnArrowKey(bool isUp)
        {
            if (_engine.PageCount <= 0) return;
            if (_layout.SinglePage)
            {
                if (isUp) PrevPage(); else NextPage();
            }
            else
            {
                ScrollBy(isUp ? -1 : 1, true);
            }
        }

    }
}
