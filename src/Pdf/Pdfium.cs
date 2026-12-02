using System;
using System.Runtime.InteropServices;

namespace LiteReader.Pdf
{
    /// <summary>pdfium 的 P/Invoke 声明。DLL 由 ResourceDll 在启动时从 exe 资源释放并加载。</summary>
    internal static class Pdfium
    {
        public const string Dll = "pdfium.dll";

        // FPDF_GetLastError 返回值
        public const int FPDF_ERR_SUCCESS = 0;
        public const int FPDF_ERR_UNKNOWN = 1;
        public const int FPDF_ERR_FILE = 2;
        public const int FPDF_ERR_FORMAT = 3;
        public const int FPDF_ERR_PASSWORD = 4;
        public const int FPDF_ERR_SECURITY = 5;
        public const int FPDF_ERR_PAGE = 6;

        public const int FPDFBitmap_BGRA = 4;

        public const int FPDF_ANNOT = 0x01;
        public const int FPDF_LCD_TEXT = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        public struct FS_MATRIX
        {
            public float a, b, c, d, e, f;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FS_RECTF
        {
            public float left, top, right, bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FS_SIZEF
        {
            public float width, height;
        }

        private static bool _libraryInitialized;

        /// <summary>进程内只初始化一次 pdfium；未初始化时调用页面/渲染 API 会直接崩溃。</summary>
        public static void Initialize()
        {
            if (_libraryInitialized) return;
            _libraryInitialized = true;
            FPDF_InitLibrary();
        }

        public static void Shutdown()
        {
            if (!_libraryInitialized) return;
            _libraryInitialized = false;
            try { FPDF_DestroyLibrary(); }
            catch (Exception) { }
        }

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDF_InitLibrary();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDF_DestroyLibrary();

        // pdfium 在 Windows 上按 UTF-8 解释文件路径；用 LPStr 会走系统 ACP，
        // 中文/日文等非 ANSI 路径会被转成乱码，表现为“无法打开文件”。
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr FPDF_LoadDocument(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string filePath,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string password);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDF_GetLastError();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDF_GetPageCount(IntPtr document);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDF_GetPageSizeByIndexF(IntPtr document, int index, ref FS_SIZEF size);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr FPDF_LoadPage(IntPtr document, int index);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDF_ClosePage(IntPtr page);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDF_CloseDocument(IntPtr document);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFPage_GetRotation(IntPtr page);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr FPDFBitmap_CreateEx(int width, int height, int format, IntPtr firstScan, int stride);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDFBitmap_FillRect(IntPtr bitmap, int left, int top, int width, int height, uint color);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDFBitmap_Destroy(IntPtr bitmap);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDF_RenderPageBitmap(
            IntPtr bitmap, IntPtr page, int startX, int startY, int sizeX, int sizeY, int rotate, int flags);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDF_RenderPageBitmapWithMatrix(IntPtr bitmap, IntPtr page,
            ref FS_MATRIX matrix, ref FS_RECTF clipping, int flags);

        // ---- 文本 ----

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr FPDFText_LoadPage(IntPtr page);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void FPDFText_ClosePage(IntPtr textPage);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFText_CountChars(IntPtr textPage);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint FPDFText_GetUnicode(IntPtr textPage, int index);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFText_GetText(IntPtr textPage, int startIndex, int count, IntPtr result);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFText_GetCharBox(IntPtr textPage, int index,
            ref double left, ref double right, ref double bottom, ref double top);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFText_GetCharIndexAtPos(IntPtr textPage,
            double x, double y, double xTolerance, double yTolerance);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFText_CountRects(IntPtr textPage, int startIndex, int count);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int FPDFText_GetRect(IntPtr textPage, int rectIndex,
            ref double left, ref double top, ref double right, ref double bottom);
    }
}
