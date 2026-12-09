using System;
using System.Globalization;
using System.Net;

namespace LiteReader.App
{
    /// <summary>一次更新检查的结果。失败时 Error 是可直接显示给用户的本地化文案。</summary>
    internal sealed class UpdateCheckResult
    {
        public bool Success;
        public bool UpdateAvailable;
        public string LatestTag = "";
        public Version LatestVersion;
        public string ReleaseUrl = "";
        public string Error = "";
    }

    /// <summary>
    /// 通过 GitHub Releases 的 /latest 跳转判断最新版本，不依赖 GitHub API：
    /// 匿名 API 每小时只有 60 次额度，而跳转没有这个限制，也省掉了 JSON 解析。
    /// </summary>
    internal static class UpdateChecker
    {
        internal const string LatestReleaseUrl = "https://github.com/zalexk/LiteReader/releases/latest";
        private const string ReleaseTagBase = "https://github.com/zalexk/LiteReader/releases/tag/";
        private const int TimeoutMs = 10000;

        /// <summary>在当前线程同步检查；调用方负责放到后台线程，避免卡住界面。</summary>
        public static UpdateCheckResult Check(Version current)
        {
            return Check(current, LatestReleaseUrl);
        }

        /// <summary>redirectUrl 只供自测替换成本地 HTTP 服务；正式调用请用上面的重载。</summary>
        internal static UpdateCheckResult Check(Version current, string redirectUrl)
        {
            UpdateCheckResult result = new UpdateCheckResult();
            try
            {
                // .NET 4.8 默认通常已启用 TLS 1.2；显式打开，避免旧系统配置把它关掉。
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(redirectUrl);
                request.AllowAutoRedirect = false;
                request.Timeout = TimeoutMs;
                request.ReadWriteTimeout = TimeoutMs;
                request.KeepAlive = false;
                request.UserAgent = "LiteReader/" + FormatVersion(current);
                request.Accept = "text/html";

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    int status = (int)response.StatusCode;
                    if (status < 300 || status >= 400)
                    {
                        result.Error = UiStrings.F(UiString.UpdateErrorHttp,
                            status.ToString(CultureInfo.InvariantCulture));
                        return result;
                    }

                    string location = response.Headers["Location"];
                    Uri target;
                    string tag = null;
                    if (!string.IsNullOrEmpty(location) &&
                        Uri.TryCreate(new Uri(redirectUrl), location, out target))
                    {
                        tag = ExtractTag(target);
                    }
                    if (string.IsNullOrEmpty(tag))
                    {
                        result.Error = UiStrings.S(UiString.UpdateErrorResponse);
                        return result;
                    }

                    Version latest;
                    if (!TryParseTag(tag, out latest))
                    {
                        result.Error = UiStrings.S(UiString.UpdateErrorVersion);
                        return result;
                    }

                    result.LatestVersion = latest;
                    result.LatestTag = FormatVersion(latest);
                    // 只拼接自己的仓库地址，不直接打开 Location，避免被异常跳转带到别处。
                    result.ReleaseUrl = ReleaseTagBase + Uri.EscapeDataString(tag);
                    result.UpdateAvailable = Compare(current, latest) < 0;
                    result.Success = true;
                    return result;
                }
            }
            catch (WebException ex)
            {
                result.Error = Describe(ex);
            }
            catch (Exception ex)
            {
                Diag.Log("update: " + ex.Message);
                result.Error = UiStrings.S(UiString.UpdateErrorResponse);
            }
            return result;
        }

        /// <summary>把 v1.2.3 / 1.2.3 / v1.2.3-beta.1 解析成 4 段版本号（缺省段补 0）。</summary>
        internal static bool TryParseTag(string tag, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(tag)) return false;
            string text = tag.Trim();
            if (text.Length > 1 && (text[0] == 'v' || text[0] == 'V')) text = text.Substring(1);
            int cut = text.IndexOfAny(new char[] { '-', '+' });
            if (cut >= 0) text = text.Substring(0, cut);

            Version parsed;
            if (!Version.TryParse(text, out parsed)) return false;
            version = Normalize(parsed);
            return true;
        }

        /// <summary>补成 4 段再比较，避免 1.0.0 被 Version.CompareTo 当成小于 1.0.0.0。</summary>
        internal static Version Normalize(Version version)
        {
            if (version == null) return new Version(0, 0, 0, 0);
            return new Version(
                Math.Max(0, version.Major),
                Math.Max(0, version.Minor),
                version.Build < 0 ? 0 : version.Build,
                version.Revision < 0 ? 0 : version.Revision);
        }

        internal static int Compare(Version left, Version right)
        {
            return Normalize(left).CompareTo(Normalize(right));
        }

        /// <summary>显示用版本号，固定三段，例如 v1.2.3。</summary>
        internal static string FormatVersion(Version version)
        {
            if (version == null) return "v0.0.0";
            Version v = Normalize(version);
            return string.Format(CultureInfo.InvariantCulture, "v{0}.{1}.{2}", v.Major, v.Minor, v.Build);
        }

        /// <summary>从 /releases/tag/&lt;tag&gt; 里取出 tag；不是 Release 标签页时返回 null。</summary>
        internal static string ExtractTag(Uri releaseUri)
        {
            if (releaseUri == null) return null;
            string path = releaseUri.AbsolutePath;
            const string marker = "/releases/tag/";
            int index = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return null;
            string tag = path.Substring(index + marker.Length).Trim('/');
            if (tag.Length == 0) return null;
            try
            {
                return Uri.UnescapeDataString(tag);
            }
            catch (Exception)
            {
                return null;
            }
        }

        internal static long NowUnix()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        private static string Describe(WebException ex)
        {
            if (ex.Status == WebExceptionStatus.Timeout)
            {
                return UiStrings.S(UiString.UpdateErrorTimeout);
            }

            HttpWebResponse response = ex.Response as HttpWebResponse;
            if (response != null)
            {
                using (response)
                {
                    int status = (int)response.StatusCode;
                    if (status == 404) return UiStrings.S(UiString.UpdateErrorNoRelease);
                    return UiStrings.F(UiString.UpdateErrorHttp,
                        status.ToString(CultureInfo.InvariantCulture));
                }
            }

            if (ex.Status == WebExceptionStatus.NameResolutionFailure ||
                ex.Status == WebExceptionStatus.ConnectFailure ||
                ex.Status == WebExceptionStatus.ProxyNameResolutionFailure ||
                ex.Status == WebExceptionStatus.TrustFailure ||
                ex.Status == WebExceptionStatus.SecureChannelFailure)
            {
                return UiStrings.S(UiString.UpdateErrorConnect);
            }
            Diag.Log("update: " + ex.Status + " " + ex.Message);
            return UiStrings.S(UiString.UpdateErrorResponse);
        }
    }
}
