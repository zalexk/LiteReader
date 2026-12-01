using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

/// <summary>生成 assets/app.ico：深色圆角方块 + 红色书脊 + 白色 L。</summary>
internal static class MakeIcon
{
    private static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : @"assets\app.ico";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));

        byte[] png256 = Render(256);
        byte[] png64 = Render(64);
        byte[] png32 = Render(32);
        byte[] png16 = Render(16);

        byte[][] images = { png256, png64, png32, png16 };
        int[] sizes = { 256, 64, 32, 16 };

        using (FileStream fs = File.Create(outPath))
        using (BinaryWriter w = new BinaryWriter(fs))
        {
            w.Write((short)0);                          // reserved
            w.Write((short)1);                          // type = icon
            w.Write((short)images.Length);              // count

            int offset = 6 + 16 * images.Length;
            for (int i = 0; i < images.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0);                       // palette size
                w.Write((byte)0);                       // reserved
                w.Write((short)1);                      // color planes
                w.Write((short)32);                     // bits per pixel
                w.Write(images[i].Length);
                w.Write(offset);
                offset += images[i].Length;
            }

            for (int i = 0; i < images.Length; i++)
                w.Write(images[i]);
        }
        Console.WriteLine("wrote " + outPath);
    }

    private static byte[] Render(int size)
    {
        using (Bitmap bmp = new Bitmap(size, size))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Transparent);

                float pad = size * 0.06f;
                float radius = size * 0.18f;
                RectangleF body = new RectangleF(pad, pad, size - 2 * pad, size - 2 * pad);
                using (GraphicsPath path = RoundRect(body, radius))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 30, 32)))
                {
                    g.FillPath(bg, path);
                }

                float barW = size * 0.14f;
                using (SolidBrush red = new SolidBrush(Color.FromArgb(214, 60, 52)))
                {
                    g.FillRectangle(red, pad + size * 0.06f, pad + size * 0.12f, barW, size - 2 * pad - size * 0.24f);
                }

                float x = pad + size * 0.26f;
                float y = pad + size * 0.30f;
                float stemW = Math.Max(1.5f, size * 0.085f);
                float stemH = size * 0.42f;
                using (SolidBrush white = new SolidBrush(Color.FromArgb(246, 246, 248)))
                {
                    g.FillRectangle(white, x, y, stemW, stemH);
                    g.FillRectangle(white, x, y + stemH - stemW, size * 0.30f, stemW);
                }
            }

            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        GraphicsPath path = new GraphicsPath();
        float d = radius * 2f;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
