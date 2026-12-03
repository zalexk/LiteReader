using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class UiProbe
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam,
        uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, StringBuilder lParam,
        uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr hWnd, EnumWindowsProc proc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int count);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const uint WM_GETTEXT = 0x000D;
    private const uint WM_CLOSE = 0x0010;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

    private static string ClassNameOf(IntPtr hwnd)
    {
        StringBuilder cls = new StringBuilder(256);
        GetClassName(hwnd, cls, cls.Capacity);
        return cls.ToString();
    }

    private static string Describe(IntPtr hwnd)
    {
        StringBuilder cls = new StringBuilder(256);
        GetClassName(hwnd, cls, cls.Capacity);
        StringBuilder text = new StringBuilder(1024);
        GetWindowText(hwnd, text, text.Capacity);
        RECT rect;
        GetWindowRect(hwnd, out rect);
        return string.Format("class={0} visible={1} rect={2}x{3} max={4} text='{5}'",
            cls, IsWindowVisible(hwnd), rect.Right - rect.Left, rect.Bottom - rect.Top,
            IsZoomed(hwnd), text);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr obj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr dest, int x, int y, int width, int height, IntPtr src, int sx, int sy, uint rop);

    private static int CaptureWindow(IntPtr hwnd, string path, uint flags)
    {
        RECT rect;
        if (!GetWindowRect(hwnd, out rect)) return -2;
        int width = Math.Max(1, rect.Right - rect.Left);
        int height = Math.Max(1, rect.Bottom - rect.Top);
        using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                IntPtr hdc = graphics.GetHdc();
                bool ok;
                try { ok = PrintWindow(hwnd, hdc, flags); }
                finally { graphics.ReleaseHdc(hdc); }
                if (!ok) return 0;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            bitmap.Save(path, ImageFormat.Png);
            Console.WriteLine("  saved " + path + " " + width + "x" + height + " flags=" + flags);
        }
        return 1;
    }

    private static int CaptureScreenArea(IntPtr hwnd, string path)
    {
        RECT rect;
        if (!GetWindowRect(hwnd, out rect)) return -2;
        int width = Math.Max(1, rect.Right - rect.Left);
        int height = Math.Max(1, rect.Bottom - rect.Top);
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr bmp = CreateCompatibleBitmap(screenDc, width, height);
        IntPtr old = SelectObject(memDc, bmp);
        bool ok = BitBlt(memDc, 0, 0, width, height, screenDc, rect.Left, rect.Top, 0x00CC0020 | 0x40000000);
        SelectObject(memDc, old);
        if (ok)
        {
            using (Bitmap bitmap = Image.FromHbitmap(bmp))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                bitmap.Save(path, ImageFormat.Png);
                Console.WriteLine("  saved " + path + " " + width + "x" + height + " (screen)");
            }
        }
        DeleteObject(bmp);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, screenDc);
        return ok ? 1 : 0;
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOPMOST = 0x00000008;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    private static bool IsTopMost(IntPtr hwnd)
    {
        return (GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
    }

    private static void DumpDiag(string exe)
    {
        try
        {
            string log = Path.Combine(Path.GetDirectoryName(exe), ".cache", "diag.log");
            Console.WriteLine("diag: " + log);
            if (!File.Exists(log)) { Console.WriteLine("  (no diag log)"); return; }
            string[] lines = File.ReadAllLines(log);
            int from = Math.Max(0, lines.Length - 80);
            for (int i = from; i < lines.Length; i++) Console.WriteLine("  " + lines[i]);
        }
        catch (Exception ex) { Console.WriteLine("  diag error: " + ex.Message); }
    }

    private static string _outPrefix = "";
    private static bool _noClose;
    private static bool _noPrint;
    private static int _probePid;
    private static uint _pid;

    private static void CaptureProcessWindows(string suffix)
    {
        List<IntPtr> found = new List<IntPtr>();
        EnumWindows(delegate(IntPtr candidate, IntPtr state)
        {
            uint owner;
            GetWindowThreadProcessId(candidate, out owner);
            if (owner == _pid && IsWindowVisible(candidate)) found.Add(candidate);
            return true;
        }, IntPtr.Zero);
        int index = 0;
        foreach (IntPtr w in found)
        {
            Console.WriteLine("  popup " + Describe(w));
            CaptureWindow(w, _outPrefix + "." + suffix + index + ".png", 2);
            index++;
        }
    }

    private static readonly Dictionary<string, int> VkMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "M", 0x4D }, { "DOWN", 0x28 }, { "UP", 0x26 }, { "LEFT", 0x25 }, { "RIGHT", 0x27 },
        { "PAGEUP", 0x21 }, { "PAGEDOWN", 0x22 }, { "HOME", 0x24 }, { "END", 0x23 },
        { "SPACE", 0x20 }, { "F11", 0x7A }, { "ESC", 0x1B }, { "TAB", 0x09 },
        { "RETURN", 0x0D }, { "ENTER", 0x0D }, { "DELETE", 0x2E }
    };

    private static void PostKey(IntPtr hwnd, int vk)
    {
        PostMessage(hwnd, 0x0100, (IntPtr)vk, (IntPtr)0x00000001);
        Thread.Sleep(30);
        PostMessage(hwnd, 0x0101, (IntPtr)vk, unchecked((IntPtr)(int)0xC0000001));
        Thread.Sleep(120);
    }

    private static string ClipboardSummary()
    {
        string result = "clipboard: n/a";
        Thread t = new Thread(delegate()
        {
            try
            {
                if (!Clipboard.ContainsImage()) { result = "clipboard: no image"; return; }
                using (Image img = Clipboard.GetImage())
                {
                    Bitmap bmp = new Bitmap(img);
                    int nonWhite = 0;
                    for (int y = 0; y < bmp.Height; y += 20)
                        for (int x = 0; x < bmp.Width; x += 20)
                        {
                            Color c = bmp.GetPixel(x, y);
                            if (c.R < 240 || c.G < 240 || c.B < 240) nonWhite++;
                        }
                    result = string.Format("clipboard: image {0}x{1} nonWhiteSamples={2}", bmp.Width, bmp.Height, nonWhite);
                    bmp.Dispose();
                }
            }
            catch (Exception ex) { result = "clipboard error: " + ex.Message; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join(4000);
        return result;
    }

    private static IntPtr FindPopupWindow(IntPtr mainHwnd)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows(delegate(IntPtr w, IntPtr l)
        {
            uint pid;
            GetWindowThreadProcessId(w, out pid);
            if ((int)pid != _probePid || w == mainHwnd || !IsWindowVisible(w)) return true;
            string cls = ClassNameOf(w);
            if (cls.IndexOf("IME", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (cls.IndexOf("BroadcastEventWindow", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (cls.IndexOf("GDI", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            RECT r;
            if (!GetWindowRect(w, out r)) return true;
            int width = r.Right - r.Left, height = r.Bottom - r.Top;
            if (width < 80 || height < 40) return true;
            found = w;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static void DumpProcessWindows()
    {
        Console.WriteLine("  working area=" + SystemInformation.WorkingArea);
        Console.WriteLine("  top-level windows after actions:");
        EnumWindows(delegate(IntPtr w, IntPtr l)
        {
            uint pid;
            GetWindowThreadProcessId(w, out pid);
            if ((int)pid != _probePid) return true;
            Console.WriteLine("    " + Describe(w));
            return true;
        }, IntPtr.Zero);
    }

    private static int MouseLParam(int x, int y) { return (y << 16) | (x & 0xFFFF); }

    private static void PostDrag(IntPtr hwnd, int x1, int y1, int x2, int y2)
    {
        PostMessage(hwnd, 0x0201, (IntPtr)1, (IntPtr)MouseLParam(x1, y1));
        Thread.Sleep(60);
        int steps = 8;
        for (int i = 1; i <= steps; i++)
        {
            int x = x1 + (x2 - x1) * i / steps;
            int y = y1 + (y2 - y1) * i / steps;
            PostMessage(hwnd, 0x0200, (IntPtr)1, (IntPtr)MouseLParam(x, y));
            Thread.Sleep(25);
        }
        PostMessage(hwnd, 0x0202, (IntPtr)0, (IntPtr)MouseLParam(x2, y2));
        Thread.Sleep(200);
    }

    private static void RunActions(IntPtr hwnd, string spec)
    {
        if (string.IsNullOrEmpty(spec)) return;
        string[] tokens = spec.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string raw in tokens)
        {
            string token = raw.Trim();
            if (token.Length == 0) continue;
            string lower = token.ToLowerInvariant();
            Console.WriteLine("action: " + token);
            if (lower.StartsWith("wait:"))
            {
                Thread.Sleep(int.Parse(token.Substring(5)));
            }
            else if (lower.StartsWith("shot:"))
            {
                CaptureWindow(hwnd, token.Substring(5), 2);
            }
            else if (lower == "hotkey")
            {
                PostMessage(hwnd, 0x0312, (IntPtr)0x4C52, IntPtr.Zero);
                Thread.Sleep(700);
                Console.WriteLine("  " + ClipboardSummary());
            }
            else if (lower.StartsWith("drag:"))
            {
                string[] xy = token.Substring(5).Split(new char[] { ';' });
                PostDrag(hwnd, int.Parse(xy[0]), int.Parse(xy[1]), int.Parse(xy[2]), int.Parse(xy[3]));
            }
            else if (lower.StartsWith("move:"))
            {
                string[] xy = token.Substring(5).Split(new char[] { ';' });
                PostMessage(hwnd, 0x0200, (IntPtr)0, (IntPtr)MouseLParam(int.Parse(xy[0]), int.Parse(xy[1])));
                Thread.Sleep(250);
            }
            else if (lower.StartsWith("wheel:"))
            {
                int delta = lower.EndsWith("up") ? 120 : -120;
                PostMessage(hwnd, 0x020A, (IntPtr)(delta << 16), (IntPtr)MouseLParam(400, 400));
                Thread.Sleep(120);
            }
            else if (lower == "clickmax")
            {
                // 点击顶部条上的最大化按钮（右起第二个：关闭、最大化、最小化、置顶）
                RECT rc;
                GetClientRect(hwnd, out rc);
                double sc = GetDpiForWindow(hwnd) / 96.0;
                int bsize = (int)Math.Round(26 * sc) - (int)Math.Round(8 * sc);
                int gap = Math.Max(1, (int)Math.Round(2 * sc));
                int margin = (int)Math.Round(10 * sc);
                int x = rc.Right - margin - (bsize + gap) - bsize / 2;
                int y = (int)Math.Round(4 * sc) + bsize / 2;
                Console.WriteLine("  clickmax at " + x + "," + y + " client=" + rc.Right + "x" + rc.Bottom);
                PostMessage(hwnd, 0x0200, (IntPtr)0, (IntPtr)MouseLParam(x, y));
                Thread.Sleep(350);
                PostMessage(hwnd, 0x0201, (IntPtr)1, (IntPtr)MouseLParam(x, y));
                Thread.Sleep(40);
                PostMessage(hwnd, 0x0202, (IntPtr)0, (IntPtr)MouseLParam(x, y));
                Thread.Sleep(600);
            }
            else if (lower.StartsWith("rclick:"))
            {
                string[] xy = token.Substring(7).Split(new char[] { ';' });
                int x = int.Parse(xy[0]), y = int.Parse(xy[1]);
                PostMessage(hwnd, 0x0204, (IntPtr)2, (IntPtr)MouseLParam(x, y));
                PostMessage(hwnd, 0x0205, (IntPtr)0, (IntPtr)MouseLParam(x, y));
                Thread.Sleep(500);
                CaptureProcessWindows("popup");
            }
            else if (lower == "dumpwindows")
            {
                DumpProcessWindows();
            }
            else if (lower.StartsWith("popup:"))
            {
                IntPtr popup = FindPopupWindow(hwnd);
                if (popup == IntPtr.Zero) Console.WriteLine("  no popup window");
                else
                {
                    Console.WriteLine("  popup hwnd=0x" + popup.ToInt64().ToString("X") + " " + Describe(popup));
                    string[] keys = token.Substring(6).Split(new char[] { ';' });
                    foreach (string k in keys)
                    {
                        IntPtr target = FindPopupWindow(hwnd);
                        if (target == IntPtr.Zero) target = popup;
                        int vk;
                        if (VkMap.TryGetValue(k.Trim(), out vk)) PostKey(target, vk);
                        else Console.WriteLine("  unknown key " + k);
                        Thread.Sleep(140);
                        Console.WriteLine("    key " + k.Trim() + " -> hwnd=0x" + target.ToInt64().ToString("X"));
                    }
                }
            }
            else if (lower.StartsWith("sizing:"))
            {
                string[] sp = token.Substring(7).Split(new char[] { ';' });
                int edge = int.Parse(sp[0]);
                int sw = int.Parse(sp[1]), sh = int.Parse(sp[2]);
                RECT rc = new RECT();
                rc.Right = sw;
                rc.Bottom = sh;
                PostMessage(hwnd, 0x0231, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(80);
                SendMessage(hwnd, 0x0214, (IntPtr)edge, ref rc);
                Console.WriteLine("  sizing edge=" + edge + " proposed=" + sw + "x" + sh +
                    " -> " + (rc.Right - rc.Left) + "x" + (rc.Bottom - rc.Top));
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, rc.Right - rc.Left, rc.Bottom - rc.Top, 0x0002 | 0x0004 | 0x0010);
                Thread.Sleep(300);
                PostMessage(hwnd, 0x0232, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(400);
                Console.WriteLine("  after sizing: " + Describe(hwnd));
            }
            else if (lower.StartsWith("resize:"))
            {
                string[] wh = token.Substring(7).Split(new char[] { ';' });
                int rw = int.Parse(wh[0]), rh = int.Parse(wh[1]);
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, rw, rh, 0x0002 | 0x0004 | 0x0010);
                Thread.Sleep(500);
                Console.WriteLine("  after resize " + rw + "x" + rh + ": " + Describe(hwnd));
            }
            else if (lower == "clip")
            {
                Console.WriteLine("  " + ClipboardSummary());
            }
            else
            {
                int vk;
                if (VkMap.TryGetValue(token, out vk)) PostKey(hwnd, vk);
                else Console.WriteLine("  unknown key " + token);
            }
        }
        Thread.Sleep(700);
    }

    private static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("usage: uiprobe.exe <exe> <pdf> <out.png>");
            return 2;
        }
        try { SetProcessDPIAware(); } catch (Exception) { }
        string exe = Path.GetFullPath(args[0]);
        string pdf = Path.GetFullPath(args[1]);
        string outPath = Path.GetFullPath(args[2]);
        string actions = args.Length > 3 ? args[3] : "";
        _noClose = actions.IndexOf("noclose", StringComparison.OrdinalIgnoreCase) >= 0;
        _noPrint = actions.IndexOf("noprint", StringComparison.OrdinalIgnoreCase) >= 0;
        _outPrefix = outPath;

        // 测试卫生：清掉上次运行留下的设置与日志，保证每次从默认状态启动
        try
        {
            string exeDir = Path.GetDirectoryName(exe);
            string ini = Path.Combine(exeDir, "settings.ini");
            if (File.Exists(ini) && Environment.GetEnvironmentVariable("LITEREADER_KEEP_SETTINGS") != "1") File.Delete(ini);
            string logDir = Path.Combine(exeDir, ".cache");
            string logFile = Path.Combine(logDir, "diag.log");
            if (File.Exists(logFile)) File.Delete(logFile);
        }
        catch (Exception) { }

        string extra = actions.IndexOf("dark", StringComparison.OrdinalIgnoreCase) >= 0 ? " --dark" : "";
        Console.WriteLine("launch args: " + "\"" + pdf + "\"" + extra);
        ProcessStartInfo info = new ProcessStartInfo(exe, "\"" + pdf + "\"" + extra);
        info.EnvironmentVariables["LITEREADER_DIAG"] = "1";
        info.UseShellExecute = false;
        Process proc = Process.Start(info);
        IntPtr hwnd = IntPtr.Zero;
        Stopwatch clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 20000)
        {
            Thread.Sleep(200);
            proc.Refresh();
            if (proc.HasExited)
            {
                Console.WriteLine("exited early, code=" + proc.ExitCode);
                return 3;
            }
            if (proc.MainWindowHandle != IntPtr.Zero)
            {
                hwnd = proc.MainWindowHandle;
                break;
            }
        }
        if (hwnd == IntPtr.Zero)
        {
            Console.WriteLine("no window in 20s");
            proc.Kill();
            return 4;
        }
        Console.WriteLine("main window after " + clock.ElapsedMilliseconds + " ms");
        Thread.Sleep(1200);

        uint pid = (uint)proc.Id;
        _pid = pid;
        List<IntPtr> windows = new List<IntPtr>();
        EnumWindows(delegate(IntPtr candidate, IntPtr state)
        {
            uint owner;
            GetWindowThreadProcessId(candidate, out owner);
            if (owner == pid) windows.Add(candidate);
            return true;
        }, IntPtr.Zero);
        Console.WriteLine("top-level windows: " + windows.Count);
        foreach (IntPtr w in windows)
        {
            Console.WriteLine("  " + Describe(w));
            EnumChildWindows(w, delegate(IntPtr child, IntPtr state)
            {
                Console.WriteLine("    child " + Describe(child));
                return true;
            }, IntPtr.Zero);
        }

        _probePid = proc.Id;
        RunActions(hwnd, actions);

        proc.Refresh();
        Console.WriteLine(string.Format("ws={0:F1}MB threads={1}", proc.WorkingSet64 / 1048576.0, proc.Threads.Count));
        IntPtr result;
        IntPtr ok = SendMessageTimeout(hwnd, WM_GETTEXT, IntPtr.Zero, IntPtr.Zero, SMTO_ABORTIFHUNG, 2000, out result);
        Console.WriteLine("responsive=" + (ok != IntPtr.Zero));
        Console.WriteLine("topmost=" + IsTopMost(hwnd) + " exstyle=0x" + GetWindowLong(hwnd, GWL_EXSTYLE).ToString("X8"));

        Console.WriteLine("captures:");
        int rc0 = _noPrint ? 0 : CaptureWindow(hwnd, outPath + ".pw0.png", 0);
        int rc2 = _noPrint ? 0 : CaptureWindow(hwnd, outPath + ".pw2.png", 2);
        int rcs = CaptureScreenArea(hwnd, outPath + ".screen.png");
        Console.WriteLine("captures done  pw0=" + rc0 + " pw2=" + rc2 + " screen=" + rcs);

        if (_noClose) { try { proc.Kill(); } catch (Exception) { } return 0; }
        foreach (IntPtr w in windows) PostMessage(w, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        if (!proc.WaitForExit(4000))
        {
            Console.WriteLine("close timeout, killing");
            proc.Kill();
            proc.WaitForExit(3000);
        }
        Console.WriteLine("exit code=" + proc.ExitCode);
        DumpDiag(exe);
        return 0;
    }
}
