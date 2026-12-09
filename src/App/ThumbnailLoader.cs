using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using LiteReader.Pdf;

namespace LiteReader.App
{
    /// <summary>
    /// 首页"最近打开"用的首页缩略图。用一条后台线程按需渲染，结果缓存在内存里。
    /// 失败（文件被删/损坏/加密）会被记住，界面退化成文件图标，不反复重试；
    /// 同名文件被替换（修改时间变化）后允许再试一次。
    /// </summary>
    internal sealed class ThumbnailLoader : IDisposable
    {
        /// <summary>实际渲染高度（绘制时会缩小，留一点余量保证清晰）；MainForm 构造时按 DPI 设置。</summary>
        public int RenderHeight = 156;

        private readonly Control _owner;
        private readonly object _sync = new object();
        private readonly Dictionary<string, Bitmap> _cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        // path -> 尝试渲染时的文件时间戳（Ticks）；同名文件被替换后允许重试。
        private readonly Dictionary<string, long> _failed = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _queue = new List<string>();
        private Thread _thread;
        private PdfEngine _engine;
        private bool _stopping;

        public ThumbnailLoader(Control owner)
        {
            _owner = owner;
        }

        public Bitmap Get(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            lock (_sync)
            {
                Bitmap bitmap;
                return _cache.TryGetValue(path, out bitmap) ? bitmap : null;
            }
        }

        public bool Failed(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            lock (_sync) return _failed.ContainsKey(path);
        }

        public void Request(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            lock (_sync)
            {
                if (_cache.ContainsKey(path)) return;
                long stamp;
                if (_failed.TryGetValue(path, out stamp))
                {
                    // 文件被替换过才重试；否则保持"失败不反复重试"的原有行为。
                    if (stamp == Stamp(path)) return;
                    _failed.Remove(path);
                }
                if (_queue.Contains(path)) return;
                _queue.Add(path);
                if (_thread == null)
                {
                    _thread = new Thread(Worker);
                    _thread.IsBackground = true;
                    _thread.Name = "LiteReader.Thumbs";
                    _thread.Start();
                }
                Monitor.PulseAll(_sync);
            }
        }

        private void Worker()
        {
            while (true)
            {
                string path;
                lock (_sync)
                {
                    while (!_stopping && _queue.Count == 0) Monitor.Wait(_sync);
                    if (_stopping) return;
                    path = _queue[0];
                    _queue.RemoveAt(0);
                }

                Bitmap bitmap = null;
                try
                {
                    bitmap = Render(path);
                }
                catch (Exception)
                {
                    bitmap = null;
                }

                lock (_sync)
                {
                    if (_stopping)
                    {
                        if (bitmap != null) bitmap.Dispose();
                        return;
                    }
                    if (bitmap != null) _cache[path] = bitmap;
                    else
                    {
                        // 失败条目按时间戳记账：文件内容更新后 Request 会重试一次。
                        if (_failed.Count >= 64) _failed.Clear();
                        _failed[path] = Stamp(path);
                    }
                }

                try
                {
                    _owner.BeginInvoke(new Action(delegate { _owner.Invalidate(); }));
                }
                catch (Exception)
                {
                    // 窗口已销毁：忽略
                }
            }
        }

        private static long Stamp(string path)
        {
            try { return System.IO.File.GetLastWriteTimeUtc(path).Ticks; }
            catch (Exception) { return 0; }
        }

        private Bitmap Render(string path)
        {
            if (!System.IO.File.Exists(path)) return null;
            if (_engine == null) _engine = new PdfEngine();
            try
            {
                _engine.Open(path, null);
                if (_engine.PageCount <= 0) return null;

                SizeF size = _engine.GetPageSize(0);
                if (size.Width <= 0 || size.Height <= 0) return null;

                int height = RenderHeight;
                int width = (int)Math.Round(height * (double)size.Width / size.Height);
                if (width < 8) width = 8;
                if (width > 640)
                {
                    width = 640;
                    height = (int)Math.Round(width * (double)size.Height / size.Width);
                }

                TileRequest request = new TileRequest();
                request.Key = new TileKey(0, 0, 0, 0);
                request.Page = 0;
                request.Col = 0;
                request.Row = 0;
                request.SrcX = 0f;
                request.SrcY = 0f;
                request.SrcW = size.Width;
                request.SrcH = size.Height;
                request.DestW = width;
                request.DestH = height;

                List<TileRequest> list = new List<TileRequest>();
                list.Add(request);
                List<TileResult> results = _engine.RenderNow(list, 5000);
                return results.Count > 0 ? results[0].Bitmap : null;
            }
            finally
            {
                // 每个"最近打开"都会新建一次 PdfEngine；不关文档会一直占着 PDFium 的
                // 内存与文件句柄，必须在这里释放（渲染结果 Bitmap 是 GDI 副本，不受影响）。
                try { _engine.CloseDocument(); }
                catch (Exception) { }
            }
        }

        public void Dispose()
        {
            Thread thread;
            lock (_sync)
            {
                _stopping = true;
                thread = _thread;
                _thread = null;
                Monitor.PulseAll(_sync);
            }
            bool joined = false;
            if (thread != null)
            {
                try
                {
                    joined = thread.Join(1500);
                }
                catch (Exception)
                {
                }
            }

            List<Bitmap> bitmaps = new List<Bitmap>();
            lock (_sync)
            {
                foreach (Bitmap bitmap in _cache.Values) bitmaps.Add(bitmap);
                _cache.Clear();
            }
            for (int i = 0; i < bitmaps.Count; i++)
            {
                try
                {
                    bitmaps[i].Dispose();
                }
                catch (Exception)
                {
                }
            }

            if (_engine != null && joined)
            {
                // Join 超时说明后台线程还在用这个引擎；此时释放会造成 use-after-free，
                // 宁可留给进程退出回收。
                _engine.Dispose();
                _engine = null;
            }
        }
    }
}
