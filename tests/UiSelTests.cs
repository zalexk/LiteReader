using System;
using System.Collections;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using LiteReader;
using LiteReader.App;

namespace LiteReaderTests
{
    /// <summary>界面级自检：文字选择、复制、旋转页高亮矩形、窗口比例与菜单状态。</summary>
    internal static class UiSelTests
    {
        private static int _failures;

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

            TestNormal(normal);
            TestAspectResize(normal);
            TestRotated(rotated);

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
                object layout = Field(form, "_layout");
                Invoke(form, "BeginSelection", 0, new PointF(70f, 213f), false);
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
                Check(all.Length > 40 && all.Contains("800 x 600 pt"), "page text len=" + all.Length);
                IList allRects = (IList)Field(form, "_selRects");
                Check(allRects.Count > 0, "page selection rects=" + allRects.Count);

                // 4) 复制到剪贴板
                Invoke(form, "CopySelection");
                Pump(300);
                string clip = "";
                try { clip = Clipboard.GetText(); }
                catch (Exception) { }
                Check(clip.Contains("4:3 slide 1"), "clipboard len=" + clip.Length);
            }
            finally
            {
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

            Check(!MenuItemEnabled(form, UiString.MenuLockAspect), "aspect: 连续滚动时锁定比例置灰");
            Check(!MenuItemEnabled(form, UiString.MenuFollowAspect), "aspect: 连续滚动时比例跟随置灰");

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
            Check(MenuItemEnabled(form, UiString.MenuLockAspect), "aspect: 单页时锁定比例可用");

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

        private static bool MenuItemEnabled(MainForm form, UiString id)
        {
            ContextMenuStrip menu = (ContextMenuStrip)Invoke(form, "BuildContextMenu");
            if (menu == null) return false;
            ToolStripMenuItem window = FindMenuItem(menu.Items, UiStrings.S(UiString.MenuWindow));
            ToolStripMenuItem item = window == null ? null : FindMenuItem(window.DropDownItems, UiStrings.S(id));
            bool enabled = item != null && item.Enabled;
            menu.Dispose();
            return enabled;
        }

        private static ToolStripMenuItem FindMenuItem(ToolStripItemCollection items, string text)
        {
            foreach (ToolStripItem item in items)
            {
                ToolStripMenuItem mi = item as ToolStripMenuItem;
                if (mi != null && mi.Text != null && mi.Text.StartsWith(text)) return mi;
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

        private static void Pump(int milliseconds)
        {
            DateTime end = DateTime.Now.AddMilliseconds(milliseconds);
            while (DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
        }

        private static void Check(bool ok, string what)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ") + what);
            if (!ok) _failures++;
        }

        private static object Field(object target, string name)
        {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static object Invoke(object target, string name, params object[] parameters)
        {
            return target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, parameters);
        }
    }
}
