using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class AboutProbe
{
    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    [STAThread]
    private static void Main(string[] args)
    {
        bool dark = args.Length > 0 && args[0] == "dark";
        string outPath = args.Length > 1 ? args[1] : "about.png";

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Color back = dark ? Color.FromArgb(30, 30, 32) : Color.FromArgb(242, 242, 244);
        Color text = dark ? Color.FromArgb(226, 226, 230) : Color.FromArgb(40, 40, 45);
        Color dim = dark ? Color.FromArgb(148, 148, 154) : Color.FromArgb(126, 126, 134);
        Color accent = dark ? Color.FromArgb(96, 164, 255) : Color.FromArgb(26, 110, 210);

        LiteReader.Ui.AboutDialog dlg = new LiteReader.Ui.AboutDialog(dark, back, text, dim, accent);
        Timer timer = new Timer();
        timer.Interval = 700;
        timer.Tick += delegate { timer.Stop(); Capture(dlg, outPath); dlg.Close(); };
        dlg.Shown += delegate { timer.Start(); };
        Application.Run(dlg);
    }

    private static void Capture(Form f, string path)
    {
        using (Bitmap bmp = new Bitmap(f.Width, f.Height))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                PrintWindow(f.Handle, hdc, 2);
                g.ReleaseHdc(hdc);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
