using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

internal static class GlyphProbe
{
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Render("Segoe Fluent Icons", args.Length > 0 ? args[0] : "glyphs-fluent.png");
        Render("Segoe MDL2 Assets", args.Length > 1 ? args[1] : "glyphs-mdl2.png");
    }

    private static void Render(string familyName, string path)
    {
        const int cols = 16;
        const int cell = 40;
        using (Font icon = new Font(familyName, 20f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Font label = new Font("Consolas", 7f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Bitmap bmp = new Bitmap(cols * cell, 16 * cell))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(32, 32, 36));
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (Brush fg = new SolidBrush(Color.FromArgb(235, 235, 240)))
            using (Brush dim = new SolidBrush(Color.FromArgb(150, 150, 158)))
            {
                for (int i = 0; i < 256; i++)
                {
                    int code = 0xE700 + i;
                    int x = (i % cols) * cell;
                    int y = (i / cols) * cell;
                    string s = char.ConvertFromUtf32(code);
                    g.DrawString(s, icon, fg, x + 8, y + 2);
                    g.DrawString(code.ToString("X4"), label, dim, x + 6, y + 26);
                }
            }
            bmp.Save(path, ImageFormat.Png);
        }
        Console.WriteLine("saved " + path);
    }
}
