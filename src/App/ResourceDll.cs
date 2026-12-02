using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LiteReader.App
{
    /// <summary>从 exe 内嵌资源释放 pdfium.dll 并加载（绿色单文件运行的关键）。</summary>
    internal static class ResourceDll
    {
        private const string ResourceName = "pdfium.dll.deflate";
        private const long PdfiumSize = 7260672;
        private const string PdfiumSha256 =
            "FB898A1F5ACE57805834F390407500BDB6EF93EFF326A252AD334A8AAE809D8E";
        private static string _loadedPath = "";

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryW(string fileName);

        public static string LoadedPath
        {
            get { return _loadedPath; }
        }

        /// <summary>释放并加载 pdfium，失败时返回 false 并给出提示。</summary>
        public static bool EnsureLoaded(out string error)
        {
            error = "";
            try
            {
                byte[] compressed = ReadResource(ResourceName);
                if (compressed == null || compressed.Length == 0)
                {
                    error = UiStrings.S(UiString.EngineMissing);
                    return false;
                }
                string hash = Sha256(compressed).Substring(0, 16);
                string folder = null;
                string dllPath = null;
                byte[] raw = null;
                List<string> failures = new List<string>();
                foreach (string candidateDir in CandidateDirectories(hash))
                {
                    try
                    {
                        Directory.CreateDirectory(candidateDir);
                        string candidate = Path.Combine(candidateDir, "pdfium.dll");
                        if (!IsValidPdfium(candidate))
                        {
                            if (raw == null)
                            {
                                raw = Inflate(compressed);
                                if (raw == null || raw.Length < 1024 * 1024)
                                {
                                    error = UiStrings.S(UiString.EngineInflateFailed);
                                    return false;
                                }
                            }
                            string temp = candidate + ".tmp";
                            File.WriteAllBytes(temp, raw);
                            if (File.Exists(candidate)) File.Delete(candidate);
                            File.Move(temp, candidate);
                        }
                        folder = candidateDir;
                        dllPath = candidate;
                        break;
                    }
                    catch (Exception ex)
                    {
                        failures.Add(candidateDir + " -> " + ex.Message);
                    }
                }
                if (dllPath == null)
                {
                    error = UiStrings.F(UiString.EngineNoDir, string.Join("\r\n", failures.ToArray()));
                    return false;
                }

                // 按完整路径加载：模块一旦加载，DllImport("pdfium.dll") 会按模块名命中它，
                // 因此不需要 SetDllDirectory 去改进程级 DLL 搜索路径——那正是恶意加载器的常用特征。
                IntPtr module = LoadLibraryW(dllPath);
                if (module == IntPtr.Zero)
                {
                    error = UiStrings.F(UiString.EngineLoadFailed, dllPath, System.Runtime.InteropServices.Marshal.GetLastWin32Error());
                    return false;
                }
                _loadedPath = dllPath;
                return true;
            }
            catch (Exception ex)
            {
                error = UiStrings.F(UiString.EngineInitFailed, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 按优先级给出可用的 pdfium 缓存目录：显式指定 > 便携（exe 旁） > 用户目录。
        /// 刻意不使用 %TEMP%：「往临时目录释放 DLL 再 LoadLibrary」是恶意加载器的典型行为，
        /// 杀软的启发式会因此把整个程序判成释放器（dropper）。
        /// </summary>
        private static string[] CandidateDirectories(string hash)
        {
            List<string> list = new List<string>();
            string custom = Environment.GetEnvironmentVariable("LITEREADER_HOME");
            if (!string.IsNullOrEmpty(custom))
            {
                list.Add(Path.Combine(custom, "pdfium-" + hash));
            }
            try
            {
                string exeDir = Path.GetDirectoryName(typeof(ResourceDll).Assembly.Location);
                if (!string.IsNullOrEmpty(exeDir))
                {
                    list.Add(Path.Combine(Path.Combine(exeDir, ".cache"), "pdfium-" + hash));
                }
            }
            catch (Exception)
            {
            }
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
            {
                list.Add(Path.Combine(Path.Combine(local, "LiteReader"), "pdfium-" + hash));
            }
            return list.ToArray();
        }

        /// <summary>缓存文件可能是上次崩溃/磁盘错误留下的半截文件，不能只看“存在且非空”。</summary>
        private static bool IsValidPdfium(string path)
        {
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length != PdfiumSize) return false;
                string hash = Sha256(File.ReadAllBytes(path));
                return string.Equals(hash, PdfiumSha256, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static byte[] ReadResource(string name)
        {
            using (Stream s = typeof(ResourceDll).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        private static byte[] Inflate(byte[] data)
        {
            using (MemoryStream input = new MemoryStream(data))
            using (System.IO.Compression.DeflateStream deflate = new System.IO.Compression.DeflateStream(input, System.IO.Compression.CompressionMode.Decompress))
            using (MemoryStream output = new MemoryStream(8 * 1024 * 1024))
            {
                byte[] buffer = new byte[64 * 1024];
                int n;
                while ((n = deflate.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, n);
                }
                return output.ToArray();
            }
        }

        private static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
