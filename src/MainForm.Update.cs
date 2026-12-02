using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using LiteReader.App;
using LiteReader.Ui;

namespace LiteReader
{
    internal sealed partial class MainForm
    {
        /// <summary>运行期间自动检查的最小间隔；手动检查不受限制。</summary>
        private const long UpdateCheckIntervalSeconds = 6 * 60 * 60;
        /// <summary>计时器只负责“到点再看一眼”，真正是否发请求由上面的间隔决定。</summary>
        private const int UpdateTimerIntervalMs = 30 * 60 * 1000;

        private System.Windows.Forms.Timer _updateTimer;
        private UpdateCheckResult _pendingUpdate;
        private int _updateCheckRunning;
        private bool _closeConfirmed;
        private bool _closing;

        private static Version CurrentVersion
        {
            get { return typeof(MainForm).Assembly.GetName().Version; }
        }

        /// <summary>
        /// 运行期自动检查：启动时一次，之后由计时器每隔一段时间再看一次。
        /// 自动检查只记录结果，不打断阅读；关闭窗口时再询问是否更新。
        /// </summary>
        private void MaybeAutoCheckUpdate()
        {
            if (!_settings.AutoCheckUpdate) return;
            // 自测/冒烟用：避免自动化环境访问网络，也避免测试时弹出更新框。
            if (Environment.GetEnvironmentVariable("LITEREADER_NO_UPDATE") == "1") return;

            long now = UpdateChecker.NowUnix();
            long last = _settings.LastUpdateCheckUtc;
            if (last > 0 && now >= last && now - last < UpdateCheckIntervalSeconds) return;
            BeginUpdateCheck(false);
        }

        private void StartUpdateCheckTimer()
        {
            if (_updateTimer == null)
            {
                _updateTimer = new System.Windows.Forms.Timer();
                _updateTimer.Interval = UpdateTimerIntervalMs;
                _updateTimer.Tick += delegate { MaybeAutoCheckUpdate(); };
            }
            _updateTimer.Start();
        }

        private void StopUpdateCheckTimer()
        {
            if (_updateTimer == null) return;
            _updateTimer.Stop();
            _updateTimer.Dispose();
            _updateTimer = null;
        }

        private void CheckForUpdates()
        {
            BeginUpdateCheck(true);
        }

        private void BeginUpdateCheck(bool manual)
        {
            if (Interlocked.CompareExchange(ref _updateCheckRunning, 1, 0) != 0)
            {
                if (manual) Toast.ShowTip(this, UiStrings.S(UiString.CheckingUpdate));
                return;
            }

            // 先记录时间：即使这次失败，也等下一个周期再试；手动检查随时可以再来。
            _settings.LastUpdateCheckUtc = UpdateChecker.NowUnix();
            _settings.Save();
            if (manual) Toast.ShowTip(this, UiStrings.S(UiString.CheckingUpdate));

            Version current = CurrentVersion;
            Thread thread = new Thread(delegate()
            {
                UpdateCheckResult result = UpdateChecker.Check(current);
                try
                {
                    BeginInvoke(new Action(delegate { OnUpdateChecked(result, manual); }));
                }
                catch (Exception)
                {
                    // 窗口已销毁：放弃这次结果
                    Interlocked.Exchange(ref _updateCheckRunning, 0);
                }
            });
            thread.IsBackground = true;
            thread.Name = "LiteReader.Update";
            thread.Start();
        }

        private void OnUpdateChecked(UpdateCheckResult result, bool manual)
        {
            Interlocked.Exchange(ref _updateCheckRunning, 0);
            if (_closing || IsDisposed || Disposing || result == null) return;

            if (!result.Success)
            {
                Diag.Log("update check failed: " + result.Error);
                if (manual) Toast.ShowTip(this, UiStrings.F(UiString.UpdateFailed, result.Error));
                return;
            }

            if (result.UpdateAvailable)
            {
                if (manual)
                {
                    // 手动检查：当场给出结果；用户已经看过，退出时不再重复提示。
                    ShowUpdateDialog(result);
                    _pendingUpdate = null;
                    return;
                }

                string latest = LatestLabel(result);
                bool newer = _pendingUpdate == null
                    || UpdateChecker.Compare(_pendingUpdate.LatestVersion, result.LatestVersion) < 0;
                if (newer)
                {
                    _pendingUpdate = result;
                    Toast.ShowTip(this, UiStrings.F(UiString.UpdateFoundPending, latest));
                }
                return;
            }

            if (manual)
            {
                Toast.ShowTip(this, UiStrings.F(UiString.UpdateUpToDate,
                    UpdateChecker.FormatVersion(CurrentVersion)));
            }
        }

        private string LatestLabel(UpdateCheckResult result)
        {
            return string.IsNullOrEmpty(result.LatestTag)
                ? UpdateChecker.FormatVersion(result.LatestVersion)
                : result.LatestTag;
        }

        private void ShowUpdateDialog(UpdateCheckResult result)
        {
            string current = UpdateChecker.FormatVersion(CurrentVersion);
            using (UpdateDialog dialog = new UpdateDialog(LatestLabel(result), current,
                BackgroundColor, TextColor, DimTextColor, AccentColor))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) OpenReleasePage(result.ReleaseUrl);
            }
        }

        /// <summary>只在用户主动关闭窗口时询问；系统关机、任务管理器结束不打扰。</summary>
        private bool ShouldPromptUpdateOnClose(FormClosingEventArgs e)
        {
            return !_closeConfirmed
                && e.CloseReason == CloseReason.UserClosing
                && _pendingUpdate != null
                && Environment.GetEnvironmentVariable("LITEREADER_NO_UPDATE") != "1";
        }

        private void PromptUpdateOnClose()
        {
            UpdateCheckResult pending = _pendingUpdate;
            bool openPage = false;
            using (UpdateDialog dialog = new UpdateDialog(LatestLabel(pending),
                UpdateChecker.FormatVersion(CurrentVersion), true,
                BackgroundColor, TextColor, DimTextColor, AccentColor))
            {
                openPage = dialog.ShowDialog(this) == DialogResult.OK;
            }

            if (openPage && pending != null) OpenReleasePage(pending.ReleaseUrl);

            // 第一次关闭已被取消，等提示框收掉后再走一遍正常的关闭流程。
            try
            {
                BeginInvoke(new Action(delegate { Close(); }));
            }
            catch (Exception)
            {
                // 窗口已销毁：让系统继续关闭
            }
        }

        private void OpenReleasePage(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Toast.ShowTip(this, UiStrings.F(UiString.UpdateOpenFailed, ex.Message));
            }
        }

        private void ToggleAutoCheckUpdate()
        {
            _settings.AutoCheckUpdate = !_settings.AutoCheckUpdate;
            _settings.Save();
            Toast.ShowTip(this, UiStrings.S(_settings.AutoCheckUpdate
                ? UiString.AutoCheckUpdateOn
                : UiString.AutoCheckUpdateOff));

            if (_settings.AutoCheckUpdate)
            {
                StartUpdateCheckTimer();
                MaybeAutoCheckUpdate();
            }
            else
            {
                _pendingUpdate = null;
                StopUpdateCheckTimer();
            }
        }
    }
}
