using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security;
using System.Threading;
using System.Windows.Forms;
using TrackpadForceClick;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle(KeyboardPeek.Program.Title)]
[assembly: AssemblyProduct("KeyboardPeek")]
[assembly: AssemblyVersion("0.3.3.0")]
[assembly: AssemblyFileVersion("0.3.3.0")]

namespace KeyboardPeek
{
    internal static class Program
    {
        internal const string Title = "键盘文件预览";

        [STAThread]
        internal static void Main(string[] args)
        {
            StandalonePreview.RememberImage();
            if (DesktopPreviewWorker.RunIfRequested(args) || MetafilePreviewWorker.RunIfRequested(args)) return;
            if (LocalPreviewPdf.RunWorkerIfRequested(args)) return;
            if (LocalPreviewDwg.RunWorkerIfRequested(args)) return;
            if ((args.Length == 1 && args[0] == "--cleanup") ||
                (args.Length == 0 && (Control.ModifierKeys & Keys.Shift) != 0))
            {
                Application.EnableVisualStyles();
                StartupCleanup.Show(null, Application.ExecutablePath);
                return;
            }
            bool trayOnly = Array.IndexOf(args, StartupRegistration.TrayArgument) >= 0;
            bool first;
            using (var instance = new Mutex(true, @"Local\KeyboardPeek", out first))
            {
                if (!first)
                {
                    if (!trayOnly)
                        MessageBox.Show("键盘文件预览已在任务栏通知区域运行。", Title,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "KeyboardPeek.settings");
                using (var app = new TrayApp(path))
                {
                    if (!trayOnly) app.ShowSettings();
                    Application.Run(app);
                }
            }
        }
    }

    internal sealed class TrayApp : ApplicationContext
    {
        private readonly string settingsPath;
        private readonly StartupRegistration startup;
        private readonly HotkeyWindow hotkeys;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly Icon icon;
        private readonly Timer releaseTimer, scopeTimer;
        private Settings options;
        private SettingsForm settings;
        private PreviewSession preview;
        private IntPtr previewSource, scope;
        private string scopeError, lastNotifiedScopeError, loadNotice;
        private int lastRegistrationAttempt;
        private bool exiting;

        internal TrayApp(string settingsPath, StartupRegistration startup = null)
        {
            this.settingsPath = settingsPath;
            this.startup = startup ?? new StartupRegistration(Application.ExecutablePath);
            options = Settings.Load(settingsPath, out loadNotice);
            releaseTimer = new Timer { Interval = 15 };
            releaseTimer.Tick += delegate { CheckHeldPreview(); };
            hotkeys = new HotkeyWindow(ActivatePreview, RefreshScope);
            icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
            menu = new ContextMenuStrip();
            menu.Items.Add("设置", null, delegate { ShowSettings(); });
            menu.Items.Add("收起预览", null, delegate { ClosePreview(); RefreshScope(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ExitThread(); });
            tray = new NotifyIcon { Icon = icon, ContextMenuStrip = menu, Visible = true };
            tray.DoubleClick += delegate { ShowSettings(); };
            tray.BalloonTipClicked += delegate { ShowSettings(); };
            UpdateTrayText();
            // Foreground notifications can be missed when another process switches
            // windows with attached input queues. Reconcile the actual foreground.
            scopeTimer = new Timer { Interval = 120 };
            scopeTimer.Tick += delegate
            {
                RefreshScope();
                var active = CurrentPreview;
                if (active != null && options.Keep && options.CloseOnFocusLoss)
                    active.CheckRetainedFocus(Native.GetForegroundWindow());
            };
            scopeTimer.Start();
            RefreshScope();
        }

        internal PreviewSession CurrentPreview { get { return preview != null && !preview.IsClosed ? preview : null; } }
        internal string PreviewStatus { get; private set; }

        internal void ShowSettings()
        {
            if (settings == null)
            {
                settings = new SettingsForm(icon, hotkeys.Probe, ApplySettings, startup);
                settings.VisibleChanged += delegate { RefreshScope(); };
            }
            if (!settings.Visible)
            {
                string notice = loadNotice ?? scopeError ?? hotkeys.Probe(options.Shortcut);
                StartupState? login = null;
                try { login = startup.Read(); }
                catch (IOException e) { notice = "无法读取登录启动项。" + e.Message; }
                catch (UnauthorizedAccessException e) { notice = "无法读取登录启动项。" + e.Message; }
                catch (SecurityException e) { notice = "无法读取登录启动项。" + e.Message; }
                settings.LoadOptions(options, notice, login);
            }
            loadNotice = null;
            if (settings.WindowState == FormWindowState.Minimized) settings.WindowState = FormWindowState.Normal;
            settings.Show();
            settings.Activate();
        }

        internal string ApplySettings(Settings candidate, bool? startOnLogin = null)
        {
            string error = hotkeys.Probe(candidate.Shortcut);
            if (error != null) return error;
            try
            {
                if (startOnLogin.HasValue) startup.Save(startOnLogin.Value, () => candidate.Save(settingsPath));
                else candidate.Save(settingsPath);
            }
            catch (IOException e) { return "无法保存设置。" + e.Message; }
            catch (UnauthorizedAccessException e) { return "无法保存设置。" + e.Message; }
            catch (SecurityException e) { return "无法保存设置。" + e.Message; }

            bool shortcutChanged = !options.Shortcut.Equals(candidate.Shortcut);
            if (shortcutChanged || options.Keep != candidate.Keep) ClosePreview();
            if (shortcutChanged) lastNotifiedScopeError = null;
            options = candidate;
            if (options.Keep && CurrentPreview != null)
                preview.SetCloseOnFocusLoss(options.CloseOnFocusLoss);
            scope = IntPtr.Zero;
            scopeError = null;
            UpdateTrayText();
            RefreshScope();
            return null;
        }

        private void RefreshScope()
        {
            if (exiting || tray == null) return;
            IntPtr foreground = Native.GetForegroundWindow();
            bool inPreview = IsPreviewWindow(foreground);
            if (!options.Keep && CurrentPreview != null && foreground != IntPtr.Zero &&
                foreground != previewSource && !inPreview)
                ClosePreview();

            if (!inPreview && !KeyboardSelection.AllowsHotkey(foreground))
            {
                hotkeys.Release();
                scope = IntPtr.Zero;
                if (scopeError != null)
                {
                    scopeError = null;
                    UpdateTrayText();
                }
                return;
            }
            int now = Environment.TickCount;
            if (scope == foreground && (scopeError == null || unchecked((uint)(now - lastRegistrationAttempt)) < 1000)) return;
            // Registering again while the same chord is down can turn key repeat into a new activation.
            if (!hotkeys.IsRegistered(options.Shortcut) && options.Shortcut.IsHeld())
            {
                hotkeys.Release();
                return;
            }
            scope = foreground;
            lastRegistrationAttempt = now;
            scopeError = hotkeys.Acquire(options.Shortcut);
            UpdateTrayText();
            if (scopeError != null && scopeError != lastNotifiedScopeError)
                tray.ShowBalloonTip(4000, Program.Title, scopeError, ToolTipIcon.Warning);
            lastNotifiedScopeError = scopeError;
        }

        private bool IsPreviewWindow(IntPtr foreground)
        {
            var active = CurrentPreview;
            return active != null && active.OwnsForeground(foreground);
        }

        private void ActivatePreview()
        {
            IntPtr foreground = Native.GetForegroundWindow();
            bool inPreview = IsPreviewWindow(foreground);
            PreviewTarget target = inPreview ? null : KeyboardSelection.Capture(foreground);
            if (!inPreview && target == null) return;

            if (options.Keep && CurrentPreview != null)
            {
                ClosePreview();
                RefreshScope();
                return;
            }
            if (target == null || (!options.Keep && !options.Shortcut.IsHeld())) return;
            ClosePreview();
            var openingOptions = options;
            previewSource = foreground;
            PreviewStatus = null;
            var preparation = new PreviewPreparation(target, false, KeyboardSelection.Read,
                item => KeyboardSelection.SameSource(item) && (openingOptions.Keep || openingOptions.Shortcut.IsHeld()));
            PreviewSession opening = null;
            opening = Preview.TryOpen(target, preparation, ReportPreviewStatus, delegate
            {
                if (!openingOptions.Keep) return;
                if (opening.KeepAfterRelease()) opening.SetCloseOnFocusLoss(options.CloseOnFocusLoss);
                else ClosePreview();
            });
            preview = opening;
            if (!openingOptions.Keep) releaseTimer.Start();
        }

        private void ReportPreviewStatus(string status)
        {
            PreviewStatus = status;
            if (status == SelectionWakeRetry.Describe(SelectionIssue.SelectionPending) ||
                status == SelectionWakeRetry.Describe(SelectionIssue.Multiple))
                tray.ShowBalloonTip(2500, Program.Title, "请在文件列表中选中一个文件或文件夹。", ToolTipIcon.Info);
            else if (status == SelectionWakeRetry.Describe(SelectionIssue.PickerSearchBudgetExceeded))
                tray.ShowBalloonTip(2500, Program.Title, "搜索范围较大，本次预览未能核实选中项的路径。", ToolTipIcon.Info);
            else if (status == SelectionWakeRetry.Describe(SelectionIssue.SearchPathUnavailable) ||
                status == SelectionWakeRetry.Describe(SelectionIssue.SearchAccessDenied) ||
                status == SelectionWakeRetry.Describe(SelectionIssue.SearchRowChanged) ||
                status == SelectionWakeRetry.Describe(SelectionIssue.PickerSearchUnresolved) ||
                status == SelectionWakeRetry.Describe(SelectionIssue.AmbiguousPickerItem) ||
                status == SelectionWakeRetry.Describe(SelectionIssue.PickerLocationUnresolved))
                tray.ShowBalloonTip(3000, Program.Title, status, ToolTipIcon.Info);
        }

        private void CheckHeldPreview()
        {
            if (CurrentPreview == null || !options.Shortcut.IsHeld())
            {
                ClosePreview();
                RefreshScope();
            }
        }

        private void ClosePreview()
        {
            releaseTimer.Stop();
            var previous = preview;
            preview = null;
            previewSource = IntPtr.Zero;
            if (previous != null) previous.Close();
        }

        private void UpdateTrayText()
        {
            tray.Text = Program.Title + "  " + options.Shortcut + (scopeError == null ? "" : "（快捷键不可用）");
        }

        protected override void ExitThreadCore()
        {
            exiting = true;
            ClosePreview();
            tray.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                exiting = true;
                ClosePreview();
                hotkeys.Dispose();
                scopeTimer.Dispose();
                releaseTimer.Dispose();
                if (settings != null) settings.Dispose();
                tray.Dispose();
                menu.Dispose();
                icon.Dispose();
                PeekImageWindow.Shutdown();
            }
            base.Dispose(disposing);
        }
    }
}
