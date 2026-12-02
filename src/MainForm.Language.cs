using System;
using System.Collections.Generic;
using System.Drawing;
using LiteReader.App;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {
        /// <summary>切语言时不立刻释放旧字体（菜单可能还开着并在用），统一在窗口关闭时释放。</summary>
        private readonly List<Font> _retiredFonts = new List<Font>();

        /// <summary>启动时按配置应用界面语言：必须在创建字体、菜单、首页缓存之前调用。</summary>
        private void InitializeLanguage()
        {
            UiStrings.SetLanguage(UiLanguageUtil.Resolve(_settings.Language));
            UiFont.Reset();
            Font = UiFont.Create(9f, FontStyle.Regular);
        }

        /// <summary>
        /// 切换界面语言。首页、标题、提示立即按新语言重绘；右键菜单每次打开都会重建，
        /// 所以下一次右键就是新语言。已打开的对话框不做重排，下次打开生效。
        /// </summary>
        private void SetLanguage(string setting)
        {
            _settings.Language = setting;
            _settings.Save();

            UiLanguage language = UiLanguageUtil.Resolve(setting);
            UiStrings.SetLanguage(language);
            UiFont.Reset();

            Font next = UiFont.Create(9f, FontStyle.Regular);
            Font old = Font;
            Font = next;
            if (old != null) _retiredFonts.Add(old);

            // 首页字体是按旧字体族缓存的，必须清掉让它按新语言重建
            DisposeHomeFonts();
            UpdateTitle();
            Invalidate(true);
            Toast.ShowTip(this, UiStrings.F(UiString.LanguageTip, LanguageName(language)));
        }

        private static string LanguageName(UiLanguage language)
        {
            switch (language)
            {
                case UiLanguage.ZhTW: return UiStrings.S(UiString.LanguageZhTW);
                case UiLanguage.En: return UiStrings.S(UiString.LanguageEn);
                default: return UiStrings.S(UiString.LanguageZhCN);
            }
        }

        private void DisposeRetiredFonts()
        {
            for (int i = 0; i < _retiredFonts.Count; i++)
            {
                try
                {
                    _retiredFonts[i].Dispose();
                }
                catch (Exception)
                {
                }
            }
            _retiredFonts.Clear();
        }
    }
}
