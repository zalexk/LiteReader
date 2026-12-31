using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using LiteReader.App;

namespace LiteReader.Pdf
{
    internal sealed class TileRequest
    {
        public long Generation = 0;   // 文档代次：切换/关闭文档时递增，用于丢弃迟到的旧文档瓦片
        public TileKey Key;
        public int Page;
        public int Col;
        public int Row;
        public float SrcX;      // 显示空间（pt，y 向下）
        public float SrcY;
        public float SrcW;
        public float SrcH;
        public int DestW;       // 目标像素尺寸
        public int DestH;
    }

    internal sealed class TileResult
    {
        public TileRequest Request;
        public Bitmap Bitmap;
    }

    internal sealed class PdfEngineException : Exception
    {
        public readonly int LastError;

        public PdfEngineException(string message, int lastError) : base(message)
        {
            LastError = lastError;
        }
    }

    internal delegate void TileReadyHandler(TileResult result);

    /// <summary>
    /// pdfium 的线程安全门面：所有 pdfium 调用都在这唯一的后台线程上执行。
    /// UI 线程通过同步调用（阻塞直到结果）或异步渲染请求（事件回调在后台线程）访问。
    /// </summary>
    internal sealed class PdfEngine : IDisposable
    {
        private readonly object _gate = new object();
        private readonly Queue<Action> _jobs = new Queue<Action>();
        private readonly ManualResetEvent _signal = new ManualResetEvent(false);
        private readonly Thread _thread;
        private volatile bool _stopped;
        private bool _disposed;

        private IntPtr _document = IntPtr.Zero;
        private string _filePath = "";
        private int _pageCount;
        private SizeF[] _pageSizes = new SizeF[0];
        private int[] _rotations = new int[0];

        private IntPtr _cachedPage = IntPtr.Zero;
        private int _cachedPageIndex = -1;
        private IntPtr _cachedText = IntPtr.Zero;
        private int _cachedTextIndex = -1;

        /// <summary>渲染完成事件：在后台渲染线程上触发，订阅方必须自行切回 UI 线程。</summary>
        public event TileReadyHandler TileReady;

        public PdfEngine()
        {
            Pdfium.Initialize();
            _thread = new Thread(WorkerLoop);
            _thread.IsBackground = true;
            _thread.Name = "LiteReader.PdfEngine";
            _thread.Start();
        }

        public int PageCount
        {
            get { return _pageCount; }
        }

        public string FilePath
        {
            get { return _filePath; }
        }

        public SizeF[] PageSizesSnapshot
        {
            get
            {
                SizeF[] copy = new SizeF[_pageSizes.Length];
                Array.Copy(_pageSizes, copy, _pageSizes.Length);
                return copy;
            }
        }

        public SizeF GetPageSize(int index)
        {
            if (index < 0 || index >= _pageSizes.Length) return new SizeF(612, 792);
            return _pageSizes[index];
        }

        // ---------------- 生命周期 ----------------

        private void WorkerLoop()
        {
            while (!_stopped)
            {
                _signal.WaitOne();
                _signal.Reset();
                while (true)
                {
                    Action job = null;
                    lock (_gate)
                    {
                        if (_jobs.Count > 0) job = _jobs.Dequeue();
                    }
                    if (job == null) break;
                    try
                    {
                        job();
                    }
                    catch (Exception)
                    {
                        // 单个任务失败不影响后续任务；上层通过返回值/异常语义处理
                    }
                }
            }
        }

        private void Post(Action job)
        {
            if (job == null || _stopped) return;
            lock (_gate)
            {
                _jobs.Enqueue(job);
            }
            _signal.Set();
        }

        private T Sync<T>(Func<T> fn)
        {
            return Sync<T>(fn, 15000);
        }

        private T Sync<T>(Func<T> fn, int timeoutMs)
        {
            if (_stopped) throw new ObjectDisposedException("PdfEngine");
            SyncCall<T> call = new SyncCall<T>();
            Action job = delegate
            {
                // 调用方已放弃（超时）时直接跳过，避免超时后仍打开/关闭文档。
                if (call.Abandoned)
                {
                    call.Done.Set();
                    return;
                }
                try
                {
                    call.Result = fn();
                }
                catch (Exception ex)
                {
                    call.Error = ex;
                }
                finally
                {
                    call.Done.Set();
                }
            };
            lock (_gate)
            {
                _jobs.Enqueue(job);
            }
            _signal.Set();
            if (!call.Done.WaitOne(timeoutMs))
            {
                call.Abandoned = true;
                // 超时后后台任务仍可能执行 Done.Set()，因此超时路径不能 Dispose 事件，
                // 否则会在工作线程上抛 ObjectDisposedException；交给 GC 回收。
                throw new TimeoutException(UiStrings.S(UiString.EngineTimeout));
            }
            call.Done.Dispose();
            if (call.Error != null) throw call.Error;
            return call.Result;
        }

        /// <summary>一次同步调用的结果与取消标记（C# 5 不能用 ref 捕获，用类承载）。</summary>
        private sealed class SyncCall<T>
        {
            public T Result;
            public Exception Error;
            public volatile bool Abandoned;
            public readonly ManualResetEvent Done = new ManualResetEvent(false);
        }

        // ---------------- 文档 ----------------

        public void Open(string path, string password)
        {
            Sync<object>(delegate
            {
                // 先完整加载新文档，成功后才关闭旧文档：
                // 打开失败（损坏/密码错误/取消）时用户仍停留在原来的文档和阅读位置。
                IntPtr doc = Pdfium.FPDF_LoadDocument(path, string.IsNullOrEmpty(password) ? null : password);
                if (doc == IntPtr.Zero)
                {
                    int err = Pdfium.FPDF_GetLastError();
                    throw new PdfEngineException(ErrorMessage(err, path), err);
                }

                int pageCount;
                SizeF[] pageSizes;
                int[] rotations;
                try
                {
                    pageCount = Pdfium.FPDF_GetPageCount(doc);
                    if (pageCount <= 0)
                    {
                        throw new PdfEngineException(UiStrings.F(UiString.DocNoPages, path), Pdfium.FPDF_ERR_PAGE);
                    }
                    pageSizes = new SizeF[pageCount];
                    rotations = new int[pageCount];
                    for (int i = 0; i < pageCount; i++)
                    {
                        Pdfium.FS_SIZEF size = new Pdfium.FS_SIZEF();
                        int ok = Pdfium.FPDF_GetPageSizeByIndexF(doc, i, ref size);
                        float w = ok != 0 ? size.width : 612f;
                        float h = ok != 0 ? size.height : 792f;
                        if (w <= 0.5f || h <= 0.5f) { w = 612f; h = 792f; }
                        pageSizes[i] = new SizeF(w, h);
                        rotations[i] = -1;
                    }
                }
                catch (Exception)
                {
                    try { Pdfium.FPDF_CloseDocument(doc); }
                    catch (Exception) { }
                    throw;
                }

                CloseInternal();   // 新文档已完全就绪，此时才丢弃旧文档

                _document = doc;
                _filePath = path;
                _pageCount = pageCount;
                _pageSizes = pageSizes;
                _rotations = rotations;
                return null;
            }, 60000);
        }

        public void CloseDocument()
        {
            Sync<object>(delegate
            {
                CloseInternal();
                return null;
            });
        }

        private void CloseInternal()
        {
            CloseCachedText();
            if (_cachedPage != IntPtr.Zero)
            {
                try { Pdfium.FPDF_ClosePage(_cachedPage); }
                catch (Exception) { }
                _cachedPage = IntPtr.Zero;
                _cachedPageIndex = -1;
            }
            if (_document != IntPtr.Zero)
            {
                try { Pdfium.FPDF_CloseDocument(_document); }
                catch (Exception) { }
                _document = IntPtr.Zero;
            }
            _filePath = "";
            _pageCount = 0;
            _pageSizes = new SizeF[0];
            _rotations = new int[0];
        }

        private void CloseCachedText()
        {
            if (_cachedText != IntPtr.Zero)
            {
                try { Pdfium.FPDFText_ClosePage(_cachedText); }
                catch (Exception) { }
                _cachedText = IntPtr.Zero;
                _cachedTextIndex = -1;
            }
        }

        private static string ErrorMessage(int err, string path)
        {
            switch (err)
            {
                case Pdfium.FPDF_ERR_FILE:
                    return UiStrings.F(UiString.OpenFileFailed, path);
                case Pdfium.FPDF_ERR_FORMAT:
                    return UiStrings.F(UiString.OpenDamaged, path);
                case Pdfium.FPDF_ERR_PASSWORD:
                    return UiStrings.S(UiString.PasswordRequired);
                case Pdfium.FPDF_ERR_SECURITY:
                    return UiStrings.S(UiString.UnsupportedSecurity);
                case Pdfium.FPDF_ERR_PAGE:
                    return UiStrings.S(UiString.PageNotFound);
                default:
                    return UiStrings.F(UiString.OpenCodeFailed, err, path);
            }
        }

        // ---------------- 页面句柄 ----------------

        private IntPtr GetPage(int index)
        {
            if (_document == IntPtr.Zero || index < 0 || index >= _pageCount) return IntPtr.Zero;
            if (_cachedPageIndex == index && _cachedPage != IntPtr.Zero) return _cachedPage;
            CloseCachedText();
            if (_cachedPage != IntPtr.Zero)
            {
                try { Pdfium.FPDF_ClosePage(_cachedPage); }
                catch (Exception) { }
                _cachedPage = IntPtr.Zero;
                _cachedPageIndex = -1;
            }
            _cachedPage = Pdfium.FPDF_LoadPage(_document, index);
            if (_cachedPage != IntPtr.Zero) _cachedPageIndex = index;
            return _cachedPage;
        }

        private IntPtr GetTextPage(int index)
        {
            IntPtr page = GetPage(index);
            if (page == IntPtr.Zero) return IntPtr.Zero;
            if (_cachedTextIndex == index && _cachedText != IntPtr.Zero) return _cachedText;
            CloseCachedText();
            _cachedText = Pdfium.FPDFText_LoadPage(page);
            _cachedTextIndex = _cachedText != IntPtr.Zero ? index : -1;
            return _cachedText;
        }

        // ---------------- 渲染 ----------------

        public void RequestRender(TileRequest request)
        {
            if (request == null) return;
            Post(delegate
            {
                if (_stopped) return;
                TileResult result = RenderOne(request);
                if (result == null)
                {
                    // 渲染失败也要把 request 回传：UI 需要清掉 pending，
                    // 否则该瓦片在当前缩放级别会永久空白。
                    result = new TileResult();
                    result.Request = request;
                }
                TileReadyHandler handler = TileReady;
                if (handler != null)
                {
                    try { handler(result); }
                    catch (Exception) { }
                }
            });
        }

        /// <summary>同步渲染一批瓦片（用于翻页/打开文档时的首帧）。</summary>
        public List<TileResult> RenderNow(List<TileRequest> requests, int timeoutMs)
        {
            if (requests == null || requests.Count == 0) return new List<TileResult>();
            return Sync<List<TileResult>>(delegate
            {
                List<TileResult> results = new List<TileResult>(requests.Count);
                if (_document == IntPtr.Zero) return results;
                for (int i = 0; i < requests.Count; i++)
                {
                    TileResult r = RenderOne(requests[i]);
                    if (r != null) results.Add(r);
                }
                return results;
            }, timeoutMs);
        }

        private TileResult RenderOne(TileRequest request)
        {
            int w = request.DestW;
            int h = request.DestH;
            if (w <= 0 || h <= 0 || w > 4096 || h > 4096) return null;
            IntPtr page = GetPage(request.Page);
            if (page == IntPtr.Zero) return null;

            Bitmap bitmap = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData data = null;
            bool success = false;
            try
            {
                data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                IntPtr pdfBitmap = Pdfium.FPDFBitmap_CreateEx(w, h, Pdfium.FPDFBitmap_BGRA, data.Scan0, data.Stride);
                if (pdfBitmap == IntPtr.Zero) return null;
                try
                {
                    Pdfium.FPDFBitmap_FillRect(pdfBitmap, 0, 0, w, h, 0xFFFFFFFF);
                    float z = (float)(w / (double)request.SrcW);
                    Pdfium.FS_MATRIX matrix = new Pdfium.FS_MATRIX();
                    matrix.a = z;
                    matrix.d = z;
                    matrix.e = -request.SrcX * z;
                    matrix.f = -request.SrcY * z;
                    // 实测（tools/clipprobe.cs，4 个瓦片均与整页渲染逐像素 diff=0）：
                    // FPDF_RenderPageBitmapWithMatrix 的 clip 必须用“目标位图坐标”，
                    // 传页面坐标会把整片瓦片裁错（错位/碎片化）。矩阵 e/f 已把
                    // SrcX/SrcY 平移到目标位图原点，所以 clip 恒为位图矩形。
                    Pdfium.FS_RECTF clip = new Pdfium.FS_RECTF();
                    clip.left = 0;
                    clip.top = 0;
                    clip.right = w;
                    clip.bottom = h;
                    Pdfium.FPDF_RenderPageBitmapWithMatrix(pdfBitmap, page, ref matrix, ref clip,
                        Pdfium.FPDF_ANNOT | Pdfium.FPDF_LCD_TEXT);
                    success = true;
                }
                finally
                {
                    Pdfium.FPDFBitmap_Destroy(pdfBitmap);
                }
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (data != null)
                {
                    try { bitmap.UnlockBits(data); }
                    catch (Exception) { }
                }
                if (!success)
                {
                    try { bitmap.Dispose(); }
                    catch (Exception) { }
                }
            }
            TileResult result = new TileResult();
            result.Request = request;
            result.Bitmap = bitmap;
            return result;
        }

        // ---------------- 文本 ----------------

        public int GetRotation(int index)
        {
            return Sync<int>(delegate
            {
                if (index < 0 || index >= _pageCount || _pageCount == 0) return 0;
                if (_rotations[index] >= 0) return _rotations[index];
                IntPtr page = GetPage(index);
                if (page == IntPtr.Zero) return 0;
                int r = Pdfium.FPDFPage_GetRotation(page) & 3;
                _rotations[index] = r;
                return r;
            });
        }

        public int GetCharCount(int pageIndex)
        {
            return Sync<int>(delegate
            {
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero) return 0;
                return Pdfium.FPDFText_CountChars(tp);
            });
        }

        public int GetCharIndexAtPos(int pageIndex, double x, double y, double tolerance)
        {
            return Sync<int>(delegate
            {
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero) return -1;
                return Pdfium.FPDFText_GetCharIndexAtPos(tp, x, y, tolerance, tolerance);
            });
        }

        public int GetUnicode(int pageIndex, int charIndex)
        {
            return Sync<int>(delegate
            {
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero) return 0;
                return (int)Pdfium.FPDFText_GetUnicode(tp, charIndex);
            });
        }

        public RectangleF? GetCharBox(int pageIndex, int charIndex)
        {
            return Sync<RectangleF?>(delegate
            {
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero) return null;
                double left = 0, right = 0, bottom = 0, top = 0;
                if (Pdfium.FPDFText_GetCharBox(tp, charIndex, ref left, ref right, ref bottom, ref top) == 0) return null;
                return new RectangleF((float)left, (float)bottom, (float)(right - left), (float)(top - bottom));
            });
        }

        /// <summary>返回页面上字符区间对应的矩形（页面空间，y 向上，Top=Bottom+Height 的大值）。</summary>
        public RectangleF[] GetSelectionRects(int pageIndex, int start, int count)
        {
            return Sync<RectangleF[]>(delegate
            {
                List<RectangleF> rects = new List<RectangleF>();
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero || count <= 0) return rects.ToArray();
                int n = Pdfium.FPDFText_CountRects(tp, start, count);
                for (int i = 0; i < n; i++)
                {
                    double left = 0, top = 0, right = 0, bottom = 0;
                    if (Pdfium.FPDFText_GetRect(tp, i, ref left, ref top, ref right, ref bottom) == 0) continue;
                    if (right - left <= 0.01 || top - bottom <= 0.01) continue;
                    rects.Add(new RectangleF((float)left, (float)bottom, (float)(right - left), (float)(top - bottom)));
                }
                return rects.ToArray();
            });
        }

        public string GetText(int pageIndex, int start, int count)
        {
            return Sync<string>(delegate
            {
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero || count <= 0) return "";
                int cap = count + 2;
                IntPtr buffer = Marshal.AllocHGlobal(cap * 2);
                try
                {
                    int written = Pdfium.FPDFText_GetText(tp, start, count, buffer);
                    if (written <= 1) return "";
                    int len = written - 1;   // 去掉结尾 NUL
                    if (len > count) len = count;
                    string s = Marshal.PtrToStringUni(buffer, len);
                    return s == null ? "" : s;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            });
        }

        /// <summary>以 charIndex 为中心找出一个"词"的字符区间。</summary>
        public bool GetWordRange(int pageIndex, int charIndex, out int start, out int count)
        {
            int s = 0, c = 0;
            bool ok = Sync<bool>(delegate
            {
                IntPtr tp = GetTextPage(pageIndex);
                if (tp == IntPtr.Zero) return false;
                int total = Pdfium.FPDFText_CountChars(tp);
                if (charIndex < 0 || charIndex >= total) return false;
                if (!IsWordChar((char)FPDFTextUnicodeSafe(tp, charIndex))) return false;
                int a = charIndex;
                while (a > 0 && IsWordChar((char)FPDFTextUnicodeSafe(tp, a - 1))) a--;
                int b = charIndex;
                while (b + 1 < total && IsWordChar((char)FPDFTextUnicodeSafe(tp, b + 1))) b++;
                s = a;
                c = b - a + 1;
                return true;
            });
            start = s;
            count = c;
            return ok;
        }

        private static uint FPDFTextUnicodeSafe(IntPtr textPage, int index)
        {
            return Pdfium.FPDFText_GetUnicode(textPage, index);
        }

        private static bool IsWordChar(char ch)
        {
            if (char.IsLetterOrDigit(ch)) return true;
            if (ch == '\'' || ch == '\u2019' || ch == '-' || ch == '_') return true;
            return false;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                Sync<object>(delegate
                {
                    CloseInternal();
                    return null;
                }, 3000);
            }
            catch (Exception) { }
            _stopped = true;
            lock (_gate)
            {
                _jobs.Clear();
            }
            _signal.Set();
            bool joined = false;
            try { joined = _thread.Join(1500); }
            catch (Exception) { }
            // 线程可能还卡在 FPDF 调用里；此时关闭事件会让它下次 WaitOne 抛
            // ObjectDisposedException（后台线程未捕获会直接终止进程）。没退出就不关。
            if (joined) _signal.Close();
        }
    }
}
