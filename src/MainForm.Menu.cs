using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using LiteReader.Pdf;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {
        private ContextMenuStrip _contextMenu;

        private void ShowContextMenu(Point clientPoint)
        {
            if (_settings.Borderless && clientPoint.Y >= 0 && clientPoint.Y < StripHeight && IsChromeButton(clientPoint)) return;

            DisposeContextMenu();
            ContextMenuStrip menu = BuildContextMenu();
            _contextMenu = menu;
            _menuOpen = true;
            UpdateGlobalKeyState();
            menu.Closed += delegate
            {
                _menuOpen = false;
                UpdateGlobalKeyState();
                // 不能在 Closed 里同步 Dispose：此刻 ToolStripDropDown 仍在处理本次点击
                // （OnItemClicked -> SetVisibleCore -> ReparentToDropDownOwnerWindow），
                // 同步释放会访问已释放的 ContextMenuStrip 并崩溃。推迟到消息泵空闲后再释放。
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (ReferenceEquals(_contextMenu, menu)) DisposeContextMenu();
                    }));
                }
                catch (Exception)
                {
                    // 窗口已销毁时无需再释放菜单
                }
            };
            menu.Show(this, clientPoint);
        }

        private void DisposeContextMenu()
        {
            ContextMenuStrip menu = _contextMenu;
            _contextMenu = null;
            if (menu == null) return;
            try
            {
                menu.Dispose();
            }
            catch (Exception)
            {
            }
        }

        private static ToolStripMenuItem MenuItem(string text, EventHandler handler)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            if (handler != null) item.Click += handler;
            return item;
        }

        private static ToolStripMenuItem CheckItem(string text, bool isChecked, EventHandler handler)
        {
            ToolStripMenuItem item = MenuItem(text, handler);
            item.Checked = isChecked;
            item.CheckOnClick = false;
            return item;
        }

        private ContextMenuStrip BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = true;   // 保留勾选标记的绘制区域
            menu.Font = Font;
            menu.Renderer = ThemeRenderer.Create(Dark);
            menu.ForeColor = TextColor;
            bool hasDoc = _engine.PageCount > 0;

            menu.Items.Add(MenuItem("打开…    Ctrl+O", delegate { ShowOpenDialog(); }));

            ToolStripMenuItem recent = new ToolStripMenuItem("最近打开");
            bool anyRecent = false;
            for (int i = 0; i < _settings.Recent.Count; i++)
            {
                string path = _settings.Recent[i];
                if (string.IsNullOrEmpty(path)) continue;
                string label = Path.GetFileName(path);
                ToolStripMenuItem entry = MenuItem(label, delegate { OpenDocument(path); });
                entry.ToolTipText = path;
                recent.DropDownItems.Add(entry);
                anyRecent = true;
            }
            if (!anyRecent)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("（暂无）");
                empty.Enabled = false;
                recent.DropDownItems.Add(empty);
            }
            menu.Items.Add(recent);

            ToolStripMenuItem closeDoc = MenuItem("关闭文档    Ctrl+W", delegate { CloseDocument(); });
            closeDoc.Enabled = hasDoc;
            menu.Items.Add(closeDoc);
            menu.Items.Add(new ToolStripSeparator());

            // 连续滚动 / 单页演示互斥：点任意一项都会切到「另一项」；当前项会显示勾选
            ToolStripMenuItem continuous = CheckItem("连续滚动", !_settings.SinglePageMode,
                delegate { if (hasDoc) ToggleMode(); });
            continuous.Enabled = hasDoc;
            menu.Items.Add(continuous);

            ToolStripMenuItem single = CheckItem("单页 / 演示", _settings.SinglePageMode,
                delegate { if (hasDoc) ToggleMode(); });
            single.Enabled = hasDoc;
            menu.Items.Add(single);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem zoom = new ToolStripMenuItem("缩放");
            ToolStripMenuItem fitWidth = CheckItem("适合宽度",
                !_settings.SinglePageMode && _layout.ZoomMode == PageLayout.ZoomModeFitWidth,
                delegate { SetZoomPreset(PageLayout.ZoomModeFitWidth); });
            ToolStripMenuItem fitPage = CheckItem("适合页面",
                _settings.SinglePageMode || (!_settings.SinglePageMode && _layout.ZoomMode == PageLayout.ZoomModeFitPage),
                delegate { SetZoomPreset(PageLayout.ZoomModeFitPage); });
            ToolStripMenuItem actual = MenuItem("实际大小 (100%)", delegate
            {
                SetZoom(1.0, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
            });
            fitWidth.Enabled = hasDoc && !_settings.SinglePageMode;
            fitPage.Enabled = hasDoc && _settings.SinglePageMode;
            actual.Enabled = hasDoc && !_settings.SinglePageMode;
            zoom.DropDownItems.Add(fitWidth);
            zoom.DropDownItems.Add(fitPage);
            zoom.DropDownItems.Add(actual);
            zoom.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem zoomIn = MenuItem("放大    Ctrl++", delegate { ZoomIn(); });
            ToolStripMenuItem zoomOut = MenuItem("缩小    Ctrl+-", delegate { ZoomOut(); });
            zoomIn.Enabled = hasDoc && !_settings.SinglePageMode;
            zoomOut.Enabled = hasDoc && !_settings.SinglePageMode;
            zoom.DropDownItems.Add(zoomIn);
            zoom.DropDownItems.Add(zoomOut);
            menu.Items.Add(zoom);

            ToolStripMenuItem window = new ToolStripMenuItem("窗口");
            window.DropDownItems.Add(CheckItem("置顶", TopMost, delegate { ToggleTopMost(); }));
            window.DropDownItems.Add(CheckItem("无边框", _settings.Borderless, delegate { ToggleBorderless(); }));
            window.DropDownItems.Add(CheckItem("窗口比例跟随页面", _settings.FollowPageAspect, delegate { ToggleFollowAspect(); }));
            window.DropDownItems.Add(CheckItem("锁定窗口比例", _settings.LockAspect, delegate { ToggleLockAspect(); }));
            window.DropDownItems.Add(new ToolStripSeparator());
            window.DropDownItems.Add(MenuItem("全屏    F11", delegate { ToggleFullscreen(); }));
            window.DropDownItems.Add(MenuItem("最小化", delegate { WindowState = FormWindowState.Minimized; }));
            window.DropDownItems.Add(MenuItem("关闭窗口", delegate { Close(); }));
            menu.Items.Add(window);

            ToolStripMenuItem global = new ToolStripMenuItem("全局快捷键");
            global.DropDownItems.Add(CheckItem("方向键翻页（全局）", _settings.GlobalArrows, delegate { ToggleGlobalArrows(); }));
            global.DropDownItems.Add(CheckItem("Ctrl+Q 截图（全局）", _settings.GlobalScreenshot, delegate { ToggleGlobalScreenshot(); }));
            if (!_globalKeys.HookInstalled)
            {
                ToolStripMenuItem note = new ToolStripMenuItem("（键盘钩子安装失败，方向键仅窗口内生效）");
                note.Enabled = false;
                global.DropDownItems.Add(new ToolStripSeparator());
                global.DropDownItems.Add(note);
            }
            menu.Items.Add(global);

            ToolStripMenuItem settings = new ToolStripMenuItem("设置");
            ToolStripMenuItem theme = new ToolStripMenuItem("主题");
            theme.DropDownItems.Add(ThemeItem("日间模式", "light"));
            theme.DropDownItems.Add(ThemeItem("暗黑模式", "dark"));
            theme.DropDownItems.Add(ThemeItem("跟随系统", "auto"));
            settings.DropDownItems.Add(theme);
            settings.DropDownItems.Add(CheckItem("启动时自动打开上次的文件", _settings.OpenLastOnStart,
                delegate { ToggleOpenLastOnStart(); }));
            menu.Items.Add(settings);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem copy = MenuItem("复制选区    Ctrl+C", delegate { CopySelection(); });
            copy.Enabled = hasDoc && _selRects.Count > 0;
            menu.Items.Add(copy);

            ToolStripMenuItem screenshot = MenuItem("截图（页面区域）    Ctrl+Q", delegate { TakeScreenshot(); });
            screenshot.Enabled = hasDoc;
            menu.Items.Add(screenshot);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(MenuItem("关于 LiteReader", delegate { ShowAbout(); }));
            menu.Items.Add(MenuItem("退出", delegate { Close(); }));
            return menu;
        }

        private ToolStripMenuItem ThemeItem(string text, string value)
        {
            return CheckItem(text, _settings.Theme == value, delegate { SetTheme(value); });
        }

        private void ShowAbout()
        {
            using (AboutDialog dialog = new AboutDialog(Dark, BackgroundColor, TextColor, DimTextColor, AccentColor))
            {
                dialog.ShowDialog(this);
            }
        }
    }
}
