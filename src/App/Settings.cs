using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LiteReader.App
{
    /// <summary>settings.ini：与 exe 同目录；目录不可写时回落到 %APPDATA%\LiteReader。</summary>
    internal sealed class Settings
    {
        public int X = -1;
        public int Y = -1;
        public int Width = 1100;
        public int Height = 850;
        public bool Maximized;
        public bool TopMost;
        public bool Borderless = true;
        public string Theme = "auto";        // auto=跟随系统 light=日间 dark=暗黑
        public string Language = "auto";     // auto=跟随系统 zh-cn=简体 zh-tw=繁体 en=英文
        public bool SinglePageMode;
        public int ZoomMode;                 // 0=适合宽度 1=适合页面 2=自定义
        public double CustomZoom = 1.0;
        public bool GlobalScreenshot;
        /// <summary>选中文字后是否自动复制到剪贴板；默认关闭，只高亮选区，用户自行 Ctrl+C。</summary>
        public bool AutoCopySelection;
        public bool FollowPageAspect = true;
        public bool LockAspect = true;
        public bool OpenLastOnStart;
        /// <summary>启动时检查 GitHub Release；默认开启，可在右键菜单关闭。</summary>
        public bool AutoCheckUpdate = true;
        /// <summary>上次检查更新时间（Unix 秒）；用于把自动检查限制为每天最多一次。</summary>
        public long LastUpdateCheckUtc;
        public int CacheLimitMb = 192;
        public string LastFile = "";
        public bool FirstRun;
        public List<string> Recent = new List<string>();

        private static string _path;

        public static string FilePath
        {
            get
            {
                if (_path == null) _path = ResolvePath();
                return _path;
            }
        }

        private static string ResolvePath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                string probe = Path.Combine(exeDir, ".lr_write_test");
                File.WriteAllText(probe, "x");
                File.Delete(probe);
                return Path.Combine(exeDir, "settings.ini");
            }
            catch (Exception)
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LiteReader");
                try { Directory.CreateDirectory(dir); }
                catch (Exception) { }
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(FilePath))
                {
                    s.FirstRun = true;
                    return s;
                }
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("[")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    s.Apply(key, value);
                }
            }
            catch (Exception)
            {
                // 配置损坏时退回默认值
            }
            return s;
        }

        private void Apply(string key, string value)
        {
            switch (key)
            {
                case "X": X = Int(value, X); break;
                case "Y": Y = Int(value, Y); break;
                case "Width": Width = Math.Max(320, Int(value, Width)); break;
                case "Height": Height = Math.Max(240, Int(value, Height)); break;
                case "Maximized": Maximized = Bool(value, Maximized); break;
                case "TopMost": TopMost = Bool(value, TopMost); break;
                case "Borderless": Borderless = Bool(value, Borderless); break;
                case "Theme": Theme = NormalizeTheme(value); break;
                case "Language": Language = NormalizeLanguage(value); break;
                case "DarkTheme": if (Theme == "auto") Theme = Bool(value, false) ? "dark" : "light"; break;
                case "SinglePageMode": SinglePageMode = Bool(value, SinglePageMode); break;
                case "ZoomMode": ZoomMode = Int(value, ZoomMode); break;
                case "CustomZoom": CustomZoom = Double(value, CustomZoom); break;
                case "GlobalScreenshot": GlobalScreenshot = Bool(value, GlobalScreenshot); break;
                case "AutoCopySelection": AutoCopySelection = Bool(value, AutoCopySelection); break;
                case "FollowPageAspect": FollowPageAspect = Bool(value, FollowPageAspect); break;
                case "LockAspect": LockAspect = Bool(value, LockAspect); break;
                case "OpenLastOnStart": OpenLastOnStart = Bool(value, OpenLastOnStart); break;
                case "AutoCheckUpdate": AutoCheckUpdate = Bool(value, AutoCheckUpdate); break;
                case "LastUpdateCheck": LastUpdateCheckUtc = Long(value, LastUpdateCheckUtc); break;
                case "CacheLimitMb": CacheLimitMb = Math.Max(32, Math.Min(2048, Int(value, CacheLimitMb))); break;
                case "LastFile": LastFile = value; break;
                default:
                    if (key.StartsWith("Recent"))
                    {
                        if (Recent.Count < 8 && value.Length > 0) Recent.Add(value);
                    }
                    break;
            }
        }

        private static string NormalizeTheme(string value)
        {
            value = (value == null ? "" : value).Trim().ToLowerInvariant();
            if (value == "dark" || value == "light") return value;
            return "auto";
        }

        private static string NormalizeLanguage(string value)
        {
            value = (value == null ? "" : value).Trim().ToLowerInvariant();
            if (value == "zh-cn" || value == "zh-tw" || value == "en") return value;
            return "auto";
        }

        public void Save()
        {
            try
            {
                if (CustomZoom < 0.1) CustomZoom = 0.1;
                if (CacheLimitMb < 32) CacheLimitMb = 32;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(UiStrings.S(UiString.SettingsHeader));
                sb.AppendLine("[Window]");
                sb.AppendLine("X=" + X.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Y=" + Y.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Width=" + Width.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Height=" + Height.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Maximized=" + One(Maximized));
                sb.AppendLine("TopMost=" + One(TopMost));
                sb.AppendLine("Borderless=" + One(Borderless));
                sb.AppendLine("Theme=" + (Theme == null ? "auto" : Theme));
                sb.AppendLine("Language=" + (Language == null ? "auto" : Language));
                sb.AppendLine("[View]");
                sb.AppendLine("SinglePageMode=" + One(SinglePageMode));
                sb.AppendLine("ZoomMode=" + ZoomMode.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("CustomZoom=" + CustomZoom.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("[Behavior]");
                sb.AppendLine("GlobalScreenshot=" + One(GlobalScreenshot));
                sb.AppendLine("AutoCopySelection=" + One(AutoCopySelection));
                sb.AppendLine("FollowPageAspect=" + One(FollowPageAspect));
                sb.AppendLine("LockAspect=" + One(LockAspect));
                sb.AppendLine("OpenLastOnStart=" + One(OpenLastOnStart));
                sb.AppendLine("AutoCheckUpdate=" + One(AutoCheckUpdate));
                sb.AppendLine("LastUpdateCheck=" + LastUpdateCheckUtc.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("CacheLimitMb=" + CacheLimitMb.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("LastFile=" + (LastFile == null ? "" : LastFile));
                for (int i = 0; i < Recent.Count && i < 8; i++)
                {
                    sb.AppendLine("Recent" + i + "=" + Recent[i]);
                }

                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string temp = path + ".tmp";
                File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    try { File.Replace(temp, path, null); }
                    catch (Exception)
                    {
                        File.Delete(path);
                        File.Move(temp, path);
                    }
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            catch (Exception)
            {
                // 写配置失败不影响使用
            }
        }

        public void AddRecent(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            Recent.RemoveAll(delegate(string p) { return string.Equals(p, path, StringComparison.OrdinalIgnoreCase); });
            Recent.Insert(0, path);
            while (Recent.Count > 8) Recent.RemoveAt(Recent.Count - 1);
            LastFile = path;
        }

        private static int Int(string s, int fallback)
        {
            int v;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        private static double Double(string s, double fallback)
        {
            double v;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        private static long Long(string s, long fallback)
        {
            long v;
            if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        private static bool Bool(string s, bool fallback)
        {
            if (s == "1" || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (s == "0" || string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }

        private static string One(bool b)
        {
            return b ? "1" : "0";
        }
    }
}
