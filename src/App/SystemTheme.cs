using System;
using Microsoft.Win32;

namespace LiteReader.App
{
    /// <summary>读取 Windows「应用模式」设置，用于主题的「跟随系统」选项。</summary>
    internal static class SystemTheme
    {
        private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        /// <summary>系统当前是否为深色应用模式（读取失败时按浅色处理）。</summary>
        public static bool IsDark()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("AppsUseLightTheme");
                        if (value is int)
                        {
                            return (int)value == 0;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 读不到注册表时按浅色处理
            }
            return false;
        }
    }
}
