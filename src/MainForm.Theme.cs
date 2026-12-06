using System;
using System.Windows.Forms;
using LiteReader.App;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {
        /// <summary>应用当前主题（背景色、标题栏、菜单）。</summary>
        private void ApplyTheme()
        {
            BackColor = BackgroundColor;
            ApplyTitleBarTheme();
            DisposeContextMenu();   // 旧菜单用旧配色创建，下次右键会按新主题重建
            Invalidate();
        }

        private void ApplyTitleBarTheme()
        {
            if (!IsHandleCreated) return;
            WindowFx.ApplyDarkTitleBar(Handle, Dark);
        }

        private void SetTheme(string theme)
        {
            if (theme != "light" && theme != "dark") theme = "auto";
            _themeBeforeOverride = null;   // 用户主动选过主题后，命令行覆盖不再回滚
            _settings.Theme = theme;
            if (theme == "auto") SystemTheme.Invalidate();
            _settings.Save();
            ApplyTheme();
            string label = UiStrings.S(theme == "light" ? UiString.ThemeLight : (theme == "dark" ? UiString.ThemeDark : UiString.FollowSystem));
            Toast.ShowTip(this, UiStrings.F(UiString.ThemeTip, label));
        }

        private void ToggleOpenLastOnStart()
        {
            _settings.OpenLastOnStart = !_settings.OpenLastOnStart;
            _settings.Save();
            Toast.ShowTip(this, UiStrings.S(_settings.OpenLastOnStart ? UiString.OpenLastOnStart : UiString.ShowHomeOnStart));
        }

        private void ToggleRestoreLastPage()
        {
            _settings.RestoreLastPage = !_settings.RestoreLastPage;
            _settings.Save();
            Toast.ShowTip(this, UiStrings.S(_settings.RestoreLastPage ? UiString.RestoreLastPageOn : UiString.RestoreLastPageOff));
        }
    }
}
