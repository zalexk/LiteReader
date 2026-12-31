using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using LiteReader;
using LiteReader.App;
using LiteReader.Pdf;

namespace LiteReaderTests
{
    /// <summary>界面级自检：文字选择、复制、旋转页高亮矩形、窗口比例与菜单状态。</summary>
    internal static class UiSelTests
    {
        private static int _failures;
        private static int _skipped;
        private static bool _clipboardChecked;
        private static bool _clipboardUsable;

        [STAThread]
        private static int Main(string[] args)
        {
            string normal = args.Length > 0 ? args[0] : @"samples\4x3-text.pdf";
            string rotated = args.Length > 1 ? args[1] : @"samples\rotated.pdf";

            // 自检不访问网络，也不希望窗口被更新提示框挡住。
            Environment.SetEnvironmentVariable("LITEREADER_NO_UPDATE", "1");

            string error;
            if (!ResourceDll.EnsureLoaded(out error))
            {
                Console.WriteLine("FAIL " + error);
                return 2;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Run("TestNormal", delegate { TestNormal(normal); });
            Run("TestSelectionExtras", delegate { TestSelectionExtras(normal); });
            Run("TestToastFocus", delegate { TestToastFocus(normal); });
            Run("TestAspectResize", delegate { TestAspectResize(normal); });
            Run("TestRotated", delegate { TestRotated(rotated); });
            Run("TestPageMemory", delegate { TestPageMemory(normal); });
            Run("TestMinimizeRestore", delegate { TestMinimizeRestore(normal); });
            Run("TestAspectPageTurn", delegate { TestAspectPageTurn(rotated); });
            Run("TestFollowAspectToggle", delegate { TestFollowAspectToggle(rotated); });
            Run("TestTileGeneration", delegate { TestTileGeneration(normal, rotated); });
            Run("TestRecentMissing", delegate { TestRecentMissing(normal); });

            if (_skipped > 0) Console.WriteLine("SKIPPED=" + _skipped);
            Console.WriteLine(_failures == 0 ? "ALL PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }

        private static void TestNormal(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            try
            {
                // 1) 命中测试：第 0 页 "4:3 slide 1" 的第一个字符
                object engine = Field(form, "_engine");
                Type engineType = engine.GetType();
                RectangleF? firstBox = (RectangleF?)engineType.GetMethod("GetCharBox").Invoke(engine, new object[] { 0, 0 });
                if (!firstBox.HasValue)
                {
                    Check(false, "hit test: char box for first char");
                    return;
                }
                RectangleF firstMapped = (RectangleF)Invoke(form, "PdfRectToDisplay", 0, firstBox.Value);
                PointF firstPoint = new PointF(firstMapped.X + firstMapped.Width / 2f,
                    firstMapped.Y + firstMapped.Height / 2f);
                Invoke(form, "BeginSelection", 0, firstPoint, false);
                int anchor = (int)Field(form, "_selAnchorChar");
                Check(anchor == 0, "hit test first char (anchor=" + anchor + ")");
                Check((int)Field(form, "_selAnchorPage") == 0, "hit test page index");

                // 2) 拖动到同页第 13 个字符，检查高亮矩形与文本
                SetField(form, "_selFocusChar", anchor + 12);
                Invoke(form, "RebuildSelection");
                IList rects = (IList)Field(form, "_selRects");
                Check(rects.Count > 0, "selection rects=" + rects.Count);
                string piece = (string)Invoke(form, "GetSelectionText");
                Check(piece.StartsWith("4:3"), "selection text='" + piece + "'");

                // 3) 整页选择
                Invoke(form, "SelectCurrentPage");
                string all = (string)Invoke(form, "GetSelectionText");
                SizeF pageSize = (SizeF)engineType.GetMethod("GetPageSize").Invoke(engine, new object[] { 0 });
                string expectedSize = string.Format("{0:0} x {1:0} pt", pageSize.Width, pageSize.Height);
                Check(all.Length > 40 && all.Contains(expectedSize),
                    "page text len=" + all.Length + " expected='" + expectedSize + "'");
                IList allRects = (IList)Field(form, "_selRects");
                Check(allRects.Count > 0, "page selection rects=" + allRects.Count);

                // 4) 复制到剪贴板
                Invoke(form, "CopySelection");
                Pump(300);
                string clip = "";
                try { clip = Clipboard.GetText(); }
                catch (Exception) { }
                if (ClipboardUsable()) Check(clip.Contains("4:3 slide 1"), "clipboard len=" + clip.Length);
                else Skip("clipboard len=" + clip.Length);
            }
            finally
            {
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        private static void TestSelectionExtras(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            object settings = Field(form, "_settings");
            FieldInfo autoCopy = settings.GetType().GetField("AutoCopySelection", BindingFlags.Instance | BindingFlags.Public);
            bool oldAutoCopy = (bool)autoCopy.GetValue(settings);
            try
            {
                Invoke(form, "GoToPage", 0);
                Pump(250);
                autoCopy.SetValue(settings, false);

                object engine = Field(form, "_engine");
                Type engineType = engine.GetType();
                int count = (int)engineType.GetMethod("GetCharCount").Invoke(engine, new object[] { 0 });
                object layout = Field(form, "_layout");
                Type layoutType = layout.GetType();
                double zoom = (double)layoutType.GetField("Zoom", BindingFlags.Instance | BindingFlags.Public).GetValue(layout);
                RectangleF screen = (RectangleF)layoutType.GetMethod("PageScreenRect").Invoke(layout, new object[] { 0 });

                // 找一个足够宽的字符，保证在同一字符内移动也能超过 3px 拖拽阈值。
                int testChar = -1;
                RectangleF testBox = RectangleF.Empty;
                for (int i = 0; i < count; i++)
                {
                    object boxObj = engineType.GetMethod("GetCharBox").Invoke(engine, new object[] { 0, i });
                    if (boxObj == null) continue;
                    RectangleF box = (RectangleF)boxObj;
                    if (box.Width * zoom * 0.5 > DpiUtil.Px(4) + 2)
                    {
                        testChar = i;
                        testBox = box;
                        break;
                    }
                }
                Check(testChar >= 0, "drag: found a wide enough character");
                if (testChar >= 0)
                {
                    RectangleF display = (RectangleF)Invoke(form, "PdfRectToDisplay", 0, testBox);
                    int cx = (int)Math.Round(screen.Left + (display.Left + display.Width * 0.5) * zoom);
                    int cy = (int)Math.Round(screen.Top + (display.Top + display.Height * 0.5) * zoom);
                    int dx = (int)Math.Round(display.Width * zoom * 0.25);
                    int x1 = cx - dx;
                    int x2 = cx + dx;

                    try { Clipboard.Clear(); }
                    catch (Exception) { }
                    Invoke(form, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x1, cy, 0));
                    Check((bool)Field(form, "_selecting"), "drag: selection started");
                    Invoke(form, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, x2, cy, 0));
                    Check((bool)Field(form, "_selectionMoved"), "drag: same-character move counts as drag");
                    Invoke(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, x2, cy, 0));
                    IList rects = (IList)Field(form, "_selRects");
                    Check(rects.Count > 0, "drag: single-character selection survives mouse up");

                    bool dragCopied = false;
                    try { dragCopied = Clipboard.ContainsText(); }
                    catch (Exception) { }
                    if (ClipboardUsable()) Check(!dragCopied, "drag: auto-copy off left clipboard empty");
                    else Skip("drag: auto-copy off left clipboard empty");

                    // Ctrl+C 必须能复制当前选区（不经过右键菜单）。
                    try { Clipboard.Clear(); }
                    catch (Exception) { }
                    Message msg = new Message();
                    object[] cmdArgs = new object[] { msg, Keys.Control | Keys.C };
                    bool handled = (bool)typeof(MainForm).GetMethod("ProcessCmdKey",
                        BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, cmdArgs);
                    string ctrlClip = "";
                    try { ctrlClip = Clipboard.GetText(); }
                    catch (Exception) { }
                    string selectedText = (string)Invoke(form, "GetSelectionText");
                    if (ClipboardUsable())
                    {
                        Check(handled && ctrlClip.Length > 0 && ctrlClip == selectedText,
                            "ctrl+c: handled=" + handled + " copied='" + ctrlClip + "' selected='" + selectedText + "'");
                    }
                    else
                    {
                        Check(handled, "ctrl+c: handled=" + handled + " (clipboard unavailable)");
                    }

                    // 拖到窗口下边缘：应启动自动滚动，滚动期间选区继续扩展。
                    Invoke(form, "GoToPage", 0);
                    Pump(150);
                    Invoke(form, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x1, cy, 0));
                    Invoke(form, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, form.ClientSize.Width / 2, form.ClientSize.Height - 2, 0));
                    Check((int)Field(form, "_selScrollDir") == 1, "auto-scroll: direction down");
                    double before = (double)layoutType.GetField("ScrollY", BindingFlags.Instance | BindingFlags.Public).GetValue(layout);
                    Pump(600);
                    double after = (double)layoutType.GetField("ScrollY", BindingFlags.Instance | BindingFlags.Public).GetValue(layout);
                    Check(after > before + DpiUtil.Px(8), "auto-scroll: scrolled " + Math.Round(after - before) + "px");
                    IList expanded = (IList)Field(form, "_selRects");
                    Check(expanded.Count > 0, "auto-scroll: selection still present");
                    Invoke(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, form.ClientSize.Width / 2, form.ClientSize.Height - 2, 0));
                    Check((int)Field(form, "_selScrollDir") == 0, "auto-scroll: stopped on mouse up");
                }

                // 双击选词：开启自动复制后应立即写入剪贴板。
                int charCount = (int)engineType.GetMethod("GetCharCount").Invoke(engine, new object[] { 0 });
                string pageText = (string)engineType.GetMethod("GetText").Invoke(engine, new object[] { 0, 0, charCount });
                int wordIndex = pageText == null ? -1 : pageText.IndexOf("slide", StringComparison.Ordinal);
                Check(wordIndex >= 0, "double-click: found word 'slide'");
                if (wordIndex >= 0)
                {
                    object boxObj = engineType.GetMethod("GetCharBox").Invoke(engine, new object[] { 0, wordIndex });
                    RectangleF box = (RectangleF)boxObj;
                    RectangleF display = (RectangleF)Invoke(form, "PdfRectToDisplay", 0, box);
                    PointF center = new PointF(display.Left + display.Width / 2f, display.Top + display.Height / 2f);
                    try { Clipboard.Clear(); }
                    catch (Exception) { }
                    autoCopy.SetValue(settings, true);
                    Invoke(form, "BeginSelection", 0, center, true);
                    string selected = (string)Invoke(form, "GetSelectionText");
                    Check(selected.Length > 0 && selected.Contains("slide"), "double-click: selected word='" + selected + "'");
                    Pump(150);
                    string clip = "";
                    try { clip = Clipboard.GetText(); }
                    catch (Exception) { }
                    if (ClipboardUsable()) Check(clip.Contains("slide"), "double-click: auto-copy wrote clipboard='" + clip + "'");
                    else Skip("double-click: auto-copy wrote clipboard");
                }
                Invoke(form, "ClearSelection");
            }
            finally
            {
                autoCopy.SetValue(settings, oldAutoCopy);
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        private static void TestToastFocus(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            form.Activate();
            Pump(400);
            try
            {
                // 本机已有其它前台窗口时（例如用户正开着阅读器），测试进程不允许抢前台，
                // 此时无法验证“提示条不抢焦点”，跳过而不是误报失败。
                if (!form.ContainsFocus)
                {
                    Console.WriteLine("SKIP toast: main window could not take focus (another foreground window)");
                    return;
                }
                Type toastType = typeof(MainForm).Assembly.GetType("LiteReader.Ui.Toast");
                if (toastType == null) throw new Exception("Toast type not found");
                MethodInfo show = toastType.GetMethod("ShowTip", BindingFlags.Public | BindingFlags.Static);
                if (show == null) throw new Exception("Toast.ShowTip not found");
                show.Invoke(null, new object[] { form, "toast focus" });
                Pump(250);
                Check(form.ContainsFocus, "toast: focus stays on main window");
            }
            catch (Exception ex)
            {
                Check(false, "toast focus: " + ex.Message);
            }
            finally
            {
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        private static void TestPageMemory(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            object settings = Field(form, "_settings");
            Type settingsType = settings.GetType();
            FieldInfo restore = settingsType.GetField("RestoreLastPage", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo setPage = settingsType.GetMethod("SetPage");
            bool oldRestore = (bool)restore.GetValue(settings);
            try
            {
                // 先关文档，避免 OpenDocument 开头的“记住当前页”覆盖测试值。
                Invoke(form, "CloseDocument");
                Pump(100);
                setPage.Invoke(settings, new object[] { pdf, 2 });
                restore.SetValue(settings, true);
                form.OpenDocument(pdf);
                Pump(500);
                int current = (int)Invoke(form, "CurrentPageIndex");
                Check(current == 2, "page memory: reopened at page index " + current);

                Invoke(form, "CloseDocument");
                Pump(100);
                Settings loaded = Settings.Load();
                Check(loaded.GetPage(pdf) == 2, "page memory: persisted page=" + loaded.GetPage(pdf));

                setPage.Invoke(settings, new object[] { pdf, 2 });
                restore.SetValue(settings, false);
                form.OpenDocument(pdf);
                Pump(400);
                current = (int)Invoke(form, "CurrentPageIndex");
                Check(current == 0, "page memory: disabled still starts at page 0 (index=" + current + ")");
            }
            finally
            {
                restore.SetValue(settings, oldRestore);
                Invoke(form, "CloseDocument");
                setPage.Invoke(settings, new object[] { pdf, 0 });
                settingsType.GetMethod("Save").Invoke(settings, null);
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        /// <summary>最小化再恢复必须保留阅读位置：连续模式保留滚动，单页模式保留页码。</summary>
        private static void TestMinimizeRestore(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            Settings settings = (Settings)Field(form, "_settings");
            bool oldSingle = settings.SinglePageMode;
            int oldPage = (int)Invoke(form, "CurrentPageIndex");
            try
            {
                if (oldSingle)
                {
                    Invoke(form, "ToggleMode");
                    Pump(300);
                }
                Invoke(form, "SetZoomPreset", 0);
                Pump(200);
                Invoke(form, "GoToPage", 1);
                Pump(100);

                object layout = Field(form, "_layout");
                Type layoutType = layout.GetType();
                FieldInfo scrollYField = layoutType.GetField("ScrollY", BindingFlags.Instance | BindingFlags.Public);
                FieldInfo viewportHField = layoutType.GetField("ViewportHeight", BindingFlags.Instance | BindingFlags.Public);
                scrollYField.SetValue(layout, (double)scrollYField.GetValue(layout) + DpiUtil.Px(23));
                layoutType.GetMethod("ClampScroll").Invoke(layout, null);
                form.Invalidate();
                Pump(100);

                double before = (double)scrollYField.GetValue(layout);
                int beforePage = (int)Invoke(form, "CurrentPageIndex");
                Check(beforePage > 0, "minimize: continuous reading starts below first page (page=" + beforePage + ")");

                form.WindowState = FormWindowState.Minimized;
                Pump(400);
                Check(form.WindowState == FormWindowState.Minimized, "minimize: window entered minimized state");

                form.WindowState = FormWindowState.Normal;
                Pump(600);
                Check(form.WindowState == FormWindowState.Normal, "minimize: window restored to normal state");
                double after = (double)scrollYField.GetValue(layout);
                int afterPage = (int)Invoke(form, "CurrentPageIndex");
                Check(Math.Abs(after - before) <= 0.5,
                    "minimize: scroll restored (" + before.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                    " -> " + after.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + ")");
                Check(afterPage == beforePage, "minimize: stayed on page " + beforePage + " (actual " + afterPage + ")");
                Check((int)viewportHField.GetValue(layout) == form.ClientSize.Height,
                    "minimize: viewport height matches restored client");

                // 单页模式的位置由页码表示，不应受连续模式的滚动量影响
                Invoke(form, "ToggleMode");
                Pump(300);
                Invoke(form, "GoToPage", 1);
                Pump(150);
                int beforeSingle = (int)Invoke(form, "CurrentPageIndex");
                Check(beforeSingle > 0, "minimize: single-page reading starts below first page (page=" + beforeSingle + ")");

                form.WindowState = FormWindowState.Minimized;
                Pump(400);
                form.WindowState = FormWindowState.Normal;
                Pump(600);
                int afterSingle = (int)Invoke(form, "CurrentPageIndex");
                Check(afterSingle == beforeSingle,
                    "minimize: single-page stayed on page " + beforeSingle + " (actual " + afterSingle + ")");
            }
            finally
            {
                if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
                if (!oldSingle && settings.SinglePageMode) Invoke(form, "ToggleMode");
                if (oldSingle && !settings.SinglePageMode) Invoke(form, "ToggleMode");
                // 关闭时会记住当前页；恢复测试前的页码，避免影响后续测试的起始位置
                if ((int)Invoke(form, "CurrentPageIndex") != oldPage) Invoke(form, "GoToPage", oldPage);
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        private static void TestRotated(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            try
            {
                object engine = Field(form, "_engine");
                Type engineType = engine.GetType();
                int pages = (int)engineType.GetProperty("PageCount").GetValue(engine, null);
                Check(pages == 4, "rotated pdf pages=" + pages);

                for (int page = 0; page < pages; page++)
                {
                    int count = (int)engineType.GetMethod("GetCharCount").Invoke(engine, new object[] { page });
                    if (count <= 0)
                    {
                        Check(false, "page " + page + " has no text");
                        continue;
                    }

                    // 直接构造整页选区，检查高亮矩形落在该页"显示尺寸"内
                    SetField(form, "_selAnchorPage", page);
                    SetField(form, "_selAnchorChar", 0);
                    SetField(form, "_selFocusPage", page);
                    SetField(form, "_selFocusChar", count - 1);
                    Invoke(form, "RebuildSelection");
                    IList rects = (IList)Field(form, "_selRects");
                    Check(rects.Count > 0, "page " + page + " rects=" + rects.Count);

                    SizeF display = (SizeF)engineType.GetMethod("GetPageSize").Invoke(engine, new object[] { page });
                    bool inside = true;
                    foreach (object piece in rects)
                    {
                        RectangleF rect = (RectangleF)piece.GetType().GetField("Rect").GetValue(piece);
                        if (rect.Left < -1 || rect.Top < -1 || rect.Right > display.Width + 1 || rect.Bottom > display.Height + 1)
                        {
                            inside = false;
                            Console.WriteLine("  out of bounds page " + page + ": " + rect + " display=" + display);
                        }
                    }
                    Check(inside, string.Format("page {0} rects inside display {1}x{2}", page, display.Width, display.Height));

                    // 命中测试：用引擎给出的字符框反推显示坐标，应命中原字符
                    RectangleF? box = (RectangleF?)engineType.GetMethod("GetCharBox").Invoke(engine, new object[] { page, 0 });
                    if (box.HasValue)
                    {
                        RectangleF mapped = (RectangleF)Invoke(form, "PdfRectToDisplay", page, box.Value);
                        PointF center = new PointF(mapped.X + mapped.Width / 2f, mapped.Y + mapped.Height / 2f);
                        if (page != 1)
                        {
                            object back = Invoke(form, "DisplayToPdf", page, center);
                            int direct = (int)engineType.GetMethod("GetCharIndexAtPos").Invoke(engine,
                                new object[] { page, (double)box.Value.X + box.Value.Width / 2, (double)box.Value.Y + box.Value.Height / 2, 2.0 });
                            Console.WriteLine(string.Format("  debug page {0}: box={1} mapped={2} center={3} back={4} direct={5} uni0={6}",
                                page, box.Value, mapped, center, back, direct,
                                (int)engineType.GetMethod("GetUnicode").Invoke(engine, new object[] { page, 0 })));
                        }
                        Invoke(form, "BeginSelection", page, center, false);
                        int anchor = (int)Field(form, "_selAnchorChar");
                        int anchorPage = (int)Field(form, "_selAnchorPage");
                        Check(anchor >= 0 && anchorPage == page,
                            string.Format("page {0} hit test anchor={1} page={2} (display {3})", page, anchor, anchorPage, center));
                    }
                }
            }
            finally
            {
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }


        // 连续滚动：窗口自由缩放；单页：窗口按页面比例。直接发 WM_SIZING 验证 HandleSizing，
        // 再改 ClientSize 验证 EnforceAspectRatio 的纠正，同时检查右键菜单项的可用状态。
        private static void TestAspectResize(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(700);
            Settings settings = (Settings)Field(form, "_settings");
            settings.LockAspect = true;
            if (settings.SinglePageMode)
            {
                Invoke(form, "ToggleMode");
                Pump(300);
            }

            Check(MenuItemEnabled(form, UiString.MenuLockAspect) == false, "aspect: 连续滚动时锁定比例置灰");
            Check(MenuItemEnabled(form, UiString.MenuFollowAspect) == false, "aspect: 连续滚动时比例跟随置灰");

            // CI 的桌面只有 1024x768，窗口尺寸超过屏幕会被 Windows 夹到最大跟踪尺寸，
            // 因此这里用 900x700：既小于桌面，又能在 4:3 页面上得到 900x675 的比例结果。
            RECTL rc = new RECTL();
            rc.Right = 900;
            rc.Bottom = 700;
            SendMessage(form.Handle, WM_SIZING, (IntPtr)2, ref rc); // WMSZ_RIGHT
            Check(rc.Right - rc.Left == 900 && rc.Bottom - rc.Top == 700,
                "aspect: 连续滚动 WM_SIZING 保持 900x700");

            int frameW = form.Width - form.ClientSize.Width;
            int frameH = form.Height - form.ClientSize.Height;

            SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 900, 700,
                SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
            Pump(600);
            Check(form.ClientSize.Width == 900 - frameW && form.ClientSize.Height == 700 - frameH,
                "aspect: 连续滚动改尺寸不被比例化（" + form.ClientSize.Width + "x" + form.ClientSize.Height + "）");

            Invoke(form, "ToggleMode");
            Pump(400);
            Check(WaitFor(delegate { return MenuItemEnabled(form, UiString.MenuLockAspect) == true; }, 2000),
                "aspect: 单页时锁定比例可用");

            RECTL rc2 = new RECTL();
            rc2.Right = 900;
            rc2.Bottom = 700;
            SendMessage(form.Handle, WM_SIZING, (IntPtr)2, ref rc2);
            Check(rc2.Right - rc2.Left == 900 && rc2.Bottom - rc2.Top == 675,
                "aspect: 单页 WM_SIZING 纠成 900x675（" + (rc2.Right - rc2.Left) + "x" + (rc2.Bottom - rc2.Top) + "）");

            // 两次外部改尺寸（模拟用户拖动）：第二次的值必须和第一次不同，否则不会触发 OnResize
            SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 900, 701,
                SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
            Pump(400);
            SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 900, 700,
                SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
            Pump(700);
            int cw = form.ClientSize.Width;
            int ch = form.ClientSize.Height;
            Check(Math.Abs(cw * 3 - ch * 4) <= 4, "aspect: 单页改尺寸被纠成页面比例（" + cw + "x" + ch + "）");

            form.Dispose();
        }

        /// <summary>单页模式跨不同宽高比翻页时，窗口客户区必须同步变成新页面比例（不留两侧黑边）。</summary>
        private static void TestAspectPageTurn(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            Settings settings = (Settings)Field(form, "_settings");
            bool oldSingle = settings.SinglePageMode;
            bool oldFollow = settings.FollowPageAspect;
            bool oldLock = settings.LockAspect;
            try
            {
                settings.FollowPageAspect = true;
                settings.LockAspect = true;
                if (!settings.SinglePageMode)
                {
                    Invoke(form, "ToggleMode");
                    Pump(300);
                }
                // 先跳到第 4 页再回第 1 页，避免 GoToPage(0) 因同页早退而不执行 ApplyPageAspect。
                Invoke(form, "GoToPage", 3);
                Pump(400);
                Invoke(form, "GoToPage", 0);
                Pump(450);

                for (int page = 0; page < 4; page++)
                {
                    if (page > 0)
                    {
                        Invoke(form, "GoToPage", page);
                        Pump(450);
                    }
                    object engine = Field(form, "_engine");
                    SizeF pageSize = (SizeF)engine.GetType().GetMethod("GetPageSize").Invoke(engine, new object[] { page });
                    double expectedRatio = pageSize.Width / pageSize.Height;
                    double clientRatio = form.ClientSize.Width / (double)form.ClientSize.Height;
                    Check(Math.Abs(clientRatio - expectedRatio) < 0.04,
                        string.Format("aspect page-turn: page {0} client {1}x{2} ratio={3:F3} expected={4:F3}",
                            page, form.ClientSize.Width, form.ClientSize.Height, clientRatio, expectedRatio));

                    object layout = Field(form, "_layout");
                    RectangleF screen = (RectangleF)layout.GetType().GetMethod("PageScreenRect").Invoke(layout, new object[] { page });
                    bool fills = Math.Abs(screen.Width - form.ClientSize.Width) <= 8 &&
                                 Math.Abs(screen.Height - form.ClientSize.Height) <= 8;
                    Check(fills, string.Format("aspect page-turn: page {0} fills client (page={1}x{2} client={3}x{4})",
                        page, screen.Width.ToString("F1", System.Globalization.CultureInfo.InvariantCulture),
                        screen.Height.ToString("F1", System.Globalization.CultureInfo.InvariantCulture),
                        form.ClientSize.Width, form.ClientSize.Height));
                }
            }
            finally
            {
                settings.FollowPageAspect = oldFollow;
                settings.LockAspect = oldLock;
                if (!oldSingle && settings.SinglePageMode) Invoke(form, "ToggleMode");
                if (oldSingle && !settings.SinglePageMode) Invoke(form, "ToggleMode");
                if (form.WindowState != FormWindowState.Normal) form.WindowState = FormWindowState.Normal;
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        /// <summary>关闭「比例跟随页面」后，即使「锁定窗口比例」开启，翻页也不改窗口尺寸；
        /// 同时手动拖拽锁比例必须使用当前页比例，而不是停留在上一页。</summary>
        private static void TestFollowAspectToggle(string pdf)
        {
            MainForm form = new MainForm(pdf, null);
            form.Show();
            Pump(500);
            Settings settings = (Settings)Field(form, "_settings");
            bool oldSingle = settings.SinglePageMode;
            bool oldFollow = settings.FollowPageAspect;
            bool oldLock = settings.LockAspect;
            try
            {
                settings.LockAspect = true;
                settings.FollowPageAspect = true;
                if (!settings.SinglePageMode)
                {
                    Invoke(form, "ToggleMode");
                    Pump(300);
                }

                // 先开跟随让窗口贴合第 1 页（4:3 横版），再关掉跟随翻到第 2 页（3:4 竖版）。
                Invoke(form, "GoToPage", 3);
                Pump(300);
                Invoke(form, "GoToPage", 0);
                Pump(450);
                settings.FollowPageAspect = false;

                int wBefore = form.ClientSize.Width;
                int hBefore = form.ClientSize.Height;
                Invoke(form, "GoToPage", 1);
                Pump(500);
                Check(Math.Abs(form.ClientSize.Width - wBefore) <= 2 &&
                      Math.Abs(form.ClientSize.Height - hBefore) <= 2,
                    string.Format("follow-aspect off: page turn keeps window size ({0}x{1} -> {2}x{3}, LockAspect=true)",
                        wBefore, hBefore, form.ClientSize.Width, form.ClientSize.Height));

                // 模拟手动拖动右边缘（WMSZ_RIGHT=2）。目标宽度必须高于 MinimumSize.Width（高 DPI 下最小宽会被放大），
                // 取 3 的倍数使除以 3:4=0.75 后得到整数高度；若比例残留第 1 页 4:3，高度会明显偏小。
                object engine = Field(form, "_engine");
                SizeF pageSize = (SizeF)engine.GetType().GetMethod("GetPageSize").Invoke(engine, new object[] { 1 });
                double pageRatio = pageSize.Width / pageSize.Height;
                int targetCw = ((form.MinimumSize.Width + 120 + 2) / 3) * 3;
                int expectedCh = (int)Math.Round(targetCw / pageRatio);
                int frameW = form.Width - form.ClientSize.Width;
                int frameH = form.Height - form.ClientSize.Height;
                RECTL rc = new RECTL();
                rc.Right = targetCw + frameW;
                rc.Bottom = expectedCh + frameH;
                SendMessage(form.Handle, WM_SIZING, (IntPtr)2, ref rc);
                int lockedCw = rc.Right - rc.Left - frameW;
                int lockedCh = rc.Bottom - rc.Top - frameH;
                Check(Math.Abs(lockedCw - targetCw) <= 1 && Math.Abs(lockedCh - expectedCh) <= 2,
                    string.Format("follow-aspect off + lock-aspect on: manual sizing locks current page ratio ({0}x{1}, expected {2}x{3})", lockedCw, lockedCh, targetCw, expectedCh));

                // 重新打开「比例跟随页面」后，翻到第 3 页（4:3）应恢复自动贴合。
                settings.FollowPageAspect = true;
                Invoke(form, "GoToPage", 2);
                Pump(500);
                double clientRatio = form.ClientSize.Width / (double)form.ClientSize.Height;
                Check(Math.Abs(clientRatio - (4.0 / 3.0)) < 0.04,
                    "follow-aspect back on: page turn resizes to page ratio (" + clientRatio.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ")");
            }
            finally
            {
                settings.FollowPageAspect = oldFollow;
                settings.LockAspect = oldLock;
                if (!oldSingle && settings.SinglePageMode) Invoke(form, "ToggleMode");
                if (oldSingle && !settings.SinglePageMode) Invoke(form, "ToggleMode");
                if (form.WindowState != FormWindowState.Normal) form.WindowState = FormWindowState.Normal;
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        /// <summary>切换或关闭文档后，旧代次的迟到瓦片不能进缓存、也不能清掉当前代次的 pending 标记。</summary>
        private static void TestTileGeneration(string pdfA, string pdfB)
        {
            MainForm form = new MainForm(pdfA, null);
            form.Show();
            Pump(400);
            Bitmap staleBitmap = null;
            Bitmap freshBitmap = null;
            try
            {
                long genA = (long)Field(form, "_docGeneration");

                form.OpenDocument(pdfB);
                Pump(100);
                long genB = (long)Field(form, "_docGeneration");
                Check(genB != genA, "tile generation: opening another document advances generation (" + genA + " -> " + genB + ")");

                // 桶号必须在切文档之后取（打开新文档改窗口比例后 CurrentBucket 会变）；
                // 列/行号用远离可视区域的值，避免与真实调度请求的瓦片撞上。
                int bucketB = (int)Invoke(form, "CurrentBucket");
                TileKey key = new TileKey(0, bucketB, 7, 9);
                System.Collections.IDictionary pending = (System.Collections.IDictionary)Field(form, "_pending");
                pending[key] = true;

                TileRequest staleReq = new TileRequest();
                staleReq.Generation = genA;
                staleReq.Key = key;
                staleReq.Page = 0; staleReq.Col = 7; staleReq.Row = 9;
                staleBitmap = new Bitmap(16, 16);
                TileResult staleResult = new TileResult();
                staleResult.Request = staleReq;
                staleResult.Bitmap = staleBitmap;
                Invoke(form, "HandleTileReady", staleResult);

                TileCache cache = (TileCache)Field(form, "_cache");
                Bitmap cached;
                bool staleCached = cache.TryGet(key, out cached);
                bool pendingKept = pending.Contains(key);
                Check(!staleCached, "tile generation: stale document tile rejected from cache");
                Check(pendingKept, "tile generation: stale result does not clear current pending flag");
                staleBitmap = null;   // 已被 HandleTileReady 释放，不再重复 Dispose

                TileRequest freshReq = new TileRequest();
                freshReq.Generation = genB;
                freshReq.Key = key;
                freshReq.Page = 0; freshReq.Col = 7; freshReq.Row = 9;
                freshBitmap = new Bitmap(16, 16);
                TileResult freshResult = new TileResult();
                freshResult.Request = freshReq;
                freshResult.Bitmap = freshBitmap;
                Invoke(form, "HandleTileReady", freshResult);

                bool freshCached = cache.TryGet(key, out cached) && ReferenceEquals(cached, freshBitmap) && !pending.Contains(key);
                Check(freshCached, "tile generation: current document tile still accepted and clears pending");
                if (freshCached) freshBitmap = null;   // 所有权已移交给缓存

                long genBeforeClose = (long)Field(form, "_docGeneration");
                Invoke(form, "CloseDocument");
                long genAfterClose = (long)Field(form, "_docGeneration");
                Check(genAfterClose != genBeforeClose, "tile generation: closing document advances generation");
            }
            finally
            {
                if (staleBitmap != null) staleBitmap.Dispose();
                if (freshBitmap != null) freshBitmap.Dispose();
                form.Close();
                Pump(150);
                form.Dispose();
            }
        }

        /// <summary>菜单项可用状态：null=菜单项不存在（测试基础设施坏了），true/false=实际状态。</summary>
        private static bool? MenuItemEnabled(MainForm form, UiString id)
        {
            ContextMenuStrip menu = (ContextMenuStrip)Invoke(form, "BuildContextMenu");
            if (menu == null) return null;
            ToolStripMenuItem window = FindMenuItem(menu.Items, UiStrings.S(UiString.MenuWindow));
            ToolStripMenuItem item = window == null ? null : FindMenuItem(window.DropDownItems, UiStrings.S(id));
            if (item == null)
            {
                menu.Dispose();
                return null;
            }
            bool enabled = item.Enabled;
            menu.Dispose();
            return enabled;
        }

        private static ToolStripMenuItem FindMenuItem(ToolStripItemCollection items, string text)
        {
            foreach (ToolStripItem item in items)
            {
                ToolStripMenuItem mi = item as ToolStripMenuItem;
                if (mi == null || mi.Text == null) continue;
                string caption = mi.Text;
                int tab = caption.IndexOf('\t');   // 菜单文本可能带 "\t快捷键"
                if (tab >= 0) caption = caption.Substring(0, tab);
                if (caption == text) return mi;
            }
            return null;
        }

        private const int WM_SIZING = 0x0214;
        private const int SWP_NOMOVE = 0x0002;
        private const int SWP_NOZORDER = 0x0004;
        private const int SWP_NOACTIVATE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECTL
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECTL lParam);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, int flags);

        private static void TestRecentMissing(string normal)
        {
            MainForm form = new MainForm(null, null);
            form.Show();
            Pump(200);
            object settings = Field(form, "_settings");
            System.Collections.IList recent = (System.Collections.IList)settings.GetType().GetField("Recent").GetValue(settings);
            List<string> backup = new List<string>();
            foreach (object item in recent) backup.Add((string)item);

            try
            {
                string missing = Path.Combine(Path.GetTempPath(),
                    "litereader-missing-" + Guid.NewGuid().ToString("N") + ".pdf");
                recent.Insert(0, missing);
                recent.Insert(0, normal);
                Invoke(form, "LayoutHome");

                IList rows = (IList)Field(form, "_homeRows");
                Check(rows.Count >= 2, "recent home rows built with missing entry (count=" + rows.Count + ")");

                string missingLabel = UiStrings.S(UiString.HomeRecentMissing);
                string prompt = UiStrings.F(UiString.RecentMissingPrompt, missing);
                Check(!string.IsNullOrEmpty(missingLabel) && missingLabel != "HomeRecentMissing",
                    "missing label localized: " + missingLabel);
                Check(prompt.Contains(missing) && prompt != "RecentMissingPrompt",
                    "missing prompt includes full path and is localized");

                bool removedMissing = (bool)Invoke(form, "RemoveRecentPath", missing);
                Check(removedMissing && !recent.Contains(missing), "missing path removed via RemoveRecentPath");
                bool removedAgain = (bool)Invoke(form, "RemoveRecentPath", missing);
                Check(!removedAgain, "removing missing path twice returns false");

                Invoke(form, "OpenRecentEntry", normal);
                Pump(300);
                object engine = Field(form, "_engine");
                int pages = (int)engine.GetType().GetProperty("PageCount").GetValue(engine, null);
                Check(pages > 0, "OpenRecentEntry still opens existing document (pages=" + pages + ")");
            }
            finally
            {
                recent.Clear();
                foreach (string p in backup) recent.Add(p);
                settings.GetType().GetMethod("Save").Invoke(settings, null);
                form.Close();
                form.Dispose();
            }
        }

        private static void Pump(int milliseconds)
        {
            DateTime end = DateTime.Now.AddMilliseconds(milliseconds);
            while (DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
        }

        /// <summary>等条件成立（带超时），代替“睡固定时间再断言”。</summary>
        private static bool WaitFor(Func<bool> condition, int timeoutMs)
        {
            DateTime end = DateTime.Now.AddMilliseconds(timeoutMs);
            while (DateTime.Now < end)
            {
                if (condition()) return true;
                Application.DoEvents();
                Thread.Sleep(15);
            }
            return condition();
        }

        private static void Run(string name, Action body)
        {
            try
            {
                body();
            }
            catch (Exception ex)
            {
                Check(false, name + " threw " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static FieldInfo FindField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException("field not found: " + name + " on " + target.GetType().Name);
            }
            return field;
        }

        private static void Check(bool ok, string what)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ") + what);
            if (!ok) _failures++;
        }

        /// <summary>剪贴板可能被其它进程占用（或无交互会话），此时相关断言记 SKIP 而不是 FAIL。</summary>
        private static bool ClipboardUsable()
        {
            if (_clipboardChecked) return _clipboardUsable;
            _clipboardChecked = true;
            try
            {
                Clipboard.SetText("litereader-clipboard-probe");
                _clipboardUsable = Clipboard.GetText() == "litereader-clipboard-probe";
                Clipboard.Clear();
            }
            catch (Exception)
            {
                _clipboardUsable = false;
            }
            return _clipboardUsable;
        }

        private static void Skip(string what)
        {
            _skipped++;
            Console.WriteLine("SKIP " + what + " (clipboard unavailable)");
        }

        private static object Field(object target, string name)
        {
            return FindField(target, name).GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            FindField(target, name).SetValue(target, value);
        }

        private static object Invoke(object target, string name, params object[] parameters)
        {
            Type type = target.GetType();
            MethodInfo best = null;
            MethodInfo[] all = type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != name) continue;
                ParameterInfo[] ps = all[i].GetParameters();
                if (ps.Length != parameters.Length) continue;
                bool match = true;
                for (int k = 0; k < ps.Length && match; k++)
                {
                    if (parameters[k] == null)
                    {
                        match = !ps[k].ParameterType.IsValueType;
                        continue;
                    }
                    if (!ps[k].ParameterType.IsInstanceOfType(parameters[k])) match = false;
                }
                if (!match) continue;
                if (best != null)
                {
                    throw new InvalidOperationException("ambiguous method: " + name + " on " + type.Name);
                }
                best = all[i];
            }
            if (best == null)
            {
                throw new InvalidOperationException("method not found: " + name + " on " + type.Name);
            }
            return best.Invoke(target, parameters);
        }
    }
}
