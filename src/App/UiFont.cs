using System;
using System.Drawing;

namespace LiteReader.App
{
    /// <summary>
    /// 按界面语言挑字体：简体用微软雅黑 UI，繁体用微软正黑体 UI，英文用 Segoe UI。
    /// 每个候选族都做存在性检查并逐级回落，避免缺少语言包时界面出现方框。
    /// </summary>
    internal static class UiFont
    {
        private static string _family;

        /// <summary>当前语言对应的字体族名。</summary>
        public static string Family
        {
            get
            {
                if (_family == null) _family = Resolve();
                return _family;
            }
        }

        /// <summary>按当前语言创建字体。</summary>
        public static Font Create(float size, FontStyle style)
        {
            return new Font(Family, size, style, GraphicsUnit.Point);
        }

        /// <summary>语言切换后调用，让下次取字体重新选择字体族。</summary>
        public static void Reset()
        {
            _family = null;
        }

        private static string Resolve()
        {
            switch (UiStrings.Language)
            {
                case UiLanguage.ZhTW:
                    return Pick(new string[] { "Microsoft JhengHei UI", "Microsoft JhengHei",
                                               "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" });
                case UiLanguage.En:
                    return Pick(new string[] { "Segoe UI", "Microsoft YaHei UI", "Microsoft YaHei" });
                default:
                    return Pick(new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" });
            }
        }

        private static string Pick(string[] families)
        {
            for (int i = 0; i < families.Length; i++)
            {
                if (Exists(families[i])) return families[i];
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        private static bool Exists(string name)
        {
            try
            {
                using (FontFamily family = new FontFamily(name))
                {
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
