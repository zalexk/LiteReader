using System;
using System.Drawing;

namespace LiteReader.Pdf
{
    /// <summary>
    /// 显示空间（pdfium 渲染结果：已应用 /Rotate，y 向下，原点左上）与
    /// 页面空间（pdfium 文本 API：未旋转，y 向上，原点左下）之间的坐标变换。
    /// 四个角度的公式已用实测标记页逐点验证。
    /// </summary>
    internal static class PageTransform
    {
        /// <summary>未旋转页尺寸（pt）。display 为带旋转的显示尺寸，rotation 为 0..3（顺时针 90 度步进）。</summary>
        public static SizeF UnrotatedSize(SizeF display, int rotation)
        {
            if (rotation == 1 || rotation == 3)
                return new SizeF(display.Height, display.Width);
            return display;
        }

        /// <summary>显示空间点（y 向下）→ 页面空间点（y 向上，未旋转）。</summary>
        public static PointF DisplayToPage(PointF p, SizeF display, int rotation)
        {
            SizeF u = UnrotatedSize(display, rotation);
            float w = u.Width, h = u.Height;
            switch (rotation)
            {
                case 1: return new PointF(p.Y, p.X);
                case 2: return new PointF(w - p.X, p.Y);
                case 3: return new PointF(w - p.Y, h - p.X);
                default: return new PointF(p.X, h - p.Y);
            }
        }

        /// <summary>页面空间点（y 向上）→ 显示空间点（y 向下）。</summary>
        public static PointF PageToDisplay(PointF p, SizeF display, int rotation)
        {
            SizeF u = UnrotatedSize(display, rotation);
            float w = u.Width, h = u.Height;
            switch (rotation)
            {
                case 1: return new PointF(p.Y, p.X);
                case 2: return new PointF(w - p.X, p.Y);
                case 3: return new PointF(h - p.Y, w - p.X);
                default: return new PointF(p.X, h - p.Y);
            }
        }

        /// <summary>页面空间矩形（y 向上）→ 显示空间矩形（y 向下）。</summary>
        public static RectangleF PageRectToDisplay(RectangleF r, SizeF display, int rotation)
        {
            PointF a = PageToDisplay(new PointF(r.Left, r.Top), display, rotation);
            PointF b = PageToDisplay(new PointF(r.Right, r.Bottom), display, rotation);
            float x = Math.Min(a.X, b.X);
            float y = Math.Min(a.Y, b.Y);
            return new RectangleF(x, y, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }
    }
}
