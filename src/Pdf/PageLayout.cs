using System;
using System.Drawing;

namespace LiteReader.Pdf
{
    /// <summary>页布局与滚动状态。全部使用 double，避免高 DPI 下的累计误差。</summary>
    internal sealed class PageLayout
    {
        public const int ZoomModeFitWidth = 0;
        public const int ZoomModeFitPage = 1;
        public const int ZoomModeCustom = 2;

        public const double PadLogical = 0.0;   // 页面贴边：去掉四周留白，避免出现"黑框"
        public const double GapLogical = 14.0;

        // 输入：由 MainForm 维护
        public SizeF[] PageSizes;
        public int PageCount;
        public int ViewportWidth = 1;
        public int ViewportHeight = 1;
        public double Dpi = 1.0;
        public bool SinglePage;
        public int SingleIndex;
        public int ZoomMode = ZoomModeFitWidth;
        public double CustomZoom = 1.0;   // 相对 96dpi 的倍数

        // 输出：几何状态
        public double Zoom = 1.0;         // 设备像素 / pt（显示空间）
        public double ScrollX;
        public double ScrollY;
        public double[] PageTops;
        public double ContentWidth;
        public double ContentHeight;
        public double Pad;
        public double Gap;
        public double TopInset;   // 无边框时顶部工具栏占位（连续模式）

        public void Recompute()
        {
            Pad = PadLogical * Dpi;
            Gap = GapLogical * Dpi;
            double vw = ViewportWidth, vh = ViewportHeight;

            if (PageCount <= 0 || PageSizes == null || PageSizes.Length == 0)
            {
                Zoom = 1.0;
                ScrollX = ScrollY = 0;
                ContentWidth = vw;
                ContentHeight = vh;
                PageTops = null;
                return;
            }

            if (SingleIndex < 0) SingleIndex = 0;
            if (SingleIndex >= PageCount) SingleIndex = PageCount - 1;

            if (SinglePage)
            {
                SizeF s = PageSizes[SingleIndex];
                double zx = (vw - 2 * Pad) / Math.Max(1.0, s.Width);
                double zy = (vh - 2 * Pad) / Math.Max(1.0, s.Height);
                Zoom = Math.Max(0.02, Math.Min(zx, zy));
                ScrollX = 0;
                ScrollY = 0;
                ContentWidth = vw;
                ContentHeight = vh;
                PageTops = null;
                return;
            }

            Zoom = ZoomMode == ZoomModeCustom ? CustomZoom * Dpi : FitWidthZoom();

            double maxPx = 0;
            for (int i = 0; i < PageCount; i++)
            {
                double w = PageSizes[i].Width * Zoom;
                if (w > maxPx) maxPx = w;
            }
            ContentWidth = Math.Max(vw, maxPx + 2 * Pad);

            PageTops = new double[PageCount];
            double y = TopInset + Pad;   // 无边框时给顶部工具栏留出位置，避免第一页被盖住
            for (int i = 0; i < PageCount; i++)
            {
                PageTops[i] = y;
                y += PageSizes[i].Height * Zoom + Gap;
            }
            ContentHeight = y - Gap + Pad;
            ClampScroll();
        }

        public double FitWidthZoom()
        {
            double maxW = 1;
            for (int i = 0; i < PageCount; i++)
            {
                if (PageSizes[i].Width > maxW) maxW = PageSizes[i].Width;
            }
            return Math.Max(0.02, (ViewportWidth - 2 * PadLogical * Dpi) / maxW);
        }

        public double FitPageZoom(int index)
        {
            if (PageSizes == null || index < 0 || index >= PageSizes.Length) return 1.0;
            SizeF s = PageSizes[index];
            double zx = (ViewportWidth - 2 * PadLogical * Dpi) / Math.Max(1.0, s.Width);
            double zy = (ViewportHeight - 2 * PadLogical * Dpi) / Math.Max(1.0, s.Height);
            return Math.Max(0.02, Math.Min(zx, zy));
        }

        public void ClampScroll()
        {
            double maxY = Math.Max(0, ContentHeight - ViewportHeight);
            double maxX = Math.Max(0, ContentWidth - ViewportWidth);
            if (ScrollY < 0) ScrollY = 0;
            if (ScrollY > maxY) ScrollY = maxY;
            if (ScrollX < 0) ScrollX = 0;
            if (ScrollX > maxX) ScrollX = maxX;
        }

        public RectangleF PageScreenRect(int index)
        {
            if (PageCount <= 0 || PageSizes == null) return RectangleF.Empty;
            if (index < 0 || index >= PageCount) return RectangleF.Empty;
            SizeF s = PageSizes[index];
            double w = s.Width * Zoom;
            double h = s.Height * Zoom;
            if (SinglePage)
            {
                return new RectangleF(
                    (float)((ViewportWidth - w) / 2.0),
                    (float)((ViewportHeight - h) / 2.0),
                    (float)w, (float)h);
            }
            double x = (ContentWidth - w) / 2.0 - ScrollX;
            double y = PageTops[index] - ScrollY;
            return new RectangleF((float)x, (float)y, (float)w, (float)h);
        }

        public int FirstVisiblePage
        {
            get
            {
                if (PageCount <= 0) return 0;
                if (SinglePage) return SingleIndex;
                int lo = 0, hi = PageCount - 1, best = 0;
                while (lo <= hi)
                {
                    int mid = (lo + hi) / 2;
                    double bottom = PageTops[mid] + PageSizes[mid].Height * Zoom;
                    if (bottom < ScrollY)
                    {
                        lo = mid + 1;
                    }
                    else
                    {
                        best = mid;
                        hi = mid - 1;
                    }
                }
                return best;
            }
        }

        public int LastVisiblePage
        {
            get
            {
                if (PageCount <= 0) return 0;
                if (SinglePage) return SingleIndex;
                int first = FirstVisiblePage;
                int i = first;
                while (i < PageCount - 1)
                {
                    double top = PageTops[i + 1] - ScrollY;
                    if (top > ViewportHeight) break;
                    i++;
                }
                return i;
            }
        }

        /// <summary>滚动到某一页顶部（连续模式）。</summary>
        public void ScrollToPage(int index)
        {
            if (PageCount <= 0 || SinglePage || PageTops == null) return;
            if (index < 0) index = 0;
            if (index >= PageCount) index = PageCount - 1;
            ScrollY = PageTops[index] - Pad;
            ClampScroll();
        }

        /// <summary>把某个页面点滚动到视口内（用于定位）。</summary>
        public void EnsurePagePointVisible(int index, PointF pagePoint)
        {
            if (SinglePage) return;
            RectangleF r = PageScreenRect(index);
            double y = r.Top + pagePoint.Y * Zoom;
            double margin = 80 * Dpi;
            if (y < margin) ScrollY -= (margin - y);
            else if (y > ViewportHeight - margin) ScrollY += (y - (ViewportHeight - margin));
            ClampScroll();
        }

        /// <summary>当前主可见页（连续模式下取视口中线所在页）。</summary>
        public int CurrentPageByViewport
        {
            get
            {
                if (PageCount <= 0) return 0;
                if (SinglePage) return SingleIndex;
                double mid = ScrollY + ViewportHeight / 2.0;
                int best = 0;
                double bestDist = double.MaxValue;
                for (int i = 0; i < PageCount; i++)
                {
                    double top = PageTops[i];
                    double bottom = top + PageSizes[i].Height * Zoom;
                    double dist = 0;
                    if (mid < top) dist = top - mid;
                    else if (mid > bottom) dist = mid - bottom;
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = i;
                    }
                    if (dist == 0) break;
                }
                return best;
            }
        }
    }
}
