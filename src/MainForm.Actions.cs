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
                dialog.Title = "打开 PDF";
                dialog.Filter = "PDF 文件 (*.pdf)|*.pdf|所有文件 (*.*)|*.*";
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
                Toast.ShowTip(this, "文件不存在：" + path);
                return;
            }

            string password = null;
            bool opened = false;
            for (int attempt = 0; attempt < 4 && !opened; attempt++)
            {
                try
                {
                    _engine.Open(path, password);
                    opened = true;
                }
                catch (PdfEngineException ex)
                {
                    if (ex.LastError == 4)   // FPDF_ERR_PASSWORD
                    {
                        using (PasswordDialog dialog = new PasswordDialog(Path.GetFileName(path)))
                        {
                            _globalKeys.ArrowsActive = false;
                            DialogResult result = dialog.ShowDialog(this);
                            UpdateGlobalKeyState();
                            if (result != DialogResult.OK) return;
                            password = dialog.Password;
                        }
                        continue;
                    }
                    MessageBox.Show(this, ex.Message, "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "打开失败：" + ex.Message, "LiteReader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (!opened) return;
            if (_engine.PageCount <= 0)
            {
                _engine.CloseDocument();
                Toast.ShowTip(this, "这个 PDF 没有页面");
                return;
            }

            _docPath = path;
            _settings.AddRecent(path);
            ClearSelection();
            _cache.Clear();
            _pending.Clear();
            _layout.PageSizes = _engine.PageSizesSnapshot;
            _layout.PageCount = _engine.PageCount;
            _layout.ScrollX = 0;
            _layout.ScrollY = 0;
            _layout.SingleIndex = 0;
            _lastBucket = int.MinValue;
            UpdateLayout();
            UpdateTitle();
            ApplyDocumentAspect();
            if (_layout.SinglePage) ApplyPageAspect();
            Invalidate();
            UpdateGlobalKeyState();
            if (_settings.GlobalScreenshot) ApplyScreenshotHotkey(true, true);
            Diag.Log(string.Format("open '{0}' pages={1} size0={2:F1}x{3:F1} mode={4}",
                path, _engine.PageCount, _engine.GetPageSize(0).Width, _engine.GetPageSize(0).Height,
                _settings.SinglePageMode ? "single" : "cont"));
        }

        private void CloseDocument()
        {
            if (_engine.PageCount <= 0) return;
            _engine.CloseDocument();
            _docPath = "";
            _layout.PageCount = 0;
            _layout.PageSizes = new SizeF[0];
            _cache.Clear();
            _pending.Clear();
            ClearSelection();
            UpdateLayout();
            UpdateTitle();
            Invalidate();
            UpdateGlobalKeyState();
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
            UpdateGlobalKeyState();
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
            UpdateGlobalKeyState();
            Toast.ShowTip(this, enteringSingle ? "单页模式（滚轮 / 方向键翻页）" : "连续滚动模式");
        }

        private void ApplyPageAspect()
        {
            if (!Visible || !IsHandleCreated) return;
            if (!_settings.SinglePageMode) return;
            if (!_settings.FollowPageAspect && !_settings.LockAspect) return;
            if (_fullscreen || WindowState != FormWindowState.Normal) return;
            if (_engine.PageCount <= 0) return;

            SizeF page = _engine.GetPageSize(_layout.SingleIndex);
            if (page.Width <= 0 || page.Height <= 0) return;

            Rectangle work = Screen.FromControl(this).WorkingArea;
            int frameW = Width - ClientSize.Width;
            int frameH = Height - ClientSize.Height;
            double maxClientW = work.Width * 0.92 - frameW;
            double maxClientH = work.Height * 0.92 - frameH;

            double clientH = ClientSize.Height;
            double clientW = clientH * (page.Width / page.Height);
            if (clientW > maxClientW)
            {
                clientW = maxClientW;
                clientH = clientW * page.Height / page.Width;
            }
            if (clientH > maxClientH)
            {
                clientH = maxClientH;
                clientW = clientH * page.Width / page.Height;
            }

            int targetW = (int)Math.Round(clientW) + frameW;
            int targetH = (int)Math.Round(clientH) + frameH;
            if (targetW < MinimumSize.Width) targetW = MinimumSize.Width;
            if (targetH < MinimumSize.Height) targetH = MinimumSize.Height;
            if (Math.Abs(targetW - Width) <= 1 && Math.Abs(targetH - Height) <= 1) return;

            Width = targetW;
            Height = targetH;
            if (Right > work.Right) Left = Math.Max(work.Left, work.Right - Width);
            if (Bottom > work.Bottom) Top = Math.Max(work.Top, work.Bottom - Height);
            if (Left < work.Left) Left = work.Left;
            if (Top < work.Top) Top = work.Top;
            _aspectRatio = page.Width / page.Height;
            _aspectLastClientW = ClientSize.Width;
            _aspectLastClientH = ClientSize.Height;
            Diag.Log(string.Format("aspect page={0:F1}x{1:F1} target={2}x{3} actual={4}x{5} client={6}x{7}",
                page.Width, page.Height, targetW, targetH, Width, Height, ClientSize.Width, ClientSize.Height));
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

            Rectangle work = Screen.FromControl(this).WorkingArea;
            int frameW = Width - ClientSize.Width;
            int frameH = Height - ClientSize.Height;
            double maxClientW = work.Width * 0.92 - frameW;
            double maxClientH = work.Height * 0.92 - frameH;

            double clientH = Math.Max(ClientSize.Height, MinimumSize.Height - frameH);
            double clientW = clientH * ratio;
            if (clientW > maxClientW) { clientW = maxClientW; clientH = clientW / ratio; }
            if (clientH > maxClientH) { clientH = maxClientH; clientW = clientH * ratio; }

            int targetW = (int)Math.Round(clientW) + frameW;
            int targetH = (int)Math.Round(clientH) + frameH;
            if (targetW < MinimumSize.Width) targetW = MinimumSize.Width;
            if (targetH < MinimumSize.Height) targetH = MinimumSize.Height;
            if (Math.Abs(targetW - Width) <= 1 && Math.Abs(targetH - Height) <= 1)
            {
                _aspectLastClientW = ClientSize.Width;
                _aspectLastClientH = ClientSize.Height;
                return;
            }
            _applyingAspect = true;
            try
            {
                ClientSize = new Size((int)Math.Round(clientW), (int)Math.Round(clientH));
            }
            finally
            {
                _applyingAspect = false;
            }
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
            if (_settings.LockAspect)
            {
                ApplyDocumentAspect();
                Toast.ShowTip(this, "窗口比例：锁定");
            }
            else
            {
                Toast.ShowTip(this, "窗口比例：自由");
            }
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
                if (_restoreBounds.Width >= MinimumSize.Width && _restoreBounds.Height >= MinimumSize.Height)
                {
                    Bounds = _restoreBounds;
                    WindowState = _restoreState;
                }
                _chromeVisible = true;
            }
            UpdateLayout();
            Invalidate();
            UpdateGlobalKeyState();
        }

        private void ToggleTopMost()
        {
            _settings.TopMost = !TopMost;
            TopMost = _settings.TopMost;
            Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
            Toast.ShowTip(this, TopMost ? "窗口已置顶" : "已取消置顶");
        }

        private void ToggleBorderless()
        {
            _settings.Borderless = !_settings.Borderless;
            FormBorderStyle = _settings.Borderless ? FormBorderStyle.None : FormBorderStyle.Sizable;
            _chromeVisible = true;
            UpdateLayout();
            Invalidate();
            Toast.ShowTip(this, _settings.Borderless ? "无边框模式" : "系统边框模式");
        }

        private void ToggleFollowAspect()
        {
            _settings.FollowPageAspect = !_settings.FollowPageAspect;
            if (_settings.FollowPageAspect && _layout.SinglePage) ApplyPageAspect();
            Toast.ShowTip(this, _settings.FollowPageAspect ? "窗口比例跟随页面：开" : "窗口比例跟随页面：关");
        }

        private void ToggleGlobalArrows()
        {
            _settings.GlobalArrows = !_settings.GlobalArrows;
            UpdateGlobalKeyState();
            if (_settings.GlobalArrows && !_globalKeys.HookInstalled)
            {
                Toast.ShowTip(this, "键盘钩子安装失败（错误码 " + _globalKeys.InstallError + "）：仅窗口内方向键可用");
            }
            else
            {
                Toast.ShowTip(this, _settings.GlobalArrows
                    ? "全局方向键翻页：开（窗口可见时拦截 ↑ ↓）"
                    : "全局方向键翻页：关");
            }
            Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
        }

        private void ToggleGlobalScreenshot()
        {
            _settings.GlobalScreenshot = !_settings.GlobalScreenshot;
            ApplyScreenshotHotkey(_settings.GlobalScreenshot, true);
            Toast.ShowTip(this, _settings.GlobalScreenshot ? "全局 Ctrl+Q 截图：开" : "全局 Ctrl+Q 截图：关");
            Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1)));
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
                Toast.ShowTip(this, "请先打开 PDF 再截图");
                return;
            }
            Rectangle area = PageAreaOnClient();
            if (area.Width < 4 || area.Height < 4)
            {
                Toast.ShowTip(this, "当前没有可见的页面区域");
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

            if (copied) Toast.ShowTip(this, "已复制页面区域 " + area.Width + "×" + area.Height + " 到剪贴板");
            else Toast.ShowTip(this, "复制失败：剪贴板被其他程序占用");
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
