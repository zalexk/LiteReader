using System;
using System.Collections.Generic;
using System.Globalization;

namespace LiteReader.App
{
    /// <summary>界面语言。数值同时是文案表下标，不要随意调整顺序。</summary>
    internal enum UiLanguage
    {
        ZhCN = 0,
        ZhTW = 1,
        En = 2
    }

    /// <summary>
    /// 界面文案 ID。新增文案必须同时补齐三种语言；漏填时界面会显示枚举名，
    /// 而不是空白，便于在自测时一眼发现。
    /// </summary>
    internal enum UiString
    {
        // ---- 通用 ----
        Ok,
        Cancel,
        FollowSystem,
        Fullscreen,
        Zoom,
        OpenPdf,
        ExitFullscreen,

        // ---- 打开 / 关闭 ----
        OpenPdfFilter,
        FileNotFound,
        OpenFailed,
        PdfNoPages,

        // ---- 模式 / 窗口提示 ----
        SinglePageModeTip,
        ContinuousModeTip,
        AspectLocked,
        AspectFree,
        WindowPinned,
        WindowUnpinned,
        BorderlessMode,
        SystemBorderMode,
        FollowAspectOn,
        FollowAspectOff,
        GlobalScreenshotOn,
        GlobalScreenshotOff,
        AutoCopyOn,
        AutoCopyOff,

        // ---- 截图 / 选区 ----
        ScreenshotNeedDoc,
        ScreenshotNoArea,
        ScreenshotCopied,
        ClipboardBusy,
        NoSelection,
        CopiedChars,
        NoTextOnPage,
        HotkeyBusy,

        // ---- 首页 ----
        HomeTagline,
        HomeRecent,
        HomeEmpty,
        HomeRecentError,
        HomeDropHint,
        RecentRemoved,
        HomeRecentMissing,
        RecentMissingPrompt,

        // ---- 右键菜单 ----
        MenuOpen,
        MenuNoRecent,
        MenuCloseDoc,
        MenuContinuous,
        MenuSingle,
        MenuFitWidth,
        MenuFitPage,
        MenuActualSize,
        MenuZoomIn,
        MenuZoomOut,
        MenuWindow,
        MenuAlwaysOnTop,
        MenuBorderless,
        MenuFollowAspect,
        MenuLockAspect,
        MenuFullscreen,
        MenuMinimize,
        MenuCloseWindow,
        MenuGlobalKeys,
        MenuGlobalScreenshot,
        MenuSettings,
        MenuTheme,
        ThemeLight,
        ThemeDark,
        OpenLastOnStart,
        ShowHomeOnStart,
        MenuRestoreLastPage,
        RestoreLastPageOn,
        RestoreLastPageOff,
        MenuAutoCopy,
        MenuCopy,
        MenuScreenshot,
        MenuAbout,
        MenuExit,
        MenuLanguage,
        LanguageZhCN,
        LanguageZhTW,
        LanguageEn,
        LanguageTip,
        ThemeTip,

        // ---- 关于对话框 ----
        AboutTitle,
        AboutIntro1,
        AboutIntro2,
        AboutIntro3,
        AboutSection,
        AboutFooter,
        AboutKeyRightClick,
        AboutDescMenu,
        AboutKeyDoubleClick,
        AboutDescSelectWord,
        AboutKeyCtrlWheel,
        AboutKeyTopStrip,
        AboutKeyOpen,
        AboutKeyMode,
        AboutKeyPaging,
        AboutKeyScreenshot,
        AboutKeyFullscreen,
        AboutKeyEscape,
        AboutDescDragWindow,
        AboutDescToggleMode,
        AboutDescPaging,
        AboutDescScreenshot,

        // ---- 检查更新 ----
        MenuCheckUpdate,
        MenuAutoCheckUpdate,
        AutoCheckUpdateOn,
        AutoCheckUpdateOff,
        CheckingUpdate,
        UpdateUpToDate,
        UpdateFailed,
        UpdateOpenFailed,
        UpdateAvailableTitle,
        UpdateAvailableVersion,
        UpdateAvailableBody,
        UpdateOpenPage,
        UpdateLater,
        UpdateFoundPending,
        UpdateExitBody,
        UpdateExitOpen,
        UpdateExitSkip,
        UpdateErrorTimeout,
        UpdateErrorConnect,
        UpdateErrorHttp,
        UpdateErrorResponse,
        UpdateErrorNoRelease,
        UpdateErrorVersion,

        // ---- 密码框 ----
        PasswordTitle,
        PasswordPrompt,

        // ---- 启动 / 资源错误 ----
        FatalHeader,
        UnknownError,
        EngineMissing,
        EngineInflateFailed,
        EngineNoDir,
        EngineLoadFailed,
        EngineInitFailed,

        // ---- PDF 引擎错误 ----
        EngineTimeout,
        DocNoPages,
        OpenFileFailed,
        OpenDamaged,
        PasswordRequired,
        PasswordTooMany,
        UnsupportedSecurity,
        PageNotFound,
        OpenCodeFailed,

        // ---- 配置文件 ----
        SettingsHeader
    }

    /// <summary>
    /// 三语文案表。刻意不用 .resx / 卫星程序集：发布物只有一个 exe，
    /// 文案编译进程序集最省事，也不给 csc 增加额外构建步骤。
    /// </summary>
    internal static class UiStrings
    {
        private static readonly Dictionary<UiString, string[]> Table = new Dictionary<UiString, string[]>();
        private static UiLanguage _language = UiLanguage.ZhCN;

        static UiStrings()
        {
            // ---------------- 通用 ----------------
            Add(UiString.Ok, "确定", "確定", "OK");
            Add(UiString.Cancel, "取消", "取消", "Cancel");
            Add(UiString.FollowSystem, "跟随系统", "跟隨系統", "Follow system");
            Add(UiString.Fullscreen, "全屏", "全螢幕", "Full screen");
            Add(UiString.Zoom, "缩放", "縮放", "Zoom");
            Add(UiString.OpenPdf, "打开 PDF", "開啟 PDF", "Open PDF");
            Add(UiString.ExitFullscreen, "退出全屏", "結束全螢幕", "Exit full screen");

            // ---------------- 打开 / 关闭 ----------------
            Add(UiString.OpenPdfFilter, "PDF 文件 (*.pdf)|*.pdf|所有文件 (*.*)|*.*",
                "PDF 檔案 (*.pdf)|*.pdf|所有檔案 (*.*)|*.*",
                "PDF files (*.pdf)|*.pdf|All files (*.*)|*.*");
            Add(UiString.FileNotFound, "文件不存在：{0}", "檔案不存在：{0}", "File not found: {0}");
            Add(UiString.OpenFailed, "打开失败：{0}", "開啟失敗：{0}", "Open failed: {0}");
            Add(UiString.PdfNoPages, "这个 PDF 没有页面", "這個 PDF 沒有頁面", "This PDF has no pages");

            // ---------------- 模式 / 窗口提示 ----------------
            Add(UiString.SinglePageModeTip, "单页模式（滚轮 / 方向键翻页）",
                "單頁模式（滾輪 / 方向鍵翻頁）", "Single-page mode (wheel / arrow keys)");
            Add(UiString.ContinuousModeTip, "连续滚动模式", "連續捲動模式", "Continuous scroll mode");
            Add(UiString.AspectLocked, "窗口比例：锁定", "視窗比例：鎖定", "Window aspect: locked");
            Add(UiString.AspectFree, "窗口比例：自由", "視窗比例：自由", "Window aspect: free");
            Add(UiString.WindowPinned, "窗口已置顶", "視窗已置頂", "Window pinned on top");
            Add(UiString.WindowUnpinned, "已取消置顶", "已取消置頂", "Window unpinned");
            Add(UiString.BorderlessMode, "无边框模式", "無邊框模式", "Borderless mode");
            Add(UiString.SystemBorderMode, "系统边框模式", "系統邊框模式", "System border mode");
            Add(UiString.FollowAspectOn, "窗口比例跟随页面：开", "視窗比例跟隨頁面：開", "Fit window to page: on");
            Add(UiString.FollowAspectOff, "窗口比例跟随页面：关", "視窗比例跟隨頁面：關", "Fit window to page: off");
            Add(UiString.GlobalScreenshotOn, "全局 Ctrl+Q 截图：开", "全域 Ctrl+Q 截圖：開", "Global Ctrl+Q screenshot: on");
            Add(UiString.GlobalScreenshotOff, "全局 Ctrl+Q 截图：关", "全域 Ctrl+Q 截圖：關", "Global Ctrl+Q screenshot: off");
            Add(UiString.AutoCopyOn, "选中后自动复制：开（划完即写入剪贴板）",
                "選取後自動複製：開（選完即寫入剪貼簿）", "Auto-copy on selection: on (copies as you finish)");
            Add(UiString.AutoCopyOff, "选中后自动复制：关（划完按 Ctrl+C 复制）",
                "選取後自動複製：關（選完按 Ctrl+C 複製）", "Auto-copy on selection: off (press Ctrl+C after selecting)");

            // ---------------- 截图 / 选区 ----------------
            Add(UiString.ScreenshotNeedDoc, "请先打开 PDF 再截图", "請先開啟 PDF 再截圖", "Open a PDF before taking a screenshot");
            Add(UiString.ScreenshotNoArea, "当前没有可见的页面区域", "目前沒有可見的頁面區域", "No visible page area");
            Add(UiString.ScreenshotCopied, "已复制页面区域 {0}×{1} 到剪贴板",
                "已複製頁面區域 {0}×{1} 到剪貼簿", "Copied page area {0}×{1} to the clipboard");
            Add(UiString.ClipboardBusy, "复制失败：剪贴板被其他程序占用",
                "複製失敗：剪貼簿被其他程式占用", "Copy failed: the clipboard is in use by another program");
            Add(UiString.NoSelection, "没有选中文字", "沒有選取文字", "No text selected");
            Add(UiString.CopiedChars, "已复制 {0} 个字符到剪贴板",
                "已複製 {0} 個字元到剪貼簿", "Copied {0} characters to the clipboard");
            Add(UiString.NoTextOnPage, "本页没有可复制的文字（可能是扫描件）",
                "本頁沒有可複製的文字（可能是掃描檔）", "This page has no copyable text (it may be a scan)");
            Add(UiString.HotkeyBusy, "Ctrl+Q 已被其他程序占用，仅窗口内可用",
                "Ctrl+Q 已被其他程式占用，僅視窗內可用", "Ctrl+Q is taken by another program; it only works in this window");

            // ---------------- 首页 ----------------
            Add(UiString.HomeTagline, "轻量 PDF 阅读器　·　拖入文件即可打开",
                "輕量 PDF 閱讀器　·　拖曳檔案即可開啟", "Lightweight PDF reader · Drop a file to open");
            Add(UiString.HomeRecent, "最近打开", "最近開啟", "Recent");
            Add(UiString.HomeEmpty, "还没有打开过文件", "還沒有開啟過檔案", "No files opened yet");
            Add(UiString.HomeRecentError, "最近打开记录暂时无法显示", "最近開啟記錄暫時無法顯示", "Recent files can't be shown right now");
            Add(UiString.HomeDropHint, "松开以打开 PDF", "放開以開啟 PDF", "Release to open the PDF");
            Add(UiString.RecentRemoved, "已从最近打开中移除：{0}", "已從最近開啟中移除：{0}", "Removed from recent: {0}");
            Add(UiString.HomeRecentMissing, "已删除或移动", "已刪除或移動", "Deleted or moved");
            Add(UiString.RecentMissingPrompt,
                "文件已被删除或移动，无法打开：\n{0}\n\n是否从「最近打开」中移除该记录？",
                "檔案已被刪除或移動，無法開啟：\n{0}\n\n是否要從「最近開啟」中移除該記錄？",
                "This file has been deleted or moved and can't be opened:\n{0}\n\nRemove it from Recent files?");

            // ---------------- 右键菜单 ----------------
            Add(UiString.MenuOpen, "打开…    Ctrl+O", "開啟…    Ctrl+O", "Open…    Ctrl+O");
            Add(UiString.MenuNoRecent, "（暂无）", "（無）", "(none)");
            Add(UiString.MenuCloseDoc, "关闭文档    Ctrl+W", "關閉文件    Ctrl+W", "Close document    Ctrl+W");
            Add(UiString.MenuContinuous, "连续滚动", "連續捲動", "Continuous scroll");
            Add(UiString.MenuSingle, "单页 / 演示", "單頁 / 簡報", "Single page / Presentation");
            Add(UiString.MenuFitWidth, "适合宽度", "符合寬度", "Fit width");
            Add(UiString.MenuFitPage, "适合页面", "符合頁面", "Fit page");
            Add(UiString.MenuActualSize, "实际大小 (100%)", "實際大小 (100%)", "Actual size (100%)");
            Add(UiString.MenuZoomIn, "放大    Ctrl++", "放大    Ctrl++", "Zoom in    Ctrl++");
            Add(UiString.MenuZoomOut, "缩小    Ctrl+-", "縮小    Ctrl+-", "Zoom out    Ctrl+-");
            Add(UiString.MenuWindow, "窗口", "視窗", "Window");
            Add(UiString.MenuAlwaysOnTop, "置顶", "置頂", "Always on top");
            Add(UiString.MenuBorderless, "无边框", "無邊框", "Borderless");
            Add(UiString.MenuFollowAspect, "窗口比例跟随页面", "視窗比例跟隨頁面", "Fit window to page");
            Add(UiString.MenuLockAspect, "锁定窗口比例", "鎖定視窗比例", "Lock window aspect");
            Add(UiString.MenuFullscreen, "全屏    F11", "全螢幕    F11", "Full screen    F11");
            Add(UiString.MenuMinimize, "最小化", "最小化", "Minimize");
            Add(UiString.MenuCloseWindow, "关闭窗口", "關閉視窗", "Close window");
            Add(UiString.MenuGlobalKeys, "全局快捷键", "全域快速鍵", "Global shortcuts");
            Add(UiString.MenuGlobalScreenshot, "Ctrl+Q 截图（全局）", "Ctrl+Q 截圖（全域）", "Ctrl+Q screenshot (global)");
            Add(UiString.MenuSettings, "设置", "設定", "Settings");
            Add(UiString.MenuTheme, "主题", "主題", "Theme");
            Add(UiString.ThemeLight, "日间模式", "淺色模式", "Light");
            Add(UiString.ThemeDark, "暗黑模式", "深色模式", "Dark");
            Add(UiString.OpenLastOnStart, "启动时自动打开上次的文件", "啟動時自動開啟上次的檔案", "Open the last file on startup");
            Add(UiString.ShowHomeOnStart, "启动时显示首页", "啟動時顯示首頁", "Show home on startup");
            Add(UiString.MenuRestoreLastPage, "打开时回到上次阅读页", "開啟時回到上次閱讀頁", "Resume last reading page");
            Add(UiString.RestoreLastPageOn, "打开文件时回到上次阅读页：开",
                "開啟檔案時回到上次閱讀頁：開", "Resume last reading page: on");
            Add(UiString.RestoreLastPageOff, "打开文件时回到上次阅读页：关",
                "開啟檔案時回到上次閱讀頁：關", "Resume last reading page: off");
            Add(UiString.MenuAutoCopy, "选中文字后自动复制", "選取文字後自動複製", "Auto-copy selected text");
            Add(UiString.MenuCopy, "复制选区    Ctrl+C", "複製選取區    Ctrl+C", "Copy selection    Ctrl+C");
            Add(UiString.MenuScreenshot, "截图（页面区域）    Ctrl+Q", "截圖（頁面區域）    Ctrl+Q", "Screenshot (page area)    Ctrl+Q");
            Add(UiString.MenuAbout, "关于 LiteReader", "關於 LiteReader", "About LiteReader");
            Add(UiString.MenuExit, "退出", "結束", "Exit");
            Add(UiString.MenuLanguage, "语言", "語言", "Language");
            // 语言名用各自母语写法，切换菜单里一眼能认出
            Add(UiString.LanguageZhCN, "简体中文", "简体中文", "简体中文");
            Add(UiString.LanguageZhTW, "繁體中文", "繁體中文", "繁體中文");
            Add(UiString.LanguageEn, "English", "English", "English");
            Add(UiString.LanguageTip, "语言：{0}", "語言：{0}", "Language: {0}");
            Add(UiString.ThemeTip, "主题：{0}", "主題：{0}", "Theme: {0}");

            // ---------------- 关于对话框 ----------------
            Add(UiString.AboutTitle, "关于 LiteReader", "關於 LiteReader", "About LiteReader");
            Add(UiString.AboutIntro1, "轻量、便携、无边框的 PDF 阅读器",
                "輕量、可攜、無邊框的 PDF 閱讀器", "A lightweight, portable, borderless PDF reader");
            Add(UiString.AboutIntro2, "单文件 exe，不写注册表，设置保存在 exe 同目录",
                "單一 exe，不寫入登錄檔，設定儲存在 exe 同目錄", "Single exe, no registry writes; settings live next to the exe");
            Add(UiString.AboutIntro3, "渲染引擎：pdfium（BSD-3-Clause，内置在 exe 中）",
                "渲染引擎：pdfium（BSD-3-Clause，內建於 exe）", "Rendering engine: pdfium (BSD-3-Clause, embedded in the exe)");
            Add(UiString.AboutSection, "常用操作与快捷键", "常用操作與快速鍵", "Common actions and shortcuts");
            Add(UiString.AboutFooter, "主题、启动行为与全局快捷键，都可以在右键菜单里调整。",
                "主題、啟動行為與全域快速鍵，都可以在右鍵選單裡調整。",
                "Theme, startup behavior and global shortcuts can be changed in the right-click menu.");
            Add(UiString.AboutKeyRightClick, "右键", "右鍵", "Right-click");
            Add(UiString.AboutDescMenu, "打开全部功能菜单", "開啟完整功能選單", "Open the full menu");
            Add(UiString.AboutKeyDoubleClick, "双击", "連按兩下", "Double-click");
            Add(UiString.AboutDescSelectWord, "选中单词，拖动可跨页选择",
                "選取單字，拖曳可跨頁選取", "Select a word; drag to select across pages");
            Add(UiString.AboutKeyCtrlWheel, "Ctrl+滚轮", "Ctrl+滾輪", "Ctrl+wheel");
            Add(UiString.AboutKeyTopStrip, "顶部细条", "頂端細條", "Top strip");
            Add(UiString.AboutKeyOpen, "Ctrl+O", "Ctrl+O", "Ctrl+O");
            Add(UiString.AboutKeyMode, "M", "M", "M");
            Add(UiString.AboutKeyPaging, "↑ / ↓", "↑ / ↓", "Up / Down");
            Add(UiString.AboutKeyScreenshot, "Ctrl+Q", "Ctrl+Q", "Ctrl+Q");
            Add(UiString.AboutKeyFullscreen, "F11", "F11", "F11");
            Add(UiString.AboutKeyEscape, "Esc", "Esc", "Esc");
            Add(UiString.AboutDescDragWindow, "拖动窗口", "拖曳視窗", "Drag the window");
            Add(UiString.AboutDescToggleMode, "连续滚动 / 单页演示 切换",
                "連續捲動 / 單頁簡報 切換", "Toggle continuous scroll / single page");
            Add(UiString.AboutDescPaging, "翻页或滚动", "翻頁或捲動", "Page or scroll");
            Add(UiString.AboutDescScreenshot, "截图当前页面区域到剪贴板",
                "截圖目前頁面區域到剪貼簿", "Copy the current page area to the clipboard");

            // ---------------- 检查更新 ----------------
            Add(UiString.MenuCheckUpdate, "检查更新…", "檢查更新…", "Check for updates…");
            Add(UiString.MenuAutoCheckUpdate, "自动检查更新", "自動檢查更新",
                "Check for updates automatically");
            Add(UiString.AutoCheckUpdateOn, "自动检查更新：开", "自動檢查更新：開",
                "Check for updates automatically: on");
            Add(UiString.AutoCheckUpdateOff, "自动检查更新：关", "自動檢查更新：關",
                "Check for updates automatically: off");
            Add(UiString.CheckingUpdate, "正在检查更新…", "正在檢查更新…", "Checking for updates…");
            Add(UiString.UpdateUpToDate, "已是最新版本（{0}）", "已是最新版本（{0}）",
                "You're up to date ({0})");
            Add(UiString.UpdateFailed, "检查更新失败：{0}", "檢查更新失敗：{0}",
                "Update check failed: {0}");
            Add(UiString.UpdateOpenFailed, "无法打开下载页面：{0}", "無法開啟下載頁面：{0}",
                "Cannot open the download page: {0}");
            Add(UiString.UpdateAvailableTitle, "发现新版本", "發現新版本", "Update available");
            Add(UiString.UpdateAvailableVersion, "{0}（当前 {1}）", "{0}（目前 {1}）",
                "{0} (current {1})");
            Add(UiString.UpdateAvailableBody,
                "下载新的 LiteReader.exe 替换当前文件即可完成更新，\n设置与最近打开记录会保留。",
                "下載新的 LiteReader.exe 取代目前檔案即可完成更新，\n設定與最近開啟記錄會保留。",
                "Download the new LiteReader.exe and replace the current file.\nSettings and recent files are kept.");
            Add(UiString.UpdateOpenPage, "打开下载页面", "開啟下載頁面", "Open download page");
            Add(UiString.UpdateLater, "稍后", "稍後", "Later");
            Add(UiString.UpdateFoundPending, "发现新版本 {0}，关闭窗口时可更新", "發現新版本 {0}，關閉視窗時可更新",
                "Version {0} is available. You'll be offered an update when you close the window.");
            Add(UiString.UpdateExitBody,
                "关闭 LiteReader 后可以下载新版本并替换当前文件，\n设置与最近打开记录会保留。是否打开下载页面？",
                "關閉 LiteReader 後可以下載新版本並取代目前檔案，\n設定與最近開啟記錄會保留。是否開啟下載頁面？",
                "Download the new version after closing LiteReader and replace the current file.\nSettings and recent files are kept. Open the download page?");
            Add(UiString.UpdateExitOpen, "打开下载页面并退出", "開啟下載頁面並結束", "Open page and exit");
            Add(UiString.UpdateExitSkip, "直接退出", "直接結束", "Exit without updating");
            Add(UiString.UpdateErrorTimeout, "请求超时", "請求逾時", "The request timed out");
            Add(UiString.UpdateErrorConnect, "无法连接 GitHub", "無法連線至 GitHub", "Cannot reach GitHub");
            Add(UiString.UpdateErrorHttp, "GitHub 返回错误（HTTP {0}）", "GitHub 傳回錯誤（HTTP {0}）",
                "GitHub returned an error (HTTP {0})");
            Add(UiString.UpdateErrorResponse, "GitHub 返回了意外的响应", "GitHub 傳回了意外的回應",
                "GitHub returned an unexpected response");
            Add(UiString.UpdateErrorNoRelease, "GitHub 上还没有发布版本", "GitHub 上還沒有發布版本",
                "No releases have been published on GitHub yet");
            Add(UiString.UpdateErrorVersion, "最新版本的标签无法识别", "最新版本的標籤無法辨識",
                "The latest release tag is not a version");

            // ---------------- 密码框 ----------------
            Add(UiString.PasswordTitle, "需要密码", "需要密碼", "Password required");
            Add(UiString.PasswordPrompt, "该 PDF 已加密，请输入密码：\r\n{0}",
                "此 PDF 已加密，請輸入密碼：\r\n{0}", "This PDF is encrypted. Enter the password:\r\n{0}");

            // ---------------- 启动 / 资源错误 ----------------
            Add(UiString.FatalHeader, "LiteReader 遇到未处理的错误：\r\n\r\n",
                "LiteReader 發生未處理的錯誤：\r\n\r\n", "LiteReader hit an unhandled error:\r\n\r\n");
            Add(UiString.UnknownError, "未知错误", "未知錯誤", "Unknown error");
            Add(UiString.EngineMissing, "程序资源中缺少 PDF 引擎（pdfium.dll.deflate），请重新构建。",
                "程式資源中缺少 PDF 引擎（pdfium.dll.deflate），請重新建置。",
                "The PDF engine is missing from the program resources (pdfium.dll.deflate). Please rebuild.");
            Add(UiString.EngineInflateFailed, "PDF 引擎解压失败（资源损坏）。",
                "PDF 引擎解壓縮失敗（資源損壞）。", "Failed to decompress the PDF engine (corrupt resource).");
            Add(UiString.EngineNoDir, "无法释放 PDF 引擎（所有缓存目录都不可写）：\r\n{0}",
                "無法釋放 PDF 引擎（所有快取目錄都不可寫入）：\r\n{0}",
                "Cannot extract the PDF engine (no writable cache directory):\r\n{0}");
            Add(UiString.EngineLoadFailed, "无法加载 PDF 引擎：{0}（错误码 {1}）",
                "無法載入 PDF 引擎：{0}（錯誤碼 {1}）", "Failed to load the PDF engine: {0} (error code {1})");
            Add(UiString.EngineInitFailed, "初始化 PDF 引擎失败：{0}",
                "初始化 PDF 引擎失敗：{0}", "Failed to initialize the PDF engine: {0}");

            // ---------------- PDF 引擎错误 ----------------
            Add(UiString.EngineTimeout, "PDF 引擎无响应", "PDF 引擎沒有回應", "The PDF engine is not responding");
            Add(UiString.DocNoPages, "文档没有页面：{0}", "文件沒有頁面：{0}", "The document has no pages: {0}");
            Add(UiString.OpenFileFailed, "无法打开文件：{0}", "無法開啟檔案：{0}", "Cannot open the file: {0}");
            Add(UiString.OpenDamaged, "文件已损坏，或不是有效的 PDF：{0}",
                "檔案已損壞，或不是有效的 PDF：{0}", "The file is damaged or not a valid PDF: {0}");
            Add(UiString.PasswordRequired, "PDF 已加密，需要密码", "PDF 已加密，需要密碼",
                "This PDF is encrypted and needs a password");
            Add(UiString.PasswordTooMany, "密码错误次数过多，已取消打开",
                "密碼錯誤次數過多，已取消開啟", "Too many incorrect passwords; open cancelled");
            Add(UiString.UnsupportedSecurity, "PDF 使用了不支持的加密方式",
                "PDF 使用了不支援的加密方式", "This PDF uses an unsupported encryption method");
            Add(UiString.PageNotFound, "页面不存在", "頁面不存在", "The page does not exist");
            Add(UiString.OpenCodeFailed, "打开失败（错误码 {0}）：{1}",
                "開啟失敗（錯誤碼 {0}）：{1}", "Open failed (error code {0}): {1}");

            // ---------------- 配置文件 ----------------
            Add(UiString.SettingsHeader, "; LiteReader 设置文件（可手动编辑，UTF-8）",
                "; LiteReader 設定檔（可手動編輯，UTF-8）", "; LiteReader settings (UTF-8, safe to edit by hand)");

            // 未显式设置语言时跟随系统
            _language = UiLanguageUtil.FromSystem();
        }

        /// <summary>当前界面语言。</summary>
        public static UiLanguage Language
        {
            get { return _language; }
        }

        /// <summary>切换界面语言（只影响之后的取词，不触发界面重建）。</summary>
        public static void SetLanguage(UiLanguage language)
        {
            _language = language;
        }

        /// <summary>取一条文案。</summary>
        public static string S(UiString id)
        {
            string[] entry;
            if (Table.TryGetValue(id, out entry)) return entry[(int)_language];
            return id.ToString();
        }

        /// <summary>取一条带占位符的文案并格式化。</summary>
        public static string F(UiString id, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, S(id), args);
        }

        private static void Add(UiString id, string zhCN, string zhTW, string en)
        {
            Table[id] = new string[] { zhCN, zhTW, en };
        }
    }

    /// <summary>语言设置值（settings.ini 里的 auto / zh-cn / zh-tw / en）与运行时枚举的换算。</summary>
    internal static class UiLanguageUtil
    {
        public static UiLanguage Resolve(string setting)
        {
            if (string.Equals(setting, "zh-cn", StringComparison.OrdinalIgnoreCase)) return UiLanguage.ZhCN;
            if (string.Equals(setting, "zh-tw", StringComparison.OrdinalIgnoreCase)) return UiLanguage.ZhTW;
            if (string.Equals(setting, "en", StringComparison.OrdinalIgnoreCase)) return UiLanguage.En;
            return FromSystem();
        }

        /// <summary>按系统界面语言判断：繁体中文（Hant / TW / HK / MO / CHT）走繁体，其余中文走简体，其他语言走英文。</summary>
        public static UiLanguage FromSystem()
        {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            string name = culture == null ? "" : culture.Name;
            if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                if (name.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.EndsWith("TW", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("HK", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("MO", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("CHT", StringComparison.OrdinalIgnoreCase))
                {
                    return UiLanguage.ZhTW;
                }
                return UiLanguage.ZhCN;
            }
            return UiLanguage.En;
        }

        public static string ToSetting(UiLanguage language)
        {
            switch (language)
            {
                case UiLanguage.ZhTW: return "zh-tw";
                case UiLanguage.En: return "en";
                default: return "zh-cn";
            }
        }
    }
}
