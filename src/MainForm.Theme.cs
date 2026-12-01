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
            _settings.Theme = theme;
            _settings.Save();
            ApplyTheme();
            string label = theme == "light" ? "日间模式" : (theme == "dark" ? "暗黑模式" : "跟随系统");
            Toast.ShowTip(this, "主题：" + label);
        }

        private void ToggleOpenLastOnStart()
        {
            _settings.OpenLastOnStart = !_settings.OpenLastOnStart;
            _settings.Save();
            Toast.ShowTip(this, _settings.OpenLastOnStart ? "启动时自动打开上次的文件" : "启动时显示首页");
        }
    }
}
