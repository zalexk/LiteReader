using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using LiteReader.App;
using LiteReader.Pdf;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_COPYDATA = 0x004A;
        private const int WM_SETTINGCHANGE = 0x001A;
        private const int WM_SIZING = 0x0214;
        private const int WM_ENTERSIZEMOVE = 0x0231;
        private const int WM_EXITSIZEMOVE = 0x0232;
        private const int WMSZ_LEFT = 1;
        private const int WMSZ_RIGHT = 2;
        private const int WMSZ_TOP = 3;
        private const int WMSZ_TOPLEFT = 4;
        private const int WMSZ_TOPRIGHT = 5;
        private const int WMSZ_BOTTOM = 6;
        private const int WMSZ_BOTTOMLEFT = 7;
        private const int WMSZ_BOTTOMRIGHT = 8;
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int WM_GETMINMAXINFO = 0x0024;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MPoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public MPoint Reserved;
            public MPoint MaxSize;
            public MPoint MaxPosition;
            public MPoint MinTrackSize;
            public MPoint MaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT32
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_COPYDATA)
            {
                HandleCopyData(ref m);
                return;
            }
            if (m.Msg == WM_SETTINGCHANGE && _settings != null && _settings.Theme == "auto")
            {
                SystemTheme.Invalidate();
                ApplyTheme();
            }
            if (m.Msg == WM_GETMINMAXINFO && _settings != null && _settings.Borderless)
            {
                // 无边框窗口默认按“整个屏幕”最大化，会盖住任务栏；改为按当前显示器工作区最大化。
                MINMAXINFO info = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                Rectangle work = Screen.FromControl(this).WorkingArea;
                info.MaxPosition.X = work.Left;
                info.MaxPosition.Y = work.Top;
                info.MaxSize.X = work.Width;
                info.MaxSize.Y = work.Height;
                Marshal.StructureToPtr(info, m.LParam, false);
            }
            if (_sizingHandled(ref m)) return;
            if (_globalKeys != null && _globalKeys.TryHandleMessage(ref m)) return;
            if (m.Msg == WM_NCLBUTTONDBLCLK && _settings.Borderless && m.WParam.ToInt32() == HTCAPTION)
            {
                // 顶部条在 NCHITTEST 里被声明为 HTCAPTION，系统于是把双击解释成
                // “最大化标题栏”。无边框下最大化看起来像全屏，而拖拽逻辑只处理
                // Normal 状态，窗口就“既像全屏又拖不动”。这里直接吞掉双击，
                // 保留“按住顶部条拖动”。
                return;
            }

            base.WndProc(ref m);

            if (m.Msg == WM_NCHITTEST && _settings.Borderless && !_fullscreen &&
                WindowState == FormWindowState.Normal && m.Result.ToInt32() == HTCLIENT)
            {
                ApplyHitTest(ref m);
            }
        }

        private void HandleCopyData(ref Message m)
        {
            try
            {
                COPYDATASTRUCT data = (COPYDATASTRUCT)Marshal.PtrToStructure(m.LParam, typeof(COPYDATASTRUCT));
                if (data.dwData.ToInt32() == 1 && data.cbData > 2 && data.lpData != IntPtr.Zero)
                {
                    string path = ReadCopyDataString(data);
                    if (!string.IsNullOrEmpty(path)) BeginInvoke(new Action<string>(OpenDocument), path);
                }
                else
                {
                    if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                    Activate();
                }
                m.Result = (IntPtr)1;
            }
            catch (Exception)
            {
                m.Result = IntPtr.Zero;
            }
        }

        /// <summary>
        /// 按 cbData 截断读取 WM_COPYDATA 里的 UTF-16 路径。
        /// 发送方没写 NUL 结尾时，直接 PtrToStringUni 会越过缓冲区读非法内存。
        /// </summary>
        private static string ReadCopyDataString(COPYDATASTRUCT data)
        {
            int maxChars = data.cbData / 2;
            if (maxChars > 32767) maxChars = 32767;
            int len = 0;
            while (len < maxChars)
            {
                short ch = Marshal.ReadInt16(data.lpData, len * 2);
                if (ch == 0) break;
                len++;
            }
            if (len <= 0) return null;
            return Marshal.PtrToStringUni(data.lpData, len);
        }

        /// <summary>拖动窗口边缘时按页面比例修正目标矩形（锁定窗口比例）。</summary>
        private bool _sizingHandled(ref Message m)
        {
            if (m.Msg == WM_ENTERSIZEMOVE)
            {
                _inUserSizing = true;
                _aspectFixes = 0;
                return false;
            }
            if (m.Msg == WM_EXITSIZEMOVE)
            {
                _inUserSizing = false;
                _skipNextEnforce = true;
                _aspectFixes = 0;
                _aspectLastClientW = ClientSize.Width;
                _aspectLastClientH = ClientSize.Height;
                return false;
            }
            if (m.Msg != WM_SIZING) return false;
            return HandleSizing(ref m);
        }

        private bool HandleSizing(ref Message m)
        {
            if (!_settings.LockAspect || _fullscreen || _applyingAspect) return false;
            // 连续滚动模式：窗口自由缩放，不按页面宽高比约束（锁定比例只服务单页演示）
            if (!_settings.SinglePageMode) return false;
            if (WindowState != FormWindowState.Normal) return false;
            if (_engine == null || _engine.PageCount <= 0 || _aspectRatio < 0.05) return false;

            RECT32 r = (RECT32)Marshal.PtrToStructure(m.LParam, typeof(RECT32));
            int edge = m.WParam.ToInt32();
            int frameW = Width - ClientSize.Width;
            int frameH = Height - ClientSize.Height;
            int cw = r.Right - r.Left - frameW;
            int ch = r.Bottom - r.Top - frameH;
            if (cw <= 0 || ch <= 0) return false;

            int newCw = cw;
            int newCh = ch;
            bool horizontalEdge = edge == WMSZ_LEFT || edge == WMSZ_RIGHT;
            bool verticalEdge = edge == WMSZ_TOP || edge == WMSZ_BOTTOM;
            if (horizontalEdge)
            {
                newCh = (int)Math.Round(cw / _aspectRatio);
            }
            else if (verticalEdge)
            {
                newCw = (int)Math.Round(ch * _aspectRatio);
            }
            else
            {
                // 角拖动：以宽度为准，高度按比例反算
                newCh = (int)Math.Round(cw / _aspectRatio);
            }

            int minCw = Math.Max(200, MinimumSize.Width - frameW);
            int minCh = Math.Max(150, MinimumSize.Height - frameH);
            if (newCw < minCw)
            {
                newCw = minCw;
                newCh = (int)Math.Round(newCw / _aspectRatio);
            }
            if (newCh < minCh)
            {
                newCh = minCh;
                newCw = (int)Math.Round(newCh * _aspectRatio);
            }

            int newW = newCw + frameW;
            int newH = newCh + frameH;
            bool movedLeft = edge == WMSZ_LEFT || edge == WMSZ_TOPLEFT || edge == WMSZ_BOTTOMLEFT;
            bool movedTop = edge == WMSZ_TOP || edge == WMSZ_TOPLEFT || edge == WMSZ_TOPRIGHT;
            if (movedLeft) r.Left = r.Right - newW;
            else r.Right = r.Left + newW;
            if (movedTop) r.Top = r.Bottom - newH;
            else r.Bottom = r.Top + newH;

            Marshal.StructureToPtr(r, m.LParam, false);
            m.Result = (IntPtr)1;
            return true;
        }

        /// <summary>无边框窗口：边缘缩放 + 顶部条拖动。</summary>
        private void ApplyHitTest(ref Message m)
        {
            int packed = m.LParam.ToInt32();
            int screenX = (short)(packed & 0xFFFF);
            int screenY = (short)((packed >> 16) & 0xFFFF);
            Point client = PointToClient(new Point(screenX, screenY));

            int edge = DpiUtil.Px(6);
            int corner = DpiUtil.Px(16);
            bool left = client.X < edge;
            bool right = client.X >= ClientSize.Width - edge;
            bool top = client.Y < edge;
            bool bottom = client.Y >= ClientSize.Height - edge;

            if (left && top) { m.Result = (IntPtr)HTTOPLEFT; return; }
            if (right && top) { m.Result = (IntPtr)HTTOPRIGHT; return; }
            if (left && bottom) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
            if (right && bottom) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
            if (left) { m.Result = (IntPtr)HTLEFT; return; }
            if (right) { m.Result = (IntPtr)HTRIGHT; return; }
            if (top) { m.Result = (IntPtr)HTTOP; return; }
            if (bottom) { m.Result = (IntPtr)HTBOTTOM; return; }

            if (corner > 0 && client.X < corner && client.Y < StripHeight && ChromeAutoHide == false)
            {
                // 连续模式下左上角仍按标题条处理（下面统一处理）
            }

            if (!ChromeAutoHide && client.Y >= 0 && client.Y < StripHeight)
            {
                if (!IsChromeButton(client)) m.Result = (IntPtr)HTCAPTION;
                return;
            }

            if (ChromeAutoHide)
            {
                if (client.Y >= 0 && client.Y < DpiUtil.Px(48) && !_chromeVisible)
                {
                    _chromeVisible = true;
                    Invalidate();
                }
                if (_chromeVisible && client.Y >= 0 && client.Y < StripHeight && !IsChromeButton(client))
                {
                    m.Result = (IntPtr)HTCAPTION;
                }
            }
        }

        private bool IsChromeButton(Point client)
        {
            return _btnPin.Contains(client) || _btnMax.Contains(client) ||
                   _btnMin.Contains(client) || _btnClose.Contains(client);
        }

        // ---------------- 鼠标 ----------------

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            _lastMouse = e.Location;

            if (e.Button == MouseButtons.Right)
            {
                ShowContextMenu(e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            if (_settings.Borderless && _chromeVisible && e.Y < StripHeight)
            {
                if (_btnPin.Contains(e.Location)) { ToggleTopMost(); return; }
                if (_btnMax.Contains(e.Location)) { ToggleMaximize(); return; }
                if (_btnMin.Contains(e.Location)) { WindowState = FormWindowState.Minimized; return; }
                if (_btnClose.Contains(e.Location)) { Close(); return; }
            }
            if (HomeMouseDown(e.Location)) return;

            if (_scrollHit.Contains(e.Location) && !_scrollThumb.IsEmpty)
            {
                if (_scrollThumb.Contains(e.Location))
                {
                    _scrollDrag = true;
                    _scrollDragStartY = e.Y;
                    _scrollDragStartValue = _layout.ScrollY;
                    Capture = true;
                }
                else
                {
                    ScrollToThumb(e.Y - _scrollThumb.Height / 2);
                }
                return;
            }

            int page;
            PointF point;
            if (HitPage(e.Location, out page, out point))
            {
                _selStartPoint = e.Location;
                BeginSelection(page, point, e.Clicks > 1);
            }
            else
            {
                ClearSelection();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _mouseInside = true;
            _lastMouse = e.Location;

            bool chromeHoverZone = e.Y >= 0 && e.Y < DpiUtil.Px(48);
            if (!_chromeVisible && chromeHoverZone)
            {
                // 首页没有“自动隐藏”的概念；文档模式下鼠标靠近顶部也重新唤出
                _chromeVisible = true;
                Invalidate();
            }
            if (_chromeVisible && e.Y >= 0 && e.Y < StripHeight)
            {
                _chromeTimer.Stop();
                _chromeTimer.Start();
            }

            int hover = 0;
            if (_settings.Borderless && _chromeVisible && e.Y >= 0 && e.Y < StripHeight)
            {
                if (_btnPin.Contains(e.Location)) hover = 1;
                else if (_btnMax.Contains(e.Location)) hover = 4;
                else if (_btnMin.Contains(e.Location)) hover = 2;
                else if (_btnClose.Contains(e.Location)) hover = 3;
            }
            if (hover != _hoverButton)
            {
                _hoverButton = hover;
                Invalidate(new Rectangle(0, 0, ClientSize.Width, Math.Max(StripHeight, 1) + 2));
            }

            if (HomeMouseMove(e.Location)) return;

            bool nearRight = _engine.PageCount > 0 && !_layout.SinglePage && e.X >= ClientSize.Width - DpiUtil.Px(64);
            if (nearRight != _scrollNearRight)
            {
                _scrollNearRight = nearRight;
                Invalidate(new Rectangle(ClientSize.Width - DpiUtil.Px(16), 0, DpiUtil.Px(16), ClientSize.Height));
            }

            if (_scrollDrag)
            {
                ScrollToThumb(e.Y - _scrollThumb.Height / 2);
                return;
            }

            if (_selecting)
            {
                // 同字符内也可能只是手抖：超过 3px 才算真正拖动，避免选单字符时被当成点击清空。
                if (!_selectionMoved &&
                    (Math.Abs(e.X - _selStartPoint.X) > DpiUtil.Px(3) ||
                     Math.Abs(e.Y - _selStartPoint.Y) > DpiUtil.Px(3)))
                {
                    _selectionMoved = true;
                }
                UpdateSelectionFocus(e.Location);
                UpdateSelectionAutoScroll(e.Location);
                return;
            }

            int hitPage;
            PointF hitPoint;
            Cursor desired = HitPage(e.Location, out hitPage, out hitPoint) ? Cursors.IBeam : Cursors.Default;
            if (_settings.Borderless && _chromeVisible && e.Y < StripHeight) desired = _hoverButton != 0 ? Cursors.Hand : Cursors.Default;
            if (!_scrollHit.IsEmpty && _scrollHit.Contains(e.Location)) desired = Cursors.Default;
            if (Cursor != desired) Cursor = desired;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_scrollDrag)
            {
                _scrollDrag = false;
                Capture = false;
                Invalidate();
            }
            if (_selecting)
            {
                StopSelectionAutoScroll();
                bool moved = _selectionMoved;
                _selecting = false;
                Capture = false;
                if (!moved && e.Button == MouseButtons.Left)
                {
                    ClearSelection();
                }
                else if (moved && _settings.AutoCopySelection)
                {
                    // 默认关闭：只保留划线高亮，由用户 Ctrl+C 复制。
                    CopySelection();
                }
            }
            HomeMouseUp();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _mouseInside = false;
            if (_hoverButton != 0) { _hoverButton = 0; Invalidate(); }
            if (ChromeAutoHide)
            {
                _chromeTimer.Stop();
                _chromeTimer.Start();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_engine.PageCount <= 0)
            {
                // 首页：滚轮滚动最近打开列表（内容超出窗口时）
                ScrollHomeByWheel(e.Delta);
                return;
            }

            if ((ModifierKeys & Keys.Control) != 0)
            {
                if (_layout.SinglePage) return;
                double current = _layout.ZoomMode == PageLayout.ZoomModeCustom ? _layout.CustomZoom : _layout.Zoom / _scale;
                double target = e.Delta > 0 ? current * 1.12 : current / 1.12;
                target = Math.Max(0.1, Math.Min(8.0, target));
                SetZoom(target, e.Location);
                return;
            }

            if (_layout.SinglePage)
            {
                // 演示模式：滚轮向上=上一页，向下=下一页
                _wheelAccum += e.Delta;
                while (_wheelAccum >= 120) { _wheelAccum -= 120; PrevPage(); }
                while (_wheelAccum <= -120) { _wheelAccum += 120; NextPage(); }
                return;
            }

            double step = e.Delta / 120.0 * DpiUtil.Px(64);
            if ((ModifierKeys & Keys.Shift) != 0) _layout.ScrollX -= step;
            else _layout.ScrollY -= step;
            _layout.ClampScroll();
            _lastScrollTick = Environment.TickCount;
            Invalidate();
        }

        private void ScrollToThumb(int thumbTop)
        {
            double maxScroll = _layout.ContentHeight - _layout.ViewportHeight;
            int travel = ClientSize.Height - _scrollThumb.Height;
            if (travel <= 0 || maxScroll <= 0) return;
            double ratio = Math.Max(0.0, Math.Min(1.0, (double)thumbTop / travel));
            _layout.ScrollY = ratio * maxScroll;
            _layout.ClampScroll();
            Invalidate();
        }

        // ---------------- 键盘 ----------------

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            Keys mods = keyData & Keys.Modifiers;

            if ((mods & Keys.Control) != 0 && (mods & Keys.Alt) == 0)
            {
                switch (key)
                {
                    case Keys.O: ShowOpenDialog(); return true;
                    case Keys.W: CloseDocument(); return true;
                    case Keys.C: CopySelection(); return true;
                    case Keys.A: SelectCurrentPage(); return true;
                    case Keys.Q: TakeScreenshot(); return true;
                    case Keys.D0:
                    case Keys.NumPad0: SetZoomPreset(PageLayout.ZoomModeFitWidth); return true;
                    case Keys.Oemplus:
                    case Keys.Add: ZoomIn(); return true;
                    case Keys.OemMinus:
                    case Keys.Subtract: ZoomOut(); return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_engine.PageCount <= 0)
            {
                if (e.KeyCode == Keys.F11) { ToggleFullscreen(); e.Handled = true; return; }
                if (e.KeyCode == Keys.Escape && _fullscreen) { ToggleFullscreen(); e.Handled = true; }
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Up:
                    OnArrowKey(true);
                    break;
                case Keys.Down:
                    OnArrowKey(false);
                    break;
                case Keys.Left:
                    if (_layout.SinglePage) PrevPage();
                    else { _layout.ScrollX -= DpiUtil.Px(64); _layout.ClampScroll(); Invalidate(); }
                    break;
                case Keys.Right:
                    if (_layout.SinglePage) NextPage();
                    else { _layout.ScrollX += DpiUtil.Px(64); _layout.ClampScroll(); Invalidate(); }
                    break;
                case Keys.PageUp:
                    if (_layout.SinglePage) PrevPage(); else ScrollBy(-1, true);
                    break;
                case Keys.PageDown:
                    if (_layout.SinglePage) NextPage(); else ScrollBy(1, true);
                    break;
                case Keys.Space:
                    if ((ModifierKeys & Keys.Shift) != 0)
                    {
                        if (_layout.SinglePage) PrevPage(); else ScrollBy(-1, true);
                    }
                    else
                    {
                        if (_layout.SinglePage) NextPage(); else ScrollBy(1, true);
                    }
                    break;
                case Keys.Home:
                    GoToPage(0);
                    break;
                case Keys.End:
                    GoToPage(_engine.PageCount - 1);
                    break;
                case Keys.M:
                    ToggleMode();
                    break;
                case Keys.F11:
                    ToggleFullscreen();
                    break;
                case Keys.Escape:
                    if (_fullscreen) ToggleFullscreen();
                    else if (_layout.SinglePage) ToggleMode();
                    else if (_selRects.Count > 0) ClearSelection();
                    break;
                default:
                    return;
            }
            e.Handled = true;
        }

        // ---------------- 文本选择 ----------------

        private bool HitPage(Point client, out int pageIndex, out PointF pagePoint)
        {
            pageIndex = -1;
            pagePoint = PointF.Empty;
            if (_engine.PageCount <= 0) return false;
            int first = _layout.FirstVisiblePage;
            int last = _layout.LastVisiblePage;
            for (int i = first; i <= last; i++)
            {
                RectangleF r = _layout.PageScreenRect(i);
                if (client.X >= r.Left && client.X < r.Right && client.Y >= r.Top && client.Y < r.Bottom)
                {
                    pageIndex = i;
                    // 换算成"页面显示空间"的点坐标（pt）：CharIndexAt/显示变换都以 pt 为单位
                    double zoom = _layout.Zoom > 1e-6 ? _layout.Zoom : 1.0;
                    pagePoint = new PointF((float)((client.X - r.Left) / zoom), (float)((client.Y - r.Top) / zoom));
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 拖选越过视口或落在页面留白时，把指针夹到最近的可见页上；
        /// 这样上下拖到窗口外也能继续扩大选区，而不是停在最后一帧。
        /// </summary>
        private bool HitPageClamped(Point client, out int pageIndex, out PointF pagePoint)
        {
            pageIndex = -1;
            pagePoint = PointF.Empty;
            if (_engine.PageCount <= 0) return false;
            if (HitPage(client, out pageIndex, out pagePoint)) return true;

            int y = client.Y;
            if (y < 0) y = 0;
            int maxY = Math.Max(0, ClientSize.Height - 1);
            if (y > maxY) y = maxY;

            double zoom = _layout.Zoom > 1e-6 ? _layout.Zoom : 1.0;
            int first = _layout.FirstVisiblePage;
            int last = _layout.LastVisiblePage;
            int bestPage = -1;
            double bestScore = double.MaxValue;
            float bestX = 0f, bestY = 0f;
            for (int i = first; i <= last; i++)
            {
                RectangleF r = _layout.PageScreenRect(i);
                if (r.Width <= 0 || r.Height <= 0) continue;
                double dx = 0;
                if (client.X < r.Left) dx = r.Left - client.X;
                else if (client.X >= r.Right) dx = client.X - r.Right + 1;
                double dy = 0;
                if (y < r.Top) dy = r.Top - y;
                else if (y >= r.Bottom) dy = y - r.Bottom + 1;
                double score = dy + dx * 0.5;
                if (score >= bestScore) continue;

                SizeF size = _engine.GetPageSize(i);
                double localX = (client.X - r.Left) / zoom;
                double localY = (y - r.Top) / zoom;
                if (localX < 0) localX = 0;
                if (localX > size.Width) localX = size.Width;
                if (localY < 0) localY = 0;
                if (localY > size.Height) localY = size.Height;
                bestScore = score;
                bestPage = i;
                bestX = (float)localX;
                bestY = (float)localY;
            }
            if (bestPage < 0) return false;
            pageIndex = bestPage;
            pagePoint = new PointF(bestX, bestY);
            return true;
        }

        private void UpdateSelectionFocus(Point client)
        {
            int page;
            PointF point;
            if (!HitPageClamped(client, out page, out point)) return;
            int index = CharIndexAt(page, point);
            if (index < 0) return;
            if (page == _selFocusPage && index == _selFocusChar) return;
            _selFocusPage = page;
            _selFocusChar = index;
            _selectionMoved = true;
            RebuildSelection();
            Invalidate();
        }

        private void UpdateSelectionAutoScroll(Point client)
        {
            if (!_selecting || _layout.SinglePage || _engine.PageCount <= 0)
            {
                StopSelectionAutoScroll();
                return;
            }
            int edge = DpiUtil.Px(36);
            int height = ClientSize.Height;
            if (edge * 2 > height) edge = Math.Max(1, height / 4);
            int direction = 0;
            if (client.Y < edge) direction = -1;
            else if (client.Y > height - edge) direction = 1;
            if (direction == 0)
            {
                StopSelectionAutoScroll();
                return;
            }
            _selScrollDir = direction;
            if (!_selScrollTimer.Enabled) _selScrollTimer.Start();
        }

        private void StopSelectionAutoScroll()
        {
            _selScrollDir = 0;
            if (_selScrollTimer != null && _selScrollTimer.Enabled) _selScrollTimer.Stop();
        }

        private void OnSelectionScrollTick(object sender, EventArgs e)
        {
            if (!_selecting || _layout.SinglePage || _selScrollDir == 0)
            {
                StopSelectionAutoScroll();
                return;
            }
            double before = _layout.ScrollY;
            _layout.ScrollY += _selScrollDir * DpiUtil.Px(16);
            _layout.ClampScroll();
            bool scrolled = Math.Abs(_layout.ScrollY - before) > 0.01;
            if (scrolled)
            {
                _lastScrollTick = Environment.TickCount;
                Invalidate();
            }
            UpdateSelectionFocus(_lastMouse);
            if (!scrolled) StopSelectionAutoScroll();
        }

        private PointF DisplayToPdf(int page, PointF displayPoint)
        {
            // PageTransform.DisplayToPage 已经输出"页面空间：未旋转、y 向上"的坐标，
            // 这里不能再翻一次 y（否则命中测试永远落空）。
            SizeF display = _engine.GetPageSize(page);
            int rotation = _engine.GetRotation(page);
            return PageTransform.DisplayToPage(displayPoint, display, rotation);
        }

        private RectangleF PdfRectToDisplay(int page, RectangleF pdfRect)
        {
            // pdfRect 是页面空间（未旋转、y 向上）的矩形，PageRectToDisplay 一次变换到位；
            // 这里先手动翻转一次再调用会导致二次翻转（0/180 度高亮跑位）。
            SizeF display = _engine.GetPageSize(page);
            int rotation = _engine.GetRotation(page);
            return PageTransform.PageRectToDisplay(pdfRect, display, rotation);
        }

        private int CharIndexAt(int page, PointF displayPoint)
        {
            PointF pdf = DisplayToPdf(page, displayPoint);
            return _engine.GetCharIndexAtPos(page, pdf.X, pdf.Y, 2.0);
        }

        private void BeginSelection(int page, PointF displayPoint, bool doubleClick)
        {
            int index = CharIndexAt(page, displayPoint);
            if (index < 0)
            {
                ClearSelection();
                return;
            }
            if (doubleClick)
            {
                int start, count;
                if (_engine.GetWordRange(page, index, out start, out count) && count > 0)
                {
                    _selAnchorPage = page;
                    _selAnchorChar = start;
                    _selFocusPage = page;
                    _selFocusChar = start + count - 1;
                    _selectionMoved = true;
                    _selecting = false;
                    Capture = false;
                    RebuildSelection();
                    Invalidate();
                    if (_settings.AutoCopySelection) CopySelection();
                    return;
                }
            }
            _selAnchorPage = page;
            _selAnchorChar = index;
            _selFocusPage = page;
            _selFocusChar = index;
            _selecting = true;
            _selectionMoved = false;
            Capture = true;
            RebuildSelection();
            Invalidate();
        }

        private void ClearSelection()
        {
            StopSelectionAutoScroll();
            if (_selAnchorPage < 0 && _selRects.Count == 0) return;
            _selAnchorPage = -1;
            _selAnchorChar = -1;
            _selFocusPage = -1;
            _selFocusChar = -1;
            _selRects.Clear();
            Invalidate();
        }

        private void RebuildSelection()
        {
            _selRects.Clear();
            if (_selAnchorPage < 0 || _selFocusPage < 0) return;

            int pageA = _selAnchorPage, charA = _selAnchorChar;
            int pageB = _selFocusPage, charB = _selFocusChar;
            if (pageA > pageB || (pageA == pageB && charA > charB))
            {
                int tp = pageA; pageA = pageB; pageB = tp;
                int tc = charA; charA = charB; charB = tc;
            }

            for (int page = pageA; page <= pageB; page++)
            {
                int count = _engine.GetCharCount(page);
                if (count <= 0) continue;
                int start = page == pageA ? charA : 0;
                int end = page == pageB ? charB : count - 1;
                if (start < 0) start = 0;
                if (end >= count) end = count - 1;
                if (end < start) continue;
                RectangleF[] rects = _engine.GetSelectionRects(page, start, end - start + 1);
                for (int i = 0; i < rects.Length; i++)
                {
                    SelectionPiece piece = new SelectionPiece();
                    piece.Page = page;
                    piece.Rect = PdfRectToDisplay(page, rects[i]);
                    _selRects.Add(piece);
                }
            }
        }

        private string GetSelectionText()
        {
            if (_selAnchorPage < 0 || _selFocusPage < 0) return "";
            int pageA = _selAnchorPage, charA = _selAnchorChar;
            int pageB = _selFocusPage, charB = _selFocusChar;
            if (pageA > pageB || (pageA == pageB && charA > charB))
            {
                int tp = pageA; pageA = pageB; pageB = tp;
                int tc = charA; charA = charB; charB = tc;
            }

            StringBuilder sb = new StringBuilder();
            for (int page = pageA; page <= pageB; page++)
            {
                int count = _engine.GetCharCount(page);
                if (count <= 0) continue;
                int start = page == pageA ? charA : 0;
                int end = page == pageB ? charB : count - 1;
                if (start < 0) start = 0;
                if (end >= count) end = count - 1;
                if (end < start) continue;
                string text = _engine.GetText(page, start, end - start + 1);
                if (sb.Length > 0) sb.Append("\r\n");
                sb.Append(text);
            }
            return sb.ToString();
        }

        private void CopySelection()
        {
            string text = GetSelectionText();
            if (string.IsNullOrEmpty(text))
            {
                Toast.ShowTip(this, UiStrings.S(UiString.NoSelection));
                return;
            }
            try
            {
                Clipboard.SetText(text);
                Toast.ShowTip(this, UiStrings.F(UiString.CopiedChars, text.Length));
            }
            catch (Exception)
            {
                Toast.ShowTip(this, UiStrings.S(UiString.ClipboardBusy));
            }
        }

        private void SelectCurrentPage()
        {
            if (_engine.PageCount <= 0) return;
            int page = CurrentPageIndex();
            int count = _engine.GetCharCount(page);
            if (count <= 0)
            {
                Toast.ShowTip(this, UiStrings.S(UiString.NoTextOnPage));
                return;
            }
            _selAnchorPage = page;
            _selAnchorChar = 0;
            _selFocusPage = page;
            _selFocusChar = count - 1;
            RebuildSelection();
            Invalidate();
        }

        // ---------------- 全局快捷键状态 ----------------



        private void ApplyScreenshotHotkey(bool enable, bool notify)
        {
            if (_globalKeys == null || !IsHandleCreated) return;
            bool wasEnabled = _globalKeys.ScreenshotHotkeyRegistered;
            bool ok = _globalKeys.SetScreenshotHotkey(enable);
            if (enable && !ok && notify && !wasEnabled)
            {
                Toast.ShowTip(this, UiStrings.S(UiString.HotkeyBusy));
            }
        }

        // ---------------- 文件拖放 ----------------

        private void OnDragEnterFiles(object sender, DragEventArgs e)
        {
            try
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                    SetDragHover(true);
                }
                else
                {
                    e.Effect = DragDropEffects.None;
                    SetDragHover(false);
                }
            }
            catch (Exception)
            {
                e.Effect = DragDropEffects.None;
                SetDragHover(false);
            }
        }

        private void OnDragLeaveFiles(object sender, EventArgs e)
        {
            SetDragHover(false);
        }

        private void OnDragDropFiles(object sender, DragEventArgs e)
        {
            SetDragHover(false);
            try
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) OpenDocument(files[0]);
            }
            catch (Exception)
            {
            }
        }
    }
}
