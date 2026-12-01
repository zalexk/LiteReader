// 探针：确定 FPDF_RenderPageBitmapWithMatrix 的 matrix/clip 语义。
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using LiteReader.App;
using LiteReader.Pdf;

internal static class ClipProbe
{
    private static Bitmap RenderFull(IntPtr page, int w, int h)
    {
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        IntPtr fb = Pdfium.FPDFBitmap_CreateEx(w, h, 4, data.Scan0, data.Stride);
        try
        {
            Pdfium.FPDFBitmap_FillRect(fb, 0, 0, w, h, 0xFFFFFFFF);
            Pdfium.FPDF_RenderPageBitmap(fb, page, 0, 0, w, h, 0, 1 | 2);
        }
        finally
        {
            Pdfium.FPDFBitmap_Destroy(fb);
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    private static Bitmap RenderVariant(IntPtr page, int w, int h, float a, float b, float c, float d, float e, float f,
        float cl, float ct, float cr, float cb)
    {
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        IntPtr fb = Pdfium.FPDFBitmap_CreateEx(w, h, 4, data.Scan0, data.Stride);
        try
        {
            Pdfium.FPDFBitmap_FillRect(fb, 0, 0, w, h, 0xFFFFFFFF);
            Pdfium.FS_MATRIX m;
            m.a = a; m.b = b; m.c = c; m.d = d; m.e = e; m.f = f;
            Pdfium.FS_RECTF clip;
            clip.left = cl; clip.top = ct; clip.right = cr; clip.bottom = cb;
            Pdfium.FPDF_RenderPageBitmapWithMatrix(fb, page, ref m, ref clip, 1 | 2);
        }
        finally
        {
            Pdfium.FPDFBitmap_Destroy(fb);
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    private static Bitmap RenderViaStart(IntPtr page, int w, int h, int startX, int startY, int sizeX, int sizeY, int rotate)
    {
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        IntPtr fb = Pdfium.FPDFBitmap_CreateEx(w, h, 4, data.Scan0, data.Stride);
        try
        {
            Pdfium.FPDFBitmap_FillRect(fb, 0, 0, w, h, 0xFFFFFFFF);
            Pdfium.FPDF_RenderPageBitmap(fb, page, startX, startY, sizeX, sizeY, rotate, 1 | 2);
        }
        finally
        {
            Pdfium.FPDFBitmap_Destroy(fb);
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    private static double MeanDiff(Bitmap candidate, Bitmap reference, int offsetX, int offsetY)
    {
        long sum = 0;
        long count = 0;
        for (int y = 0; y < candidate.Height; y += 2)
        {
            for (int x = 0; x < candidate.Width; x += 2)
            {
                Color c = candidate.GetPixel(x, y);
                int rx = Math.Min(reference.Width - 1, Math.Max(0, x + offsetX));
                int ry = Math.Min(reference.Height - 1, Math.Max(0, y + offsetY));
                Color r = reference.GetPixel(rx, ry);
                sum += Math.Abs(c.R - r.R) + Math.Abs(c.G - r.G) + Math.Abs(c.B - r.B);
                count += 3;
            }
        }
        return count == 0 ? -1 : sum / (double)count;
    }

    private static int Main(string[] args)
    {
        string file = args.Length > 0 ? args[0] : "samples/4x3-text.pdf";
        string error;
        if (!ResourceDll.EnsureLoaded(out error)) { Console.WriteLine("load fail: " + error); return 3; }
        Pdfium.Initialize();
        Console.WriteLine("engine " + ResourceDll.LoadedPath);
        Console.Out.Flush();
        IntPtr doc = Pdfium.FPDF_LoadDocument(file, null);
        if (doc == IntPtr.Zero) { Console.WriteLine("open fail " + Pdfium.FPDF_GetLastError()); return 3; }
        IntPtr page = Pdfium.FPDF_LoadPage(doc, 0);
        if (page == IntPtr.Zero) { Console.WriteLine("load page fail"); return 3; }
        Pdfium.FS_SIZEF size = new Pdfium.FS_SIZEF();
        Pdfium.FPDF_GetPageSizeByIndexF(doc, 0, ref size);
        Console.WriteLine(string.Format("page {0}x{1}", size.width, size.height));

        Bitmap reference = RenderFull(page, 800, 600);
        reference.Save(Path.Combine("out", "clip-ref.png"), ImageFormat.Png);

        // 瓦片(0,0) 512x512，zoom=1：源区域 0..512 pt 的左上部分
        double zoom = 2.275;
        int devW = (int)Math.Round(800 * zoom);
        int devH = (int)Math.Round(600 * zoom);
        Bitmap refBig = RenderViaStart(page, devW, devH, 0, 0, devW, devH, 0);
        refBig.Save(Path.Combine("out", "clip-refbig.png"), ImageFormat.Png);
        Console.WriteLine(string.Format("ref big {0}x{1}", devW, devH));
        Console.Out.Flush();

        int[][] tiles = new int[][] { new int[] { 1, 0 }, new int[] { 0, 1 } };
        foreach (int[] t in tiles)
        {
            int col = t[0], row = t[1];
            int destW = Math.Min(512, devW - col * 512);
            int destH = Math.Min(512, devH - row * 512);
            float z = (float)zoom;
            float srcX = (float)(col * 512 / zoom);
            float srcY = (float)(row * 512 / zoom);
            for (int variant = 0; variant < 4; variant++)
            {
                float dSign = (variant % 2 == 0) ? 1f : -1f;
                float fSign = (variant < 2) ? -1f : 1f;
                Bitmap bmp = RenderVariant(page, destW, destH, z, 0, 0, dSign * z,
                    -srcX * z, fSign * srcY * z, 0, 0, destW, destH);
                double diff = MeanDiff(bmp, refBig, col * 512, row * 512);
                Console.WriteLine(string.Format("tile {0},{1} d={2} f={3:F1} diff={4:F2}", col, row, dSign, fSign, diff));
                Console.Out.Flush();
                bmp.Dispose();
            }
        }
        refBig.Dispose();
        Console.Out.Flush();
        Pdfium.FPDF_ClosePage(page);
        Pdfium.FPDF_CloseDocument(doc);
        reference.Dispose();
        return 0;
    }
}
