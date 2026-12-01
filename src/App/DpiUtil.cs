using System;
using System.Drawing;

namespace LiteReader.App
{
    /// <summary>屏幕 DPI 缩放系数（1.0 = 96dpi）。用于把逻辑尺寸换算成设备像素。</summary>
    internal static class DpiUtil
    {
        private static float _scale = -1f;

        public static float Scale
        {
            get
            {
                if (_scale > 0) return _scale;
                try
                {
                    using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    {
                        _scale = g.DpiX / 96f;
                    }
                }
                catch (Exception)
                {
                    _scale = 1f;
                }
                if (_scale < 0.5f) _scale = 0.5f;
                if (_scale > 4f) _scale = 4f;
                return _scale;
            }
        }

        public static int Px(double logical)
        {
            int v = (int)Math.Round(logical * Scale);
            return v < 1 ? 1 : v;
        }
    }
}
