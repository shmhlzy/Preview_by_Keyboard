using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using TrackpadForceClick;

namespace KeyboardPeek
{
    internal static partial class Checks
    {
        private const string Body = "Keyboard preview smoke test 预览正文";
        private static int checks;

        [STAThread]
        private static int Main(string[] args)
        {
            TrackpadForceClick.StandalonePreview.RememberImage();
            if (args.Length == 1 && args[0].EndsWith(".waitfixture", StringComparison.Ordinal) &&
                System.IO.Path.GetFileName(args[0]).StartsWith("PreviewSync-test-", StringComparison.Ordinal))
            { System.Threading.Thread.Sleep(12000); return 0; }
            if (args.Length == 1 && args[0] == "--sync-preview")
            {
                try
                {
                    TrackpadForceClick.LocalPreviewChecks.FallbackRules();
                    TrackpadForceClick.OfficeFormChecks.Run();
                    TrackpadForceClick.PreviewSyncChecks.Run();
                    TrackpadForceClick.PreviewSyncChecks.Metafile();
                    return 0;
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            }
            if (args.Length == 1 && (args[0] == "--peek-buttons" || args[0] == "--peek-handoff" || args[0] == "--peek-installed"))
            {
                try
                {
                    System.Windows.Forms.Application.EnableVisualStyles();
                    if (args[0] == "--peek-buttons") TrackpadForceClick.LocalPreviewChecks.PeekMatrix();
                    else TrackpadForceClick.LocalPreviewChecks.HandoffSmoke(args[0] == "--peek-installed");
                    return 0;
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            }
            if (TrackpadForceClick.DesktopPreviewWorker.RunIfRequested(args) ||
                TrackpadForceClick.MetafilePreviewWorker.RunIfRequested(args)) return Environment.ExitCode;
            try
            {
                if (LocalPreviewPdf.RunWorkerIfRequested(args)) return Environment.ExitCode;
                if (LocalPreviewDwg.RunWorkerIfRequested(args)) return Environment.ExitCode;
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
                if (args.Length == 5 && args[0] == "--picker")
                {
                    ShowPickerSearchFixture(args[1], args[2], args[3], args[4]);
                    return 0;
                }
                if (args.Length == 4 && args[0] == "--picker")
                {
                    using (FileDialog dialog = args[3] == "open"
                        ? (FileDialog)new OpenFileDialog { Multiselect = true }
                        : new SaveFileDialog())
                    {
                        dialog.InitialDirectory = args[1];
                        dialog.Title = args[2];
                        dialog.RestoreDirectory = true;
                        dialog.ShowDialog();
                    }
                    return 0;
                }
                if (args.Length == 1 && args[0] == "--interactive") CheckInteractive();
                else if (args.Length == 1 && args[0] == "--settings") CheckSettingsWindow();
                else if (args.Length == 2 && args[0] == "--startup") checks += StartupChecks.Run(args[1]);
                else if (args.Length == 1 && args[0] == "--desktop") CheckDesktop();
                else if (args.Length == 1 && args[0] == "--pdf-placement") CheckPdfPlacement();
                else if (args.Length == 1 && args[0] == "--picker-search") CheckPickerSearch();
                else if (args.Length == 1 && args[0] == "--picker-offscreen") CheckPickerOffscreen();
                else if (args.Length == 4 && args[0] == "--keyboard-search-smoke")
                    CheckKeyboardSearch(args[1], args[2], args[3]);
                else if (args.Length == 2 && args[0] == "--image-limit-smoke")
                    LocalPreviewChecks.ImageLimitSmoke(Path.GetFullPath(args[1]));
                else if (args.Length == 2 && args[0] == "--cad-preview-smoke")
                    LocalPreviewChecks.RunCadSmoke(Path.GetFullPath(args[1]));
                else if (args.Length == 2 && args[0] == "--template-preview-smoke")
                    LocalPreviewChecks.RunTemplateWindow(Path.GetFullPath(args[1]));
                else if (args.Length == 1 && args[0] == "--network-preview-isolation")
                    LocalPreviewChecks.RunNetworkIsolationSmoke();
                else if (args.Length == 1 && args[0] == "--preview-formats")
                {
                    LocalPreviewChecks.Smoke();
                    LocalPreviewChecks.FormattedOfficeWindowSmoke();
                }
                else if (args.Length == 2 && args[0] == "--pdf-worker") checks += PdfWorkerChecks.Run(args[1]);
                else if (args.Length == 2 && args[0] == "--dwg-worker") checks += LocalPreviewChecks.RunPackagedDwgWorker(args[1]);
                else if ((args.Length == 1 || args.Length == 2) && args[0] == "--layout")
                    checks += SettingsDpiChecks.Run(args.Length == 2 ? args[1] : null);
                else if (args.Length == 0)
                {
                    CheckShortcutAndSettings();
                    CheckPreviewToolPolicy();
                    checks += CommonPickerSelectionChecks.Run() + PreviewLimitChecks.Run() + LocalPreviewChecks.Run() +
                        LocalPreviewChecks.RunLargeOffice() + LocalPreviewChecks.RunFormattedOffice() + AddedPreviewChecks.Run() +
                        LocalPreviewChecks.RunIssues() + LocalPreviewChecks.RunVisio() + LocalPreviewChecks.RunPowerPoint() +
                        LocalPreviewChecks.RunCloudMetadata() + ExplorerIdentityChecks.Run() +
                        LocalPreviewChecks.RunTemplates() + LocalPreviewChecks.RunCad() + LocalPreviewChecks.RunCadViews() +
                        LocalPreviewChecks.RunSearchLists() + LocalPreviewChecks.RunNetwork() +
                        LocalPreviewChecks.RunImageLimits();
                }
                else throw new ArgumentException("Expected --interactive, --settings, --startup <app>, --desktop, --pdf-placement, --picker-search, --picker-offscreen, --keyboard-search-smoke <Everything.exe> <everything|blocked> <columns|hidden|offscreen>, --image-limit-smoke <samples>, --cad-preview-smoke <samples>, --template-preview-smoke <file>, --network-preview-isolation, --preview-formats, --pdf-worker <app>, --dwg-worker <app>, --layout [image directory], or no arguments.");
                Console.WriteLine("{0} checks passed.", checks);
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        }

        private static void CheckShortcutAndSettings()
        {
            Check(Hotkey.Default.ToString() == "Ctrl+Alt+Space" && Hotkey.Default.ValidationError == null, "default shortcut");
            Check(new Hotkey(Modifiers.None, Keys.Space).ValidationError != null, "reject bare key");
            Check(new Hotkey(Modifiers.Ctrl, Keys.ShiftKey).ValidationError != null, "reject modifier-only");
            Check(new Hotkey(Modifiers.Alt, Keys.Tab).ValidationError != null, "reject Windows task switcher");
            Check(new Hotkey(Modifiers.Alt, Keys.Space).ValidationError != null, "reject Windows system menu");
            Check(new Hotkey(Modifiers.Win, Keys.Space).ValidationError != null, "reject Windows language switcher");
            Check(new Hotkey(Modifiers.Alt, Keys.Q).ValidationError != null, "reject shortcuts that can activate the Alt menu");
            Check(new Hotkey(Modifiers.Alt, Keys.P).ValidationError != null, "preserve Explorer's preview pane shortcut");
            foreach (Keys key in new[] { Keys.Prior, Keys.Next, Keys.Back })
                Check(new Hotkey(Modifiers.Shift, key).ValidationError != null, "preserve Shift file navigation");
            foreach (Keys key in new[] { Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Prior, Keys.Next })
                Check(new Hotkey(Modifiers.Ctrl | Modifiers.Shift, key).ValidationError != null, "preserve Ctrl+Shift file selection");
            Check(new Hotkey(Modifiers.Ctrl | Modifiers.Alt, Keys.Delete).ValidationError != null, "reject secure attention");
            Check(new Hotkey(Modifiers.Ctrl | Modifiers.Shift, Keys.F12).ValidationError != null, "reject reserved F12");
            Check(new Hotkey(Modifiers.Ctrl, Keys.C).ValidationError != null, "reject Explorer copy");
            var held = new HashSet<int> { (int)Keys.ControlKey, (int)Keys.Menu, (int)Keys.Space };
            Func<int, short> state = key => held.Contains(key) ? unchecked((short)0x8000) : (short)1;
            Check(Hotkey.Default.IsHeld(state), "recognize pressed combination");
            foreach (int key in new[] { (int)Keys.ControlKey, (int)Keys.Menu, (int)Keys.Space })
            {
                held.Remove(key);
                Check(!Hotkey.Default.IsHeld(state), "release any required key");
                held.Add(key);
            }
            string path = Path.Combine(Path.GetTempPath(), "KeyboardPeek-" + Guid.NewGuid().ToString("N") + ".settings");
            try
            {
                string notice;
                Settings fresh = Settings.Load(path, out notice);
                Check(!fresh.Keep && !fresh.CloseOnFocusLoss && notice == null, "factory settings");
                var custom = new Hotkey(Modifiers.Ctrl | Modifiers.Shift, Keys.F8);
                new Settings(custom, true, true).Save(path);
                var loaded = Settings.Load(path, out notice);
                Check(loaded.Shortcut.Equals(custom) && loaded.Keep && loaded.CloseOnFocusLoss && notice == null, "persist custom settings");
                new Settings(custom, false, true).Save(path);
                loaded = Settings.Load(path, out notice);
                Check(!loaded.Keep && loaded.CloseOnFocusLoss && notice == null, "preserve the keep-mode preference while holding");
                new Settings(new Hotkey(Modifiers.Alt, Keys.Q), true, true).Save(path);
                loaded = Settings.Load(path, out notice);
                Check(loaded.Shortcut.Equals(Hotkey.Default) && loaded.Keep && loaded.CloseOnFocusLoss && notice != null,
                    "migrate old single-Alt shortcuts without losing preview preferences");
                File.WriteAllText(path, "invalid");
                loaded = Settings.Load(path, out notice);
                Check(loaded.Shortcut.Equals(Hotkey.Default) && notice != null, "recover from malformed settings");
            }
            finally { File.Delete(path); }
        }

        private static void CheckInteractive()
        {
            IntPtr original = Native.GetForegroundWindow();
            Check(original != IntPtr.Zero, "interactive Windows session available");
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string sample = Path.Combine(folder, "keyboard-test.txt");
            string config = Path.Combine(folder, "test.settings");
            File.WriteAllText(sample, Body);
            string secondSample = Path.Combine(folder, "second.txt");
            File.WriteAllText(secondSample, "second");
            var testShortcut = new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11);
            IntPtr explorer = IntPtr.Zero;
            using (var login = new StartupFixture())
            using (var app = new TrayApp(config, login.Registration))
            using (var probe = new HotkeyWindow(delegate { }, delegate { }))
            using (var guard = new Form { Text = "KeyboardPeek test window" })
            {
                try
                {
                    var custom = new Hotkey(Modifiers.Ctrl | Modifiers.Shift, Keys.F8);
                    guard.Show();
                    Focus(guard.Handle);
                    Check(probe.Acquire(testShortcut) == null, "test shortcut can be registered outside file windows");
                    Check(app.ApplySettings(new Settings(testShortcut, true, true)).Contains("占用"),
                        "report an actual duplicate and reject saving it");
                    Check(!File.Exists(config), "conflicting settings are not persisted");
                    probe.Release();
                    CheckSettingsInput(app, probe, config, custom, login.Registration);
                    var hold = new Settings(testShortcut, false, false);
                    Check(app.ApplySettings(hold) == null, "use a dedicated shortcut for the foreground tests");

                    using (Process.Start("explorer.exe", "/select," + Preview.QuoteItemPath(sample))) { }
                    Wait(() => (explorer = FindExplorer(folder)) != IntPtr.Zero, "test Explorer opened");
                    Focus(explorer);
                    Select(explorer, "keyboard-test", false);
                    Wait(() => probe.Probe(testShortcut) != null, "Explorer reserves hotkey",
                        () => "active=" + Native.GetForegroundWindow() + "/target=" + explorer +
                            " live view=" + Native.SingleVisibleChild(explorer, "SHELLDLL_DefView", null) +
                            " capture=" + (KeyboardSelection.Capture(explorer) != null) +
                            " text focus=" + Native.HasTextInputFocus(explorer));
                    Check(app.ApplySettings(hold) == null, "the test instance can use the Explorer shortcut");
                    ChordDown(testShortcut, explorer);
                    var heldPreview = WaitForPreview(app, description: "holding the test shortcut renders the selected text");
                    Check(Native.GetForegroundWindow() == explorer, "hold preserves Explorer focus");
                    Focus(heldPreview.WindowHandle);
                    Pump(180);
                    Check(app.CurrentPreview == heldPreview, "hold remains active when the preview itself receives focus");
                    KeyUp(Keys.ControlKey);
                    Wait(() => app.CurrentPreview == null, "releasing Ctrl while the remaining keys are held closes the preview");
                    ChordUp(testShortcut);

                    Focus(explorer);
                    ChordDown(testShortcut, explorer);
                    ChordUp(testShortcut);
                    Pump(400);
                    Check(app.CurrentPreview == null, "a quick release cannot leave a late preview");

                    var retain = new Settings(testShortcut, true, false);
                    Check(app.ApplySettings(retain) == null, "enable keep mode");
                    Tap(testShortcut, explorer);
                    var kept = WaitForPreview(app, description: "tapping the test shortcut retains the selected text");
                    Focus(guard.Handle);
                    Pump(280);
                    Check(app.CurrentPreview == kept && Native.IsWindowVisible(kept.WindowHandle), "keep mode survives a focus change");
                    Check(probe.Acquire(testShortcut) == null, "unrelated foreground releases the hotkey");
                    probe.Release();
                    Focus(explorer);
                    Wait(() => probe.Probe(testShortcut) != null, "returning to Explorer registers the shortcut again");
                    Check(app.ApplySettings(retain) == null, "the test instance can use the restored shortcut");
                    Tap(testShortcut, explorer);
                    Wait(() => app.CurrentPreview == null, "same chord closes the retained preview");

                    Check(app.ApplySettings(new Settings(custom, true, true)) == null, "save new custom shortcut and close on blur");
                    Tap(custom, explorer);
                    kept = WaitForPreview(app, description: "the custom shortcut renders the selected text");
                    Focus(kept.WindowHandle);
                    Pump(240);
                    Check(app.CurrentPreview == kept, "moving focus into the preview does not dismiss it");
                    Focus(guard.Handle);
                    Wait(() => app.CurrentPreview == null, "focus loss dismisses retained preview");

                    CheckPicker(app, custom, folder, "open");
                    CheckPicker(app, custom, folder, "save");
                    Console.WriteLine("Explorer, picker, acquisition scope, conflict, both release modes, and retained focus verified.");
                }
                finally
                {
                    ChordUp(testShortcut);
                    KeyUp(Keys.ShiftKey);
                    KeyUp(Keys.F8);
                    if (explorer != IntPtr.Zero && FindExplorer(folder) == explorer) Native.PostMessage(explorer, 0x10, IntPtr.Zero, IntPtr.Zero);
                    if (original != IntPtr.Zero) Native.SetForegroundWindow(original);
                    File.Delete(sample);
                    File.Delete(secondSample);
                    File.Delete(config);
                    Directory.Delete(folder);
                }
            }
        }

        private static void CheckSettingsInput(TrayApp app, HotkeyWindow probe, string config, Hotkey custom,
            StartupRegistration login)
        {
            app.ShowSettings();
            var form = System.Windows.Forms.Application.OpenForms[System.Windows.Forms.Application.OpenForms.Count - 1] as SettingsForm;
            Check(form != null, "settings window opens");
            Focus(form.Handle);
            var input = FindControl<TextBox>(form, c => c.AccessibleName == "预览快捷键");
            var edit = FindControl<System.Windows.Forms.Button>(form, c => c.Text == "编辑快捷键");
            var done = FindControl<System.Windows.Forms.Button>(form, c => c.Text == "完成");
            var save = FindControl<System.Windows.Forms.Button>(form, c => c.Text == "保存");
            var reset = FindControl<System.Windows.Forms.Button>(form, c => c.Text == "恢复默认设置");
            var keep = FindControl<RadioButton>(form, c => c.Text == "按下预览，松开保留");
            var blur = FindControl<CheckBox>(form, c => c.Text == "保留的预览失焦时自动关闭");
            var startup = FindControl<CheckBox>(form, c => c.Text == "登录 Windows 后自动启动");
            var status = FindControl<System.Windows.Forms.Label>(form, c => c.AccessibleName == "快捷键状态");
            Check(input != null && edit != null && done != null && reset != null && save != null &&
                keep != null && blur != null && startup != null && status != null, "settings controls are available");
            Check(edit.Visible && !done.Visible && !input.TabStop && form.ControlBox &&
                FindControl<System.Windows.Forms.Button>(form, c => c.Text == "关闭") == null, "normal mode exposes the requested controls");
            input.Focus();
            Tap(new Hotkey(Modifiers.None, Keys.P), form.Handle);
            Check(input.Text == Hotkey.Default.ToString() && !File.Exists(config), "normal mode ignores typed keys");

            keep.Checked = true;
            blur.Checked = true;
            Check(!startup.Checked && login.Read() == StartupState.Disabled, "login startup is off by default");
            startup.Checked = true;
            Check(login.Read() == StartupState.Disabled, "startup change is pending before Save");
            edit.PerformClick();
            Check(!edit.Visible && done.Visible && input.Focused && !save.Enabled, "edit explicitly starts focused capture");
            Tap(new Hotkey(Modifiers.None, Keys.P), form.Handle);
            Check(input.Text == "P", "edit captures the actual typed key");
            done.PerformClick();
            Check(status.Text.Contains("修饰键") && !File.Exists(config), "settings reject a bare key");
            Tap(custom, form.Handle);
            Check(input.Text == custom.ToString(), "settings record a compound shortcut");
            Tap(new Hotkey(Modifiers.None, Keys.Escape), form.Handle);
            Check(edit.Visible && !done.Visible && input.Text == Hotkey.Default.ToString() &&
                !File.Exists(config), "Escape discards the pending shortcut");

            edit.PerformClick();
            Tap(custom, form.Handle);
            Check(probe.Acquire(custom) == null, "test occupies the recorded shortcut");
            done.PerformClick();
            Check(status.Text.Contains("占用") && !File.Exists(config), "settings display the conflict and keep the old binding");
            probe.Release();
            done.PerformClick();
            string notice;
            var saved = Settings.Load(config, out notice);
            Check(saved.Shortcut.Equals(custom) && !saved.Keep && !saved.CloseOnFocusLoss && notice == null &&
                login.Read() == StartupState.Disabled && edit.Visible && !done.Visible, "Done saves only the shortcut and exits capture");
            save.PerformClick();
            saved = Settings.Load(config, out notice);
            Check(saved.Shortcut.Equals(custom) && saved.Keep && saved.CloseOnFocusLoss &&
                login.Read() == StartupState.Enabled, "Save applies the pending preview and login startup options");
            reset.PerformClick();
            saved = Settings.Load(config, out notice);
            Check(saved.Shortcut.Equals(Hotkey.Default) && !saved.Keep && !saved.CloseOnFocusLoss &&
                !keep.Checked && !blur.Checked && !startup.Checked && login.Read() == StartupState.Disabled &&
                input.Text == Hotkey.Default.ToString(), "reset restores all defaults");
            form.WindowState = FormWindowState.Minimized;
            app.ShowSettings();
            Check(form.WindowState == FormWindowState.Normal, "the tray restores a minimized settings window");
            form.Hide();
        }

        private static void CheckSettingsWindow()
        {
            string path = Path.Combine(Path.GetTempPath(), "KeyboardPeek-" + Guid.NewGuid().ToString("N") + ".settings");
            try
            {
                using (var login = new StartupFixture())
                using (var app = new TrayApp(path, login.Registration))
                using (var probe = new HotkeyWindow(delegate { }, delegate { }))
                    CheckSettingsInput(app, probe, path, new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11),
                        login.Registration);
            }
            finally { File.Delete(path); }
        }

        private static void CheckDesktop()
        {
            IntPtr original = Native.GetForegroundWindow();
            string config = Path.Combine(Path.GetTempPath(), "KeyboardPeek-" + Guid.NewGuid().ToString("N") + ".settings");
            var shortcut = new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11);
            new Settings(shortcut, false, false).Save(config);
            using (var app = new TrayApp(config))
            using (var probe = new HotkeyWindow(delegate { }, delegate { }))
            {
                SelectionItemPattern recycle = null;
                AutomationElement[] previous = null;
                try
                {
                    IntPtr shell = GetShellWindow();
                    Check(shell != IntPtr.Zero, "desktop Shell exists");
                    Focus(shell);
                    var target = KeyboardSelection.Capture(shell);
                    Check(target != null && target.Desktop, "keyboard target can use the desktop view");
                    var row = AutomationElement.FromHandle(target.ShellView).FindFirst(TreeScope.Descendants,
                        new AndCondition(new PropertyCondition(AutomationElement.IsSelectionItemPatternAvailableProperty, true),
                            new OrCondition(new PropertyCondition(AutomationElement.NameProperty, "回收站"),
                                new PropertyCondition(AutomationElement.NameProperty, "Recycle Bin"))));
                    Check(row != null, "desktop shows the standard Recycle Bin item");
                    recycle = (SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern);
                    var list = (SelectionPattern)recycle.Current.SelectionContainer.GetCurrentPattern(SelectionPattern.Pattern);
                    previous = list.Current.GetSelection();
                    row.SetFocus();
                    recycle.Select();
                    Pump(180);
                    IntPtr desktop = Native.GetForegroundWindow();
                    var selected = KeyboardSelection.Capture(desktop);
                    Check(selected != null, "desktop remains the keyboard source");
                    SelectionIssue selectionIssue;
                    Check(KeyboardSelection.Read(selected, null, out selectionIssue) != null &&
                        !selected.ImageAnchor.IsEmpty && ItemScreen(row).DeviceName == Screen.FromRectangle(selected.ImageAnchor).DeviceName,
                        "desktop anchor comes from the selected icon");
                    Wait(() => probe.Probe(shortcut) != null, "desktop reserves the hotkey");
                    ChordDown(shortcut, desktop);
                    Wait(() => app.CurrentPreview != null && app.CurrentPreview.WindowHandle != IntPtr.Zero &&
                        app.CurrentPreview.FirstFrameMilliseconds >= 0, "desktop Shell item is rendered", () => app.PreviewStatus ?? "no response");
                    CheckPreviewMonitor(app.CurrentPreview, row);
                    ChordUp(shortcut);
                    Wait(() => app.CurrentPreview == null, "desktop preview closes on release");
                }
                finally
                {
                    ChordUp(shortcut);
                    if (previous != null)
                    {
                        recycle.RemoveFromSelection();
                        foreach (var row in previous)
                            ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).AddToSelection();
                    }
                    if (original != IntPtr.Zero) Native.SetForegroundWindow(original);
                    File.Delete(config);
                }
            }
        }

        private static void CheckPdfPlacement()
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string sample = Path.Combine(folder, "keyboard-pages.pdf");
            string rtf = Path.Combine(folder, "keyboard-style.rtf");
            string html = Path.Combine(folder, "keyboard-page.html");
            string config = Path.Combine(folder, "test.settings");
            var shortcut = new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11);
            LocalPreviewChecks.WritePdfFixture(sample);
            File.WriteAllText(rtf, @"{\rtf1\ansi\fs36\b Keyboard formatted preview\par}");
            File.WriteAllText(html, "<html><body><h1>Keyboard saved page</h1><table><tr><td>Visible cell</td></tr></table></body></html>");
            new Settings(shortcut, false, false).Save(config);
            IntPtr original = Native.GetForegroundWindow(), explorer = IntPtr.Zero;
            using (var app = new TrayApp(config))
            using (var probe = new HotkeyWindow(delegate { }, delegate { }))
            {
                try
                {
                    using (Process.Start("explorer.exe", "/select," + Preview.QuoteItemPath(sample))) { }
                    Wait(() => (explorer = FindExplorer(folder)) != IntPtr.Zero, "PDF test Explorer opened");
                    Focus(explorer);
                    var item = Select(explorer, "keyboard-pages", false, ".pdf");
                    Wait(() => probe.Probe(shortcut) != null, "PDF test shortcut is available to the preview");
                    var selection = KeyboardSelection.Capture(explorer);
                    SelectionIssue issue = SelectionIssue.None;
                    Check(selection != null && String.Equals(KeyboardSelection.Read(selection, null, out issue), sample,
                        StringComparison.OrdinalIgnoreCase), "the correct PDF is selected: " + issue);

                    Focus(explorer);
                    ChordDown(shortcut, explorer);
                    Wait(() => app.CurrentPreview != null && app.CurrentPreview.WindowHandle != IntPtr.Zero,
                        "held PDF creates a preview", () => (app.PreviewStatus ?? "no shortcut response") +
                            ", held=" + shortcut.IsHeld() + ", foreground=" + Native.ClassName(Native.GetForegroundWindow()));
                    var early = app.CurrentPreview;
                    IntPtr earlyWindow = early.WindowHandle;
                    ChordUp(shortcut);
                    Wait(() => early.IsClosed && !Native.IsWindowVisible(earlyWindow), "PDF release closes the loading preview");
                    Pump(270);
                    Check(app.CurrentPreview == null, "a cancelled PDF preview cannot appear later");

                    ChordDown(shortcut, explorer);
                    var held = WaitForPreview(app, HasPdfPage, "held PDF renders a page");
                    CheckPreviewMonitor(held, item);
                    Check(Native.GetForegroundWindow() == explorer, "the PDF renderer did not open a second tray dialog");
                    KeyDown(shortcut.Key);
                    KeyDown(shortcut.Key);
                    Pump(260);
                    Check(app.CurrentPreview == held, "key repeat did not replace the held PDF preview");
                    ChordUp(shortcut);
                    Wait(() => app.CurrentPreview == null, "rendered held PDF closes on release");

                    Check(app.ApplySettings(new Settings(shortcut, true, false)) == null, "enable PDF retention");
                    foreach (var display in Screen.AllScreens)
                    {
                        var work = display.WorkingArea;
                        Native.SetWindowPos(explorer, IntPtr.Zero, work.Left + work.Width / 4, work.Top + work.Height / 4,
                            work.Width / 2, work.Height / 2, 0x14); // SWP_NOACTIVATE | SWP_NOZORDER
                        Focus(explorer);
                        item = Select(explorer, "keyboard-pages", false, ".pdf");
                        Check(display.DeviceName == ItemScreen(item).DeviceName, "the PDF test item is on the intended monitor");
                        Tap(shortcut, explorer);
                        var kept = WaitForPreview(app, HasPdfPage, "retained PDF renders after key release");
                        CheckPreviewMonitor(kept, item);
                        Tap(shortcut, explorer);
                        Wait(() => app.CurrentPreview == null, "retained PDF can be toggled closed");
                    }

                    foreach (string richFile in new[] { rtf, html })
                    {
                        string extension = Path.GetExtension(richFile);
                        item = Select(explorer, Path.GetFileNameWithoutExtension(richFile), false, extension);
                        Tap(shortcut, explorer);
                        var kept = WaitForPreview(app, root => HasPreviewImage(root, "RichDocumentPreviewPage"),
                            extension + " renders a formatted page via the keyboard shortcut");
                        CheckPreviewMonitor(kept, item);
                        Tap(shortcut, explorer);
                        Wait(() => app.CurrentPreview == null, "retained formatted preview can be toggled closed");
                    }
                }
                finally
                {
                    ChordUp(shortcut);
                    if (explorer != IntPtr.Zero && FindExplorer(folder) == explorer) Native.PostMessage(explorer, 0x10, IntPtr.Zero, IntPtr.Zero);
                    if (original != IntPtr.Zero) Native.SetForegroundWindow(original);
                    File.Delete(sample);
                    File.Delete(rtf);
                    File.Delete(html);
                    File.Delete(config);
                    Directory.Delete(folder);
                }
            }
        }

        private static Screen ItemScreen(AutomationElement item)
        {
            var bounds = item.Current.BoundingRectangle;
            return Screen.FromPoint(new System.Drawing.Point((int)(bounds.X + bounds.Width / 2),
                (int)(bounds.Y + bounds.Height / 2)));
        }

        private static void CheckPreviewMonitor(PreviewSession session, AutomationElement row)
        {
            var expected = ItemScreen(row);
            var actual = Screen.FromHandle(session.WindowHandle);
            Check(expected.DeviceName == actual.DeviceName, "preview appeared on " + actual.DeviceName +
                " but the selected item is on " + expected.DeviceName);
            Console.WriteLine("Selected item and preview are on {0}", actual.DeviceName);
        }

        private static T FindControl<T>(Control root, Predicate<T> match) where T : Control
        {
            var typed = root as T;
            if (typed != null && match(typed)) return typed;
            foreach (Control child in root.Controls)
            {
                T found = FindControl(child, match);
                if (found != null) return found;
            }
            return null;
        }

        private static void CheckPickerSearch()
        {
            const string searchName = "KeyboardPeekSearchResult";
            string folder = Path.Combine(Path.GetTempPath(), "KeyboardPeek-picker-search-" + Guid.NewGuid().ToString("N"));
            string nested = Path.Combine(folder, "Nested folder");
            string sample = Path.Combine(nested, searchName + ".txt");
            string config = Path.Combine(folder, "test.settings");
            var shortcut = new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11);
            IntPtr original = Native.GetForegroundWindow();
            Directory.CreateDirectory(nested);
            try
            {
                File.WriteAllText(sample, Body);
                new Settings(shortcut, true, false).Save(config);
                using (var app = new TrayApp(config))
                {
                    CheckPicker(app, shortcut, folder, "open", searchName);
                    CheckPicker(app, shortcut, folder, "save", searchName);
                }
            }
            finally
            {
                if (original != IntPtr.Zero) Native.SetForegroundWindow(original);
                File.Delete(sample);
                File.Delete(config);
                Directory.Delete(nested);
                Directory.Delete(folder);
            }
        }

        private static System.Windows.Forms.Timer PickerSearchSubmitTimer(string request)
        {
            var timer = new System.Windows.Forms.Timer { Interval = 60 };
            int fixtureProcessId = Process.GetCurrentProcess().Id;
            timer.Tick += delegate
            {
                long handle;
                try { if (!Int64.TryParse(File.ReadAllText(request), out handle)) return; }
                catch (IOException) { return; }
                var input = new IntPtr(handle);
                if (!Native.OwnedBy(input, fixtureProcessId) ||
                    Native.ClassName(Native.GetAncestor(input, 2)) != Preview.CommonDialogClass) return;

                // Submit the search on the dialog's own UI thread, as in the upstream fixture.
                SetFocus(input);
                if (Native.PostMessage(input, 0x0100, new IntPtr(13), new IntPtr(0x1c0001)) &&
                    Native.PostMessage(input, 0x0101, new IntPtr(13), new IntPtr(unchecked((int)0xc01c0001))))
                    timer.Stop();
            };
            return timer;
        }

        private static void ShowPickerSearchFixture(string folder, string title, string mode, string request)
        {
            var dialogClass = new Guid(mode == "save" ? "C0B4E2F3-BA21-4773-8DBA-335EC946EB8B" : "DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7");
            var dialog = (ISearchFixtureDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(dialogClass));
            ISearchFixtureItem item = null;
            try
            {
                // Use the upstream fixture's explicit folder and a fresh client identity for each search.
                Guid client = Guid.NewGuid(), itemId = typeof(ISearchFixtureItem).GUID;
                dialog.SetClientGuid(ref client);
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | 0x40);
                Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(folder, IntPtr.Zero, ref itemId, out item));
                dialog.SetFolder(item);
                dialog.SetTitle(title);
                dialog.SetFileName("initial.txt");
                using (var submit = PickerSearchSubmitTimer(request))
                {
                    submit.Start();
                    int result = dialog.Show(IntPtr.Zero);
                    if (result != unchecked((int)0x800704C7)) Marshal.ThrowExceptionForHR(result);
                }
            }
            finally
            {
                if (item != null) Marshal.ReleaseComObject(item);
                Marshal.ReleaseComObject(dialog);
            }
        }

        private static void CheckPicker(TrayApp app, Hotkey shortcut, string folder, string mode,
            string searchText = null, bool scrollSelection = false)
        {
            string id = Guid.NewGuid().ToString("N");
            string title = "KeyboardPeek fixture " + id;
            string request = searchText == null ? null : Path.Combine(folder, id + ".submit");
            string arguments = "--picker " + Preview.QuoteItemPath(folder) + " " + Preview.QuoteItemPath(title) + " " + mode;
            if (request != null) arguments += " " + Preview.QuoteItemPath(request);
            var start = new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,
                arguments)
                { UseShellExecute = false, CreateNoWindow = true };
            using (var fixture = Process.Start(start))
            {
                IntPtr dialog = IntPtr.Zero;
                try
                {
                    Wait(() => !fixture.HasExited && (dialog = FindWindow("#32770", title)) != IntPtr.Zero &&
                        Native.OwnedBy(dialog, fixture.Id), "system file picker opened");
                    Focus(dialog);
                    if (searchText != null)
                    {
                        var locationTarget = new PreviewTarget { Foreground = dialog, CommonPicker = true };
                        Wait(() => {
                            locationTarget.ShellView = Native.SingleVisibleChild(dialog, "SHELLDLL_DefView", null);
                            return locationTarget.ShellView != IntPtr.Zero && String.Equals(CommonPickerSelection.WarmLocation(locationTarget),
                                folder, StringComparison.OrdinalIgnoreCase);
                        }, "picker starts in the dedicated test folder");
                        var root = AutomationElement.FromHandle(dialog);
                        AutomationElement search = null;
                        var searchId = new PropertyCondition(AutomationElement.AutomationIdProperty, "SearchEditBox");
                        Wait(() => (search = root.FindFirst(TreeScope.Descendants, searchId)) != null,
                            "picker search field is available");
                        var host = TreeWalker.RawViewWalker.GetParent(search);
                        IntPtr input = host == null ? IntPtr.Zero : new IntPtr(host.Current.NativeWindowHandle);
                        Check(input != IntPtr.Zero && Native.IsChild(dialog, input) && Native.OwnedBy(input, fixture.Id),
                            "picker search input belongs to the fixture");
                        search.SetFocus();
                        var searchValue = (ValuePattern)search.GetCurrentPattern(ValuePattern.Pattern);
                        searchValue.SetValue(searchText);
                        Wait(() => searchValue.Current.Value == searchText, "picker accepted the search text");
                        File.WriteAllText(request, input.ToInt64().ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Wait(() => {
                            IntPtr view = Native.SingleVisibleChild(dialog, "SHELLDLL_DefView", null);
                            if (view == IntPtr.Zero) return false;
                            locationTarget.ShellView = view;
                            return PickerSearchSelection.IsSearchLocation(CommonPickerSelection.WarmLocation(locationTarget));
                        }, "picker entered its search view");
                    }
                    else if (mode == "open")
                    {
                        Select(dialog, "keyboard-test", false);
                        Select(dialog, "second", true);
                        Tap(shortcut, dialog);
                        Wait(() => app.PreviewStatus == SelectionWakeRetry.Describe(SelectionIssue.Multiple),
                            "picker rejects multiple selected rows", () => app.PreviewStatus ?? "no response");
                    }
                    var row = Select(dialog, searchText ?? "keyboard-test", false);
                    if (scrollSelection) ScrollPickerSelectionOffscreen(dialog, row);
                    Tap(shortcut, dialog);
                    var session = WaitForPreview(app);
                    IntPtr foreground = Native.GetForegroundWindow();
                    Check(foreground == dialog, "picker focus is preserved (active=" + Native.ClassName(foreground) +
                        ", active-is-preview=" + (foreground == session.WindowHandle) + ")");
                    Tap(shortcut, dialog);
                    Wait(() => app.CurrentPreview == null && session.IsClosed, "picker preview can be toggled closed");
                }
                finally
                {
                    if (dialog != IntPtr.Zero && Native.OwnedBy(dialog, fixture.Id))
                        Native.PostMessage(dialog, 0x10, IntPtr.Zero, IntPtr.Zero);
                    if (!fixture.WaitForExit(2500)) fixture.Kill();
                    if (request != null) File.Delete(request);
                }
            }
        }

        private static AutomationElement Select(IntPtr window, string basename, bool additional, string extension = ".txt")
        {
            IntPtr view = IntPtr.Zero;
            Wait(() => (view = Native.SingleVisibleChild(window, "SHELLDLL_DefView", null)) != IntPtr.Zero,
                "fixture has a live file view");
            var root = AutomationElement.FromHandle(view);
            var rowType = new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem));
            AutomationElement row = null;
            Wait(() => (row = root.FindFirst(TreeScope.Descendants, new AndCondition(rowType,
                new OrCondition(new PropertyCondition(AutomationElement.NameProperty, basename),
                    new PropertyCondition(AutomationElement.NameProperty, basename + extension))))) != null, "fixture row available");
            row.SetFocus();
            var selection = (SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern);
            if (additional) selection.AddToSelection();
            else selection.Select();
            Pump(180);
            return row;
        }

        private static IntPtr FindExplorer(string folder)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            dynamic windows = shell.Windows();
            try
            {
                int count = windows.Count;
                for (int i = 0; i < count; i++)
                {
                    dynamic browser = windows.Item(i);
                    if (browser == null) continue;
                    try
                    {
                        string url = browser.LocationURL;
                        Uri uri;
                        if (Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.IsFile &&
                            String.Equals(uri.LocalPath.TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                            return new IntPtr((long)browser.HWND);
                    }
                    catch (COMException) { }
                    finally { Marshal.ReleaseComObject(browser); }
                }
                return IntPtr.Zero;
            }
            finally { Marshal.ReleaseComObject(windows); Marshal.ReleaseComObject(shell); }
        }

        private static PreviewSession WaitForPreview(TrayApp app, Func<DependencyObject, bool> ready = null,
            string description = "preview renders the selected text")
        {
            ready = ready ?? HasText;
            Wait(() =>
            {
                var preview = app.CurrentPreview;
                if (preview == null || preview.WindowHandle == IntPtr.Zero) return false;
                var presentation = HwndSource.FromHwnd(preview.WindowHandle);
                return presentation != null && ready(presentation.RootVisual);
            }, description, () => app.PreviewStatus ?? "(no shortcut response)");
            return app.CurrentPreview;
        }

        private static bool HasPdfPage(DependencyObject parent)
        {
            return HasPreviewImage(parent, "PreviewPageImage");
        }

        private static bool HasPreviewImage(DependencyObject parent, string name)
        {
            if (parent == null) return false;
            var image = parent as System.Windows.Controls.Image;
            if (image != null && image.Name == name && image.Source != null) return true;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
                if (HasPreviewImage(VisualTreeHelper.GetChild(parent, i), name)) return true;
            return false;
        }

        private static bool HasText(DependencyObject parent)
        {
            return HasText(parent, Body);
        }

        private static bool HasText(DependencyObject parent, string value)
        {
            if (parent == null) return false;
            var text = parent as System.Windows.Controls.TextBox;
            if (text != null && text.Text.Contains(value)) return true;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
                if (HasText(VisualTreeHelper.GetChild(parent, i), value)) return true;
            return false;
        }

        private static void Focus(IntPtr handle)
        {
            if (IsIconic(handle)) ShowWindowAsync(handle, 9);
            Native.SetForegroundWindow(handle);
            if (Native.GetForegroundWindow() != handle)
            {
                uint process;
                uint foregroundThread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out process);
                uint thread = GetCurrentThreadId();
                uint targetThread = Native.GetWindowThreadProcessId(handle, out process);
                bool foregroundAttached = foregroundThread != 0 && foregroundThread != thread &&
                    AttachThreadInput(thread, foregroundThread, true);
                bool targetAttached = targetThread != 0 && targetThread != thread && targetThread != foregroundThread &&
                    AttachThreadInput(thread, targetThread, true);
                try
                {
                    BringWindowToTop(handle);
                    Native.SetForegroundWindow(handle);
                }
                finally
                {
                    if (targetAttached) AttachThreadInput(thread, targetThread, false);
                    if (foregroundAttached) AttachThreadInput(thread, foregroundThread, false);
                }
            }
            Wait(delegate
            {
                if (Native.GetForegroundWindow() == handle) return true;
                Native.SetForegroundWindow(handle);
                return false;
            }, "test window receives focus", () =>
            {
                IntPtr actual = Native.GetForegroundWindow();
                return Native.ClassName(handle) + " (" + handle + ") vs " + Native.ClassName(actual) + " (" + actual + ")";
            });
            Pump(120);
        }

        private static void Tap(Hotkey shortcut, IntPtr window)
        {
            if (Native.GetForegroundWindow() != window) Focus(window);
            ChordDown(shortcut, window);
            Pump(45);
            ChordUp(shortcut);
        }

        private static void ChordDown(Hotkey shortcut, IntPtr window)
        {
            if (Native.GetForegroundWindow() != window)
                throw new InvalidOperationException("Test input " + shortcut + " was withheld: expected " +
                    Native.ClassName(window) + ", foreground was " + Native.ClassName(Native.GetForegroundWindow()) + ".");
            if ((shortcut.Modifiers & Modifiers.Ctrl) != 0) KeyDown(Keys.ControlKey);
            if ((shortcut.Modifiers & Modifiers.Alt) != 0) KeyDown(Keys.Menu);
            if ((shortcut.Modifiers & Modifiers.Shift) != 0) KeyDown(Keys.ShiftKey);
            KeyDown(shortcut.Key);
        }

        private static void ChordUp(Hotkey shortcut)
        {
            KeyUp(shortcut.Key);
            if ((shortcut.Modifiers & Modifiers.Shift) != 0) KeyUp(Keys.ShiftKey);
            if ((shortcut.Modifiers & Modifiers.Alt) != 0) KeyUp(Keys.Menu);
            if ((shortcut.Modifiers & Modifiers.Ctrl) != 0) KeyUp(Keys.ControlKey);
        }

        private static void KeyDown(Keys key) { keybd_event((byte)key, 0, 0, IntPtr.Zero); }
        private static void KeyUp(Keys key) { keybd_event((byte)key, 0, 2, IntPtr.Zero); }

        private static void Pump(int milliseconds)
        {
            var clock = Stopwatch.StartNew();
            do { System.Windows.Forms.Application.DoEvents(); Thread.Sleep(10); }
            while (clock.ElapsedMilliseconds < milliseconds);
        }

        private static void Wait(Func<bool> ready, string purpose, Func<string> diagnostic = null)
        {
            var clock = Stopwatch.StartNew();
            do { Pump(10); if (ready()) { checks++; return; } } while (clock.ElapsedMilliseconds < 6000);
            throw new InvalidOperationException(purpose + (diagnostic == null ? "" : ". " + diagnostic()));
        }

        private static void Check(bool condition, string purpose)
        {
            if (!condition) throw new InvalidOperationException(purpose);
            checks++;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string name, string title);
        [DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr window);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid, out ISearchFixtureItem item);

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISearchFixtureItem { }

        [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISearchFixtureDialog
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, IntPtr types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr sink, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(ISearchFixtureItem folder);
            void SetFolder(ISearchFixtureItem folder);
            void GetFolder(out ISearchFixtureItem folder);
            void GetCurrentSelection(out ISearchFixtureItem selected);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName(out IntPtr name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel(); void SetFileNameLabel(); void GetResult(); void AddPlace(); void SetDefaultExtension(); void Close();
            void SetClientGuid(ref Guid id);
        }

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte key, byte scan, uint flags, IntPtr extra);
        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint thread, uint other, bool attach);
        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr handle);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr handle);
        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr handle, int command);
        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();
        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
    }
}
