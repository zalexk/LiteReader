using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using LiteReader.App;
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
            menu.Closed += delegate
            {
                _menuOpen = false;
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

            menu.Items.Add(MenuItem(UiStrings.S(UiString.MenuOpen), delegate { ShowOpenDialog(); }));

            ToolStripMenuItem recent = new ToolStripMenuItem(UiStrings.S(UiString.HomeRecent));
            bool anyRecent = false;
            for (int i = 0; i < _settings.Recent.Count; i++)
            {
                string path = _settings.Recent[i];
                if (string.IsNullOrEmpty(path)) continue;
                string label = Path.GetFileName(path);
                ToolStripMenuItem entry = MenuItem(label, delegate { OpenRecentEntry(path); });
                entry.ToolTipText = path;
                recent.DropDownItems.Add(entry);
                anyRecent = true;
            }
            if (!anyRecent)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem(UiStrings.S(UiString.MenuNoRecent));
                empty.Enabled = false;
                recent.DropDownItems.Add(empty);
            }
            menu.Items.Add(recent);

            ToolStripMenuItem closeDoc = MenuItem(UiStrings.S(UiString.MenuCloseDoc), delegate { CloseDocument(); });
            closeDoc.Enabled = hasDoc;
            menu.Items.Add(closeDoc);
            menu.Items.Add(new ToolStripSeparator());

            // 连续滚动 / 单页演示互斥：点任意一项都会切到「另一项」；当前项会显示勾选
            ToolStripMenuItem continuous = CheckItem(UiStrings.S(UiString.MenuContinuous), !_settings.SinglePageMode,
                delegate { if (hasDoc) ToggleMode(); });
            continuous.Enabled = hasDoc;
            menu.Items.Add(continuous);

            ToolStripMenuItem single = CheckItem(UiStrings.S(UiString.MenuSingle), _settings.SinglePageMode,
                delegate { if (hasDoc) ToggleMode(); });
            single.Enabled = hasDoc;
            menu.Items.Add(single);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem zoom = new ToolStripMenuItem(UiStrings.S(UiString.Zoom));
            ToolStripMenuItem fitWidth = CheckItem(UiStrings.S(UiString.MenuFitWidth),
                !_settings.SinglePageMode && _layout.ZoomMode == PageLayout.ZoomModeFitWidth,
                delegate { SetZoomPreset(PageLayout.ZoomModeFitWidth); });
            ToolStripMenuItem fitPage = CheckItem(UiStrings.S(UiString.MenuFitPage),
                _settings.SinglePageMode || (!_settings.SinglePageMode && _layout.ZoomMode == PageLayout.ZoomModeFitPage),
                delegate { SetZoomPreset(PageLayout.ZoomModeFitPage); });
            ToolStripMenuItem actual = MenuItem(UiStrings.S(UiString.MenuActualSize), delegate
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
            ToolStripMenuItem zoomIn = MenuItem(UiStrings.S(UiString.MenuZoomIn), delegate { ZoomIn(); });
            ToolStripMenuItem zoomOut = MenuItem(UiStrings.S(UiString.MenuZoomOut), delegate { ZoomOut(); });
            zoomIn.Enabled = hasDoc && !_settings.SinglePageMode;
            zoomOut.Enabled = hasDoc && !_settings.SinglePageMode;
            zoom.DropDownItems.Add(zoomIn);
            zoom.DropDownItems.Add(zoomOut);
            menu.Items.Add(zoom);

            ToolStripMenuItem window = new ToolStripMenuItem(UiStrings.S(UiString.MenuWindow));
            window.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuAlwaysOnTop), TopMost, delegate { ToggleTopMost(); }));
            window.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuBorderless), _settings.Borderless, delegate { ToggleBorderless(); }));
            // 两项比例设置只对单页演示生效：连续滚动下窗口自由缩放，置灰避免误以为能锁
            ToolStripMenuItem followAspect = CheckItem(UiStrings.S(UiString.MenuFollowAspect), _settings.FollowPageAspect, delegate { ToggleFollowAspect(); });
            followAspect.Enabled = hasDoc && _settings.SinglePageMode;
            window.DropDownItems.Add(followAspect);
            ToolStripMenuItem lockAspect = CheckItem(UiStrings.S(UiString.MenuLockAspect), _settings.LockAspect, delegate { ToggleLockAspect(); });
            lockAspect.Enabled = hasDoc && _settings.SinglePageMode;
            window.DropDownItems.Add(lockAspect);
            window.DropDownItems.Add(new ToolStripSeparator());
            window.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuFullscreen), _fullscreen, delegate { ToggleFullscreen(); }));
            window.DropDownItems.Add(MenuItem(UiStrings.S(UiString.MenuMinimize), delegate { WindowState = FormWindowState.Minimized; }));
            window.DropDownItems.Add(MenuItem(UiStrings.S(UiString.MenuCloseWindow), delegate { Close(); }));
            menu.Items.Add(window);

            ToolStripMenuItem global = new ToolStripMenuItem(UiStrings.S(UiString.MenuGlobalKeys));
            global.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuGlobalScreenshot), _settings.GlobalScreenshot, delegate { ToggleGlobalScreenshot(); }));
            menu.Items.Add(global);

            ToolStripMenuItem settings = new ToolStripMenuItem(UiStrings.S(UiString.MenuSettings));
            ToolStripMenuItem theme = new ToolStripMenuItem(UiStrings.S(UiString.MenuTheme));
            theme.DropDownItems.Add(ThemeItem(UiStrings.S(UiString.ThemeLight), "light"));
            theme.DropDownItems.Add(ThemeItem(UiStrings.S(UiString.ThemeDark), "dark"));
            theme.DropDownItems.Add(ThemeItem(UiStrings.S(UiString.FollowSystem), "auto"));
            settings.DropDownItems.Add(theme);

            // 语言：auto 跟着系统走，其余三项显式指定；语言名用各自母语写法
            ToolStripMenuItem language = new ToolStripMenuItem(UiStrings.S(UiString.MenuLanguage));
            language.DropDownItems.Add(CheckItem(UiStrings.S(UiString.FollowSystem), IsLanguageSetting("auto"),
                delegate { SetLanguage("auto"); }));
            language.DropDownItems.Add(new ToolStripSeparator());
            language.DropDownItems.Add(CheckItem(UiStrings.S(UiString.LanguageZhCN), IsLanguageSetting("zh-cn"),
                delegate { SetLanguage("zh-cn"); }));
            language.DropDownItems.Add(CheckItem(UiStrings.S(UiString.LanguageZhTW), IsLanguageSetting("zh-tw"),
                delegate { SetLanguage("zh-tw"); }));
            language.DropDownItems.Add(CheckItem(UiStrings.S(UiString.LanguageEn), IsLanguageSetting("en"),
                delegate { SetLanguage("en"); }));
            settings.DropDownItems.Add(language);

            settings.DropDownItems.Add(CheckItem(UiStrings.S(UiString.OpenLastOnStart), _settings.OpenLastOnStart,
                delegate { ToggleOpenLastOnStart(); }));
            settings.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuRestoreLastPage), _settings.RestoreLastPage,
                delegate { ToggleRestoreLastPage(); }));
            settings.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuAutoCopy), _settings.AutoCopySelection,
                delegate { ToggleAutoCopySelection(); }));
            settings.DropDownItems.Add(new ToolStripSeparator());
            settings.DropDownItems.Add(CheckItem(UiStrings.S(UiString.MenuAutoCheckUpdate), _settings.AutoCheckUpdate,
                delegate { ToggleAutoCheckUpdate(); }));
            menu.Items.Add(settings);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem copy = MenuItem(UiStrings.S(UiString.MenuCopy), delegate { CopySelection(); });
            copy.Enabled = hasDoc && _selRects.Count > 0;
            menu.Items.Add(copy);

            ToolStripMenuItem screenshot = MenuItem(UiStrings.S(UiString.MenuScreenshot), delegate { TakeScreenshot(); });
            screenshot.Enabled = hasDoc;
            menu.Items.Add(screenshot);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(MenuItem(UiStrings.S(UiString.MenuCheckUpdate), delegate { CheckForUpdates(); }));
            menu.Items.Add(MenuItem(UiStrings.S(UiString.MenuAbout), delegate { ShowAbout(); }));
            menu.Items.Add(MenuItem(UiStrings.S(UiString.MenuExit), delegate { Close(); }));
            return menu;
        }

        private ToolStripMenuItem ThemeItem(string text, string value)
        {
            return CheckItem(text, _settings.Theme == value, delegate { SetTheme(value); });
        }

        private bool IsLanguageSetting(string value)
        {
            string current = string.IsNullOrEmpty(_settings.Language) ? "auto" : _settings.Language;
            return string.Equals(current, value, StringComparison.OrdinalIgnoreCase);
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
