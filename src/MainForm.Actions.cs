using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using LiteReader.App;
using LiteReader.Pdf;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {

        // ---------------- 打开 / 关闭 ----------------

        private void ShowOpenDialog()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = UiStrings.S(UiString.OpenPdf);
                dialog.Filter = UiStrings.S(UiString.OpenPdfFilter);
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) == DialogResult.OK) OpenDocument(dialog.FileName);
            }
        }

        public void OpenDocument(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (!File.Exists(path))
            {
                Toast.ShowTip(this, UiStrings.F(UiString.FileNotFound, path));
                return;
            }
            RememberCurrentPage();

            string password = null;
            bool opened = false;
            bool cancelled = false;
            for (int attempt = 0; attempt < 4 && !opened; attempt++)
            {
                try
                {
                    _engine.Open(path, password);
                    opened = true;
                }
                catch (PdfEngineException ex)
                {
                    if (ex.LastError == Pdfium.FPDF_ERR_PASSWORD)
                    {
                        using (PasswordDialog dialog = new PasswordDialog(Path.GetFileName(path)))
                        {
                            DialogResult result = dialog.ShowDialog(this);
                            if (result != DialogResult.OK)
                            {
                                cancelled = true;
                                break;
                            }
                            password = dialog.Password;
                        }
                        continue;
                    }
                    MessageBox.Show(this, ex.Message, "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, UiStrings.F(UiString.OpenFailed, ex.Message), "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (!opened)
            {
                if (!cancelled)
                {
                    MessageBox.Show(this, UiStrings.S(UiString.PasswordTooMany), "LiteReader",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }
            if (_engine.PageCount <= 0)
            {
                _engine.CloseDocument();
                Toast.ShowTip(this, UiStrings.S(UiString.PdfNoPages));
                return;
            }

            int restorePage = 0;
            if (_settings.RestoreLastPage)
            {
                restorePage = _settings.GetPage(path);
                if (restorePage < 0 || restorePage >= _engine.PageCount) restorePage = 0;
            }

            _docPath = path;
            _settings.AddRecent(path);
            _settings.Save();   // 立即落盘：即使随后异常退出，最近列表也不会丢
            ClearSelection();
            unchecked { _docGeneration++; }
            _cache.Clear();
            _pending.Clear();
            _layout.PageSizes = _engine.PageSizesSnapshot;
            _layout.PageCount = _engine.PageCount;
            _layout.ScrollX = 0;
            _layout.ScrollY = 0;
            _layout.SingleIndex = restorePage;
            _lastBucket = int.MinValue;
            UpdateLayout();
            UpdateTitle();
            ApplyDocumentAspect();
            if (_layout.SinglePage) ApplyPageAspect();
            // 窗口可能在 ApplyDocumentAspect / ApplyPageAspect 中改变尺寸，页码定位放在最后。
            if (restorePage > 0 && !_layout.SinglePage) _layout.ScrollToPage(restorePage);
            Invalidate();
            if (_settings.GlobalScreenshot) ApplyScreenshotHotkey(true, true);
            Diag.Log(string.Format("open '{0}' pages={1} size0={2:F1}x{3:F1} mode={4}",
                path, _engine.PageCount, _engine.GetPageSize(0).Width, _engine.GetPageSize(0).Height,
                _settings.SinglePageMode ? "single" : "cont"));
        }

        /// <summary>把当前文档的阅读页码记到 settings.ini；只记“最近打开”范围内的文件。</summary>
        private void RememberCurrentPage()
        {
            if (_engine == null || _engine.PageCount <= 0 || string.IsNullOrEmpty(_docPath)) return;
            _settings.SetPage(_docPath, CurrentPageIndex());
        }

        private void CloseDocument()
        {
            if (_engine.PageCount <= 0) return;
            RememberCurrentPage();
            _engine.CloseDocument();
            _docPath = "";
            _settings.LastFile = "";   // 用户主动关闭后，下次启动不再自动打开
            _settings.Save();
            _layout.PageCount = 0;
            _layout.PageSizes = new SizeF[0];
            unchecked { _docGeneration++; }
            _cache.Clear();
            _pending.Clear();
            ClearSelection();
            // 回到首页时顶部条必须重新出现（它承载关闭/最小化按钮），
            // 否则会在单页模式自动隐藏后一直看不见。
            _chromeTimer.Stop();
            _chromeVisible = true;
            _homeScrollX = 0;
            _homeScrollY = 0;
            UpdateLayout();
            UpdateTitle();
            Invalidate();
        }

        private void UpdateTitle()
        {
            if (string.IsNullOrEmpty(_docPath))
            {
                Text = "LiteReader";
            }
            else
            {
                Text = Path.GetFileName(_docPath) + " - LiteReader";
            }
        }

        // ---------------- 翻页 / 滚动 ----------------

        private void NextPage()
        {
            GoToPage(CurrentPageIndex() + 1);
        }

        private void PrevPage()
        {
            GoToPage(CurrentPageIndex() - 1);
        }

        private void GoToPage(int index)
        {
            if (_engine.PageCount <= 0) return;
            if (index < 0) index = 0;
            if (index >= _engine.PageCount) index = _engine.PageCount - 1;

            if (_layout.SinglePage)
            {
                if (index == _layout.SingleIndex) return;
                _layout.SingleIndex = index;
                ClearSelection();
                UpdateLayout();
                ApplyPageAspect();
                Invalidate();
            }
            else
            {
                _layout.ScrollToPage(index);
                ClearSelection();
                Invalidate();
            }
        }

        private void ScrollBy(int direction, bool pageSized)
        {
            if (_layout.SinglePage)
            {
                if (direction > 0) NextPage(); else PrevPage();
                return;
            }
            double amount = pageSized ? _layout.ViewportHeight * 0.88 : DpiUtil.Px(56);
            _layout.ScrollY += direction * amount;
            _layout.ClampScroll();
            Invalidate();
        }

        // ---------------- 缩放 ----------------

        private double CurrentRelativeZoom()
        {
            return _layout.ZoomMode == PageLayout.ZoomModeCustom ? _settings.CustomZoom : _layout.Zoom / _scale;
        }

        private void SetZoom(double relativeZoom, Point anchorClient)
        {
            if (_layout.SinglePage || _engine.PageCount <= 0) return;
            relativeZoom = Math.Max(0.1, Math.Min(8.0, relativeZoom));
            if (_settings.ZoomMode == PageLayout.ZoomModeCustom && Math.Abs(relativeZoom - _settings.CustomZoom) < 0.0005) return;

            int anchorPage;
            PointF anchorPoint;
            bool hasAnchor = HitPage(anchorClient, out anchorPage, out anchorPoint);

            _settings.ZoomMode = PageLayout.ZoomModeCustom;
            _settings.CustomZoom = relativeZoom;
            UpdateLayout();

            if (hasAnchor)
            {
                RectangleF pr = _layout.PageScreenRect(anchorPage);
                double newX = pr.X + anchorPoint.X * _layout.Zoom;
                double newY = pr.Y + anchorPoint.Y * _layout.Zoom;
                _layout.ScrollX += newX - anchorClient.X;
                _layout.ScrollY += newY - anchorClient.Y;
                _layout.ClampScroll();
            }
            Invalidate();
        }

        private void ZoomIn()
        {
            SetZoom(CurrentRelativeZoom() * 1.12, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
        }

        private void ZoomOut()
        {
            SetZoom(CurrentRelativeZoom() / 1.12, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
        }

        private void SetZoomPreset(int mode)
        {
            if (_engine.PageCount <= 0) return;
            if (_layout.SinglePage && mode != PageLayout.ZoomModeFitPage) return;
            int page = CurrentPageIndex();
            _settings.ZoomMode = mode;
            if (mode == PageLayout.ZoomModeCustom) _settings.CustomZoom = 1.0;
            ClearSelection();
            UpdateLayout();
            if (!_layout.SinglePage) _layout.ScrollToPage(page);
            Invalidate();
        }

        // ---------------- 模式 / 窗口 ----------------

        private void ToggleMode()
        {
            int page = CurrentPageIndex();
            bool enteringSingle = !_settings.SinglePageMode;

            // 模式切换不改变窗口尺寸：连续滚动 / 单页演示共用当前窗口大小
            _settings.SinglePageMode = enteringSingle;
            _layout.SinglePage = enteringSingle;
            _layout.SingleIndex = page;
            ClearSelection();
            // 单页/演示模式默认隐藏顶部条（鼠标移到顶部再出现）
            _chromeVisible = !enteringSingle;
            UpdateLayout();
            if (!enteringSingle) _layout.ScrollToPage(page);
            Invalidate();
            Toast.ShowTip(this, UiStrings.S(enteringSingle ? UiString.SinglePageModeTip : UiString.ContinuousModeTip));
        }

        // 按页面宽高比求窗口客户区尺寸：先按高度起算，再用工作区 92% 为上限等比缩，
        // 最后按最小尺寸*等比*补足。任何一步都保持 client 宽高比 == ratio，
        // 避免以前“宽、高分别 clamp”把比例夹坏、单页显示出现左右黑边。
        private Size FitClientToRatio(double ratio)
        {
            Rectangle work = Screen.FromControl(this).WorkingArea;
            int frameW = Width - ClientSize.Width;
            int frameH = Height - ClientSize.Height;
            double maxW = Math.Max(DpiUtil.Px(200), work.Width * 0.92 - frameW);
            double maxH = Math.Max(DpiUtil.Px(200), work.Height * 0.92 - frameH);
            double minW = Math.Max(1, MinimumSize.Width - frameW);
            double minH = Math.Max(1, MinimumSize.Height - frameH);

            double h = Math.Min(Math.Max(ClientSize.Height, minH), maxH);
            double w = h * ratio;
            if (w > maxW) { w = maxW; h = w / ratio; }
            if (w < minW) { w = minW; h = w / ratio; }
            if (h > maxH) { h = maxH; w = h * ratio; }
            if (h < minH) { h = minH; w = h * ratio; }
            if (w > maxW) { w = maxW; h = w / ratio; }

            return new Size((int)Math.Round(w) + frameW, (int)Math.Round(h) + frameH);
        }

        private void ApplyPageAspect()
        {
            if (!Visible || !IsHandleCreated) return;
            if (!_settings.SinglePageMode) return;
            if (_engine.PageCount <= 0) return;

            SizeF page = _engine.GetPageSize(_layout.SingleIndex);
            if (page.Width <= 0 || page.Height <= 0) return;

            // 无论是否自动跟随改尺寸，都先同步当前页比例：
            // 手动拖拽锁比例（HandleSizing / EnforceAspectRatio）始终按当前页比例算，而不是停在上一页。
            double ratio = page.Width / page.Height;
            _aspectRatio = ratio;

            if (!_settings.FollowPageAspect) return;
            if (_fullscreen || WindowState != FormWindowState.Normal) return;

            _aspectFixes = 0;
            Size target = FitClientToRatio(ratio);
            if (Math.Abs(target.Width - Width) <= 1 && Math.Abs(target.Height - Height) <= 1)
            {
                _aspectLastClientW = ClientSize.Width;
                _aspectLastClientH = ClientSize.Height;
                return;
            }

            // 一次性改尺寸并在整个调整期间置 _applyingAspect，避免 Width/Height 分步赋值被
            // EnforceAspectRatio 拿旧比例反算而互相抵消（例如 4:3 翻到竖版 3:4 窗口不变）。
            _applyingAspect = true;
            try
            {
                Size = target;
                Rectangle work = Screen.FromControl(this).WorkingArea;
                int left = Left, top = Top;
                if (left + Width > work.Right) left = Math.Max(work.Left, work.Right - Width);
                if (top + Height > work.Bottom) top = Math.Max(work.Top, work.Bottom - Height);
                if (left < work.Left) left = work.Left;
                if (top < work.Top) top = work.Top;
                if (left != Left || top != Top) Location = new Point(left, top);
            }
            finally
            {
                _applyingAspect = false;
            }
            _aspectLastClientW = ClientSize.Width;
            _aspectLastClientH = ClientSize.Height;
            Diag.Log(string.Format("aspect page={0:F1}x{1:F1} target={2}x{3} actual={4}x{5} client={6}x{7}",
                page.Width, page.Height, target.Width, target.Height, Width, Height, ClientSize.Width, ClientSize.Height));
        }

        private double DocumentAspectRatio()
        {
            if (_engine == null || _engine.PageCount <= 0) return 0;
            int index = _layout.SinglePage ? _layout.SingleIndex : 0;
            if (index < 0 || index >= _engine.PageCount) index = 0;
            SizeF page = _engine.GetPageSize(index);
            if (page.Width <= 0 || page.Height <= 0) return 0;
            return page.Width / page.Height;
        }

        private void ApplyDocumentAspect()
        {
            if (_engine == null || _engine.PageCount <= 0) return;
            if (!Visible || !IsHandleCreated)
            {
                _needAspectOnShow = true;
                return;
            }
            if (_fullscreen || WindowState != FormWindowState.Normal) return;
            double ratio = DocumentAspectRatio();
            if (ratio <= 0.05) return;
            _aspectRatio = ratio;
            Diag.Log(string.Format("aspect-enter client={0}x{1} min={2}x{3} ratio={4:F3} frame={5}x{6}",
                ClientSize.Width, ClientSize.Height, MinimumSize.Width, MinimumSize.Height, ratio,
                Width - ClientSize.Width, Height - ClientSize.Height));

            Size target = FitClientToRatio(ratio);
            if (Math.Abs(target.Width - Width) <= 1 && Math.Abs(target.Height - Height) <= 1)
            {
                _aspectLastClientW = ClientSize.Width;
                _aspectLastClientH = ClientSize.Height;
                return;
            }
            _applyingAspect = true;
            try
            {
                Size = target;
            }
            finally
            {
                _applyingAspect = false;
            }
            Rectangle work = Screen.FromControl(this).WorkingArea;
            if (Right > work.Right) Left = Math.Max(work.Left, work.Right - Width);
            if (Bottom > work.Bottom) Top = Math.Max(work.Top, work.Bottom - Height);
            if (Left < work.Left) Left = work.Left;
            if (Top < work.Top) Top = work.Top;
            _aspectLastClientW = ClientSize.Width;
            _aspectLastClientH = ClientSize.Height;
            Diag.Log(string.Format("document-aspect ratio={0:F3} client={1}x{2}",
                ratio, ClientSize.Width, ClientSize.Height));
        }

        private void ToggleLockAspect()
        {
            _settings.LockAspect = !_settings.LockAspect;
            _settings.Save();
            if (_settings.LockAspect && _settings.SinglePageMode)
            {
                // 连续滚动下不立即套用页面比例，开关留给单页演示使用
                ApplyDocumentAspect();
                Toast.ShowTip(this, UiStrings.S(UiString.AspectLocked));
            }
            else
            {
                Toast.ShowTip(this, UiStrings.S(UiString.AspectFree));
            }
        }

        // 顶部条的最大化/还原按钮：只切换窗口状态，全屏仍走右键「全屏 F11」。
        private void ToggleMaximize()
        {
            WindowState = WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
        }

        private void ToggleFullscreen()
        {
            if (!_fullscreen)
            {
                _restoreState = WindowState;
                _restoreBorder = FormBorderStyle;
                if (WindowState == FormWindowState.Normal) _restoreBounds = Bounds;
                else _restoreBounds = Rectangle.Empty;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromControl(this).Bounds;
                _fullscreen = true;
                _chromeVisible = false;
            }
            else
            {
                _fullscreen = false;
                FormBorderStyle = _restoreBorder;
                if (_restoreState == FormWindowState.Maximized)
                {
                    // 从最大化进入全屏时没有可恢复的 Normal 边界，直接交给系统重新最大化
                    WindowState = FormWindowState.Maximized;
                }
                else if (_restoreBounds.Width >= MinimumSize.Width && _restoreBounds.Height >= MinimumSize.Height)
                {
                    Bounds = _restoreBounds;
                    WindowState = _restoreState;
                }
                _chromeVisible = true;
            }
            UpdateLayout();
            Invalidate();
        }

        private void ToggleTopMost()
        {
            _settings.TopMost = !TopMost;
            TopMost = _settings.TopMost;
            _settings.Save();
            Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
            Toast.ShowTip(this, UiStrings.S(TopMost ? UiString.WindowPinned : UiString.WindowUnpinned));
        }

        private void ToggleBorderless()
        {
            _settings.Borderless = !_settings.Borderless;
            FormBorderStyle = _settings.Borderless ? FormBorderStyle.None : FormBorderStyle.Sizable;
            _settings.Save();
            _chromeVisible = true;
            UpdateLayout();
            Invalidate();
            Toast.ShowTip(this, UiStrings.S(_settings.Borderless ? UiString.BorderlessMode : UiString.SystemBorderMode));
        }

        private void ToggleFollowAspect()
        {
            _settings.FollowPageAspect = !_settings.FollowPageAspect;
            _settings.Save();
            if (_settings.FollowPageAspect && _layout.SinglePage) ApplyPageAspect();
            Toast.ShowTip(this, UiStrings.S(_settings.FollowPageAspect ? UiString.FollowAspectOn : UiString.FollowAspectOff));
        }

        private void ToggleGlobalScreenshot()
        {
            _settings.GlobalScreenshot = !_settings.GlobalScreenshot;
            ApplyScreenshotHotkey(_settings.GlobalScreenshot, true);
            _settings.Save();
            Toast.ShowTip(this, UiStrings.S(_settings.GlobalScreenshot ? UiString.GlobalScreenshotOn : UiString.GlobalScreenshotOff));
            Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
        }

        /// <summary>选中文字后自动复制到剪贴板（默认关闭，只保留划线高亮）。</summary>
        private void ToggleAutoCopySelection()
        {
            _settings.AutoCopySelection = !_settings.AutoCopySelection;
            _settings.Save();
            Toast.ShowTip(this, _settings.AutoCopySelection
                ? UiStrings.S(UiString.AutoCopyOn)
                : UiStrings.S(UiString.AutoCopyOff));
        }

        // ---------------- 截图 ----------------

        private Rectangle PageAreaOnClient()
        {
            if (_engine.PageCount <= 0) return Rectangle.Empty;
            RectangleF union = RectangleF.Empty;
            int first = _layout.FirstVisiblePage;
            int last = _layout.LastVisiblePage;
            for (int i = first; i <= last; i++)
            {
                RectangleF r = _layout.PageScreenRect(i);
                RectangleF inter = RectangleF.Intersect(r, ClientRectangle);
                if (inter.Width <= 0 || inter.Height <= 0) continue;
                union = union.IsEmpty ? inter : RectangleF.Union(union, inter);
            }
            if (union.IsEmpty) return Rectangle.Empty;
            Rectangle result = Rectangle.Round(union);
            result.Intersect(ClientRectangle);
            return result;
        }

        private void TakeScreenshot()
        {
            if (_engine.PageCount <= 0)
            {
                Toast.ShowTip(this, UiStrings.S(UiString.ScreenshotNeedDoc));
                return;
            }
            Rectangle area = PageAreaOnClient();
            if (area.Width < 4 || area.Height < 4)
            {
                Toast.ShowTip(this, UiStrings.S(UiString.ScreenshotNoArea));
                return;
            }

            int bucket = CurrentBucket();
            List<TileRequest> requests = new List<TileRequest>();
            int first = _layout.FirstVisiblePage;
            int last = _layout.LastVisiblePage;
            for (int page = first; page <= last; page++)
            {
                RectangleF pr = _layout.PageScreenRect(page);
                int devW = Math.Max(1, (int)Math.Round(pr.Width));
                int devH = Math.Max(1, (int)Math.Round(pr.Height));
                int cols = (devW + TileSize - 1) / TileSize;
                int rows = (devH + TileSize - 1) / TileSize;
                int ox = (int)Math.Round(pr.Left);
                int oy = (int)Math.Round(pr.Top);
                int c0 = Math.Max(0, (area.Left - ox) / TileSize);
                int c1 = Math.Min(cols - 1, (area.Right - 1 - ox) / TileSize);
                int r0 = Math.Max(0, (area.Top - oy) / TileSize);
                int r1 = Math.Min(rows - 1, (area.Bottom - 1 - oy) / TileSize);
                for (int row = r0; row <= r1; row++)
                {
                    for (int col = c0; col <= c1; col++)
                    {
                        requests.Add(MakeRequest(page, bucket, col, row, devW, devH));
                    }
                }
            }

            List<TileResult> results = _engine.RenderNow(requests, 8000);
            Bitmap output = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
            bool copied = false;
            try
            {
                using (Graphics g = Graphics.FromImage(output))
                {
                    g.Clear(Color.White);
                    for (int i = 0; i < results.Count; i++)
                    {
                        TileResult result = results[i];
                        if (result.Bitmap == null) continue;
                        RectangleF pr = _layout.PageScreenRect(result.Request.Page);
                        int ox = (int)Math.Round(pr.Left);
                        int oy = (int)Math.Round(pr.Top);
                        Rectangle dest = new Rectangle(
                            ox + result.Request.Col * TileSize,
                            oy + result.Request.Row * TileSize,
                            result.Bitmap.Width,
                            result.Bitmap.Height);
                        Rectangle inter = Rectangle.Intersect(dest, area);
                        if (inter.Width <= 0 || inter.Height <= 0) continue;
                        Rectangle src = new Rectangle(inter.X - dest.X, inter.Y - dest.Y, inter.Width, inter.Height);
                        Rectangle destInImage = new Rectangle(inter.X - area.X, inter.Y - area.Y, inter.Width, inter.Height);
                        g.DrawImage(result.Bitmap, destInImage, src, GraphicsUnit.Pixel);
                    }
                }
                copied = SetClipboardImage(output);
            }
            finally
            {
                for (int i = 0; i < results.Count; i++)
                {
                    if (results[i].Bitmap != null) results[i].Bitmap.Dispose();
                }
                output.Dispose();
            }

            if (copied) Toast.ShowTip(this, UiStrings.F(UiString.ScreenshotCopied, area.Width, area.Height));
            else Toast.ShowTip(this, UiStrings.S(UiString.ClipboardBusy));
        }

        private static bool SetClipboardImage(Bitmap bitmap)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    Clipboard.SetImage(bitmap);
                    return true;
                }
                catch (ExternalException)
                {
                    System.Threading.Thread.Sleep(70);
                }
                catch (Exception)
                {
                    return false;
                }
            }
            return false;
        }
    }
}
