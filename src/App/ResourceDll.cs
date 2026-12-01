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
        private static string _loadedPath = "";

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryW(string fileName);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectoryW(string path);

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
                    error = "程序资源中缺少 PDF 引擎（pdfium.dll.deflate），请重新构建。";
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
                        if (!File.Exists(candidate) || new FileInfo(candidate).Length == 0)
                        {
                            if (raw == null)
                            {
                                raw = Inflate(compressed);
                                if (raw == null || raw.Length < 1024 * 1024)
                                {
                                    error = "PDF 引擎解压失败（资源损坏）。";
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
                    error = "无法释放 PDF 引擎（所有缓存目录都不可写）：\r\n" + string.Join("\r\n", failures.ToArray());
                    return false;
                }

                // DllImport("pdfium.dll") 依赖同目录搜索：显式把目录加入 DLL 搜索路径
                SetDllDirectoryW(folder);
                IntPtr module = LoadLibraryW(dllPath);
                if (module == IntPtr.Zero)
                {
                    error = "无法加载 PDF 引擎：" + dllPath + "（错误码 " + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + "）";
                    return false;
                }
                _loadedPath = dllPath;
                return true;
            }
            catch (Exception ex)
            {
                error = "初始化 PDF 引擎失败：" + ex.Message;
                return false;
            }
        }

        /// <summary>按优先级给出可用的 pdfium 缓存目录：显式指定 > 便携（exe 旁） > 用户目录 > 临时目录。</summary>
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
            try
            {
                list.Add(Path.Combine(Path.Combine(Path.GetTempPath(), "LiteReader"), "pdfium-" + hash));
            }
            catch (Exception)
            {
            }
            return list.ToArray();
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
