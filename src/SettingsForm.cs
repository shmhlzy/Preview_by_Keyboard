using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TrackpadForceClick;

namespace KeyboardPeek
{
    internal sealed class SettingsForm : Form
    {
        private readonly Panel viewport = new Panel { Name = "SettingsViewport", Dock = DockStyle.Fill, AutoScroll = true };
        private readonly TableLayoutPanel content = new TableLayoutPanel
        {
            Name = "SettingsContent", Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, GrowStyle = TableLayoutPanelGrowStyle.AddRows
        };
        private readonly FlowLayoutPanel shortcutRow = FlowRow(), modes = FlowRow();
        private readonly TableLayoutPanel actions = new TableLayoutPanel
        {
            Name = "SettingsActions", Dock = DockStyle.Bottom, ColumnCount = 3, RowCount = 1,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        private readonly Label title = Label(Program.Title);
        private readonly Label introduction = Label("在资源管理器、桌面、标准文件对话框或 Everything 中选中一项，再按快捷键预览。焦点在搜索框或文件名输入框时，请先转到文件列表。");
        private readonly Label shortcutCaption = Label("预览快捷键");
        private readonly Label status = Label("");
        private readonly Label keepHint = Label("保留模式下，再按一次同一快捷键即可收起预览。");
        private readonly Button editShortcut = Command("编辑快捷键"), doneShortcut = Command("完成"), check = Command("检测冲突");
        private readonly Button resetButton = Command("恢复默认设置"), saveButton = Command("保存");
        private readonly ShortcutBox shortcut;
        private readonly RadioButton hold, keep;
        private readonly CheckBox closeOnFocusLoss, startOnLogin;
        private readonly Button removeStartup = Command("移除启动项…");
        private readonly Label startupHint = Label("自启后直接移动或删除会留下启动项。请先移除，旧版清理见 README.md。");
        private readonly Func<Hotkey, string> probe;
        private readonly Func<Settings, bool?, string> save;
        private Settings savedOptions = Settings.Defaults;
        private Font bodyFont, titleFont, shortcutFont;
        private int layoutDpi;

        internal SettingsForm(Icon icon, Func<Hotkey, string> probe, Func<Settings, bool?, string> save, StartupRegistration registration = null)
        {
            this.probe = probe;
            this.save = save;
            Text = Program.Title + " · 设置";
            Icon = icon;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = MinimizeBox = false;

            shortcut = new ShortcutBox(ShortcutChanged) { AccessibleName = "预览快捷键" };
            editShortcut.Click += delegate
            {
                SetShortcutEditing(true);
                ShowStatus("按下新的组合键，再点「完成」。", false);
                shortcut.Focus();
                shortcut.SelectAll();
            };
            doneShortcut.Click += delegate { CompleteShortcutEdit(); };
            check.Click += delegate { CheckShortcut(); };
            shortcutRow.Controls.Add(shortcut);
            shortcutRow.Controls.Add(editShortcut);
            shortcutRow.Controls.Add(doneShortcut);
            shortcutRow.Controls.Add(check);
            status.AccessibleName = "快捷键状态";

            hold = new RadioButton { Text = "按住预览，松开收起", AutoSize = true };
            keep = new RadioButton { Text = "按下预览，松开保留", AutoSize = true };
            modes.Controls.Add(hold);
            modes.Controls.Add(keep);
            closeOnFocusLoss = new CheckBox { Text = "保留的预览失焦时自动关闭", AutoSize = true };
            startOnLogin = new CheckBox { Text = "登录 Windows 后自动启动", AutoSize = true };
            var startup = registration ?? new StartupRegistration(Application.ExecutablePath);
            removeStartup.Name = "RemoveStartup";
            removeStartup.Click += delegate {
                if (startup.ShowCleanup(this))
                {
                    startOnLogin.Enabled = true;
                    startOnLogin.Checked = false;
                    ShowStatus("当前包的登录启动项已移除，无需再点保存。", false);
                }
            };
            startupHint.ForeColor = SystemColors.GrayText;
            var loginRow = FlowRow();
            loginRow.Controls.AddRange(new Control[] { startOnLogin, removeStartup });
            keep.CheckedChanged += delegate { closeOnFocusLoss.Enabled = keep.Checked; };

            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            foreach (Control control in new Control[] { title, introduction, shortcutCaption, shortcutRow, status,
                modes, closeOnFocusLoss, keepHint, loginRow, startupHint })
            {
                int row = content.RowCount++;
                content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                content.Controls.Add(control, 0, row);
            }
            viewport.Controls.Add(content);
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            saveButton.Click += delegate
            {
                if (TrySave(new Settings(savedOptions.Shortcut, keep.Checked, closeOnFocusLoss.Checked),
                    startOnLogin.Enabled ? (bool?)startOnLogin.Checked : null))
                    ShowStatus("已保存。", false);
            };
            resetButton.Click += delegate
            {
                if (!TrySave(Settings.Defaults, startOnLogin.Enabled ? (bool?)false : null)) return;
                DisplayOptions(Settings.Defaults);
                startOnLogin.Checked = false;
                ShowStatus("已恢复默认设置。", false);
            };
            resetButton.Anchor = AnchorStyles.Left;
            saveButton.Anchor = AnchorStyles.Right;
            actions.Controls.Add(resetButton, 0, 0);
            actions.Controls.Add(saveButton, 2, 0);
            Controls.Add(viewport);
            Controls.Add(actions);
            SetShortcutEditing(false);
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (e.CloseReason != CloseReason.UserClosing) return;
                e.Cancel = true;
                SetShortcutEditing(false);
                Hide();
            };
        }

        private static Label Label(string text)
        {
            return new Label { Text = text, AutoSize = true, UseMnemonic = false, Margin = Padding.Empty };
        }

        private static Button Command(string text)
        {
            return new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        }

        private static FlowLayoutPanel FlowRow()
        {
            return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        }

        protected override void OnLoad(EventArgs e)
        {
            ApplyLayoutDpi((int)GetDpiForWindow(Handle), Screen.FromHandle(Handle).WorkingArea, null);
            base.OnLoad(e);
        }

        protected override void WndProc(ref Message message)
        {
            const int dpiChanged = 0x02E0;
            if (message.Msg == dpiChanged && layoutDpi != 0 && message.LParam != IntPtr.Zero)
            {
                // WM_DPICHANGED supplies the target monitor's suggested window location in screen pixels.
                var bounds = (Native.Rect)Marshal.PtrToStructure(message.LParam, typeof(Native.Rect));
                var suggested = Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
                ApplyLayoutDpi((int)(message.WParam.ToInt64() & 0xffff),
                    Screen.FromRectangle(suggested).WorkingArea, suggested.Location);
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            if (keyData != Keys.Escape) return base.ProcessCmdKey(ref message, keyData);
            if (shortcut.Recording)
            {
                SetShortcutEditing(false);
                ShowStatus("已取消快捷键编辑。", false);
                editShortcut.Focus();
            }
            else Hide();
            return true;
        }

        internal void ApplyLayoutDpi(int dpi, Rectangle work, Point? location)
        {
            dpi = dpi > 0 ? dpi : 96;
            if (layoutDpi != dpi)
            {
                layoutDpi = dpi;
                ApplyMetrics();
            }
            FitWindow(work, location);
        }

        private void ApplyMetrics()
        {
            SuspendLayout();
            content.SuspendLayout();
            var oldBody = bodyFont;
            var oldTitle = titleFont;
            var oldShortcut = shortcutFont;
            bodyFont = new Font("Microsoft YaHei UI", 9F * layoutDpi / 72F, FontStyle.Regular, GraphicsUnit.Pixel);
            titleFont = new Font(bodyFont.FontFamily, 16F * layoutDpi / 72F, FontStyle.Bold, GraphicsUnit.Pixel);
            shortcutFont = new Font(bodyFont.FontFamily, 11F * layoutDpi / 72F, FontStyle.Regular, GraphicsUnit.Pixel);
            Font = bodyFont;
            title.Font = titleFont;
            shortcut.Font = shortcutFont;
            content.Padding = new Padding(Dip(22), Dip(16), Dip(22), Dip(12));
            actions.Padding = new Padding(Dip(22), Dip(4), Dip(22), Dip(16));
            title.Margin = Below(5);
            introduction.Margin = Below(15);
            shortcutCaption.Margin = Below(5);
            shortcutRow.Margin = Below(5);
            status.Margin = Below(9);
            status.MinimumSize = new Size(0, bodyFont.Height * 2);
            modes.Margin = Below(4);
            hold.Margin = new Padding(0, 0, Dip(16), Dip(4));
            keep.Margin = Below(4);
            closeOnFocusLoss.Margin = Below(10);
            keepHint.Margin = Below(5);
            startOnLogin.Margin = new Padding(0, Dip(6), Dip(16), Dip(4));
            removeStartup.Margin = Below(5);
            foreach (Button button in new[] { editShortcut, doneShortcut, check, resetButton, saveButton, removeStartup })
            {
                button.MinimumSize = new Size(Dip(88), Dip(29));
                button.Padding = new Padding(Dip(9), Dip(3), Dip(9), Dip(3));
            }
            editShortcut.Margin = doneShortcut.Margin = new Padding(0, 0, Dip(8), 0);
            content.ResumeLayout(false);
            ResumeLayout(false);
            if (oldBody != null) oldBody.Dispose();
            if (oldTitle != null) oldTitle.Dispose();
            if (oldShortcut != null) oldShortcut.Dispose();
        }

        private void FitWindow(Rectangle work, Point? location)
        {
            Size frame = Size - ClientSize;
            int width = Math.Min(Dip(534), Math.Max(1, work.Width - frame.Width - Dip(16)));
            int heightLimit = Math.Max(1, work.Height - frame.Height - Dip(16));
            Point scroll = viewport.AutoScrollPosition;
            viewport.AutoScrollPosition = Point.Empty;
            viewport.AutoScroll = false;
            ClientSize = new Size(width, Math.Min(ClientSize.Height, heightLimit));
            SetContentWidth(width);
            PerformLayout();
            viewport.PerformLayout();
            int height = content.Height + actions.Height;
            ClientSize = new Size(width, Math.Min(height, heightLimit));
            if (height > heightLimit)
            {
                viewport.AutoScroll = true;
                viewport.PerformLayout();
                SetContentWidth(viewport.ClientSize.Width);
                viewport.PerformLayout();
                viewport.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
            }
            var origin = location ?? new Point(work.Left + (work.Width - Width) / 2, work.Top + (work.Height - Height) / 2);
            Location = new Point(Within(origin.X, work.Left, work.Right - Width),
                Within(origin.Y, work.Top, work.Bottom - Height));
        }

        private void SetContentWidth(int width)
        {
            int inner = Math.Max(1, width - content.Padding.Horizontal);
            foreach (Control control in content.Controls)
                control.MaximumSize = new Size(inner, 0);
            int gap = Dip(8);
            var editSize = (shortcut.Recording ? doneShortcut : editShortcut).GetPreferredSize(Size.Empty);
            var checkSize = check.GetPreferredSize(Size.Empty);
            int inlineWidth = inner - editSize.Width - checkSize.Width - 2 * gap;
            bool inline = inlineWidth >= Dip(174);
            shortcut.Width = inline ? inlineWidth : inner;
            shortcut.Margin = inline
                ? new Padding(0, Math.Max(0, (Math.Max(editSize.Height, checkSize.Height) - shortcut.PreferredHeight) / 2), gap, 0)
                : Below(5);
        }

        private int Dip(int value) { return (value * layoutDpi + 48) / 96; }
        private Padding Below(int gap) { return new Padding(0, 0, 0, Dip(gap)); }
        private static int Within(int value, int lower, int upper) { return Math.Max(lower, Math.Min(value, upper)); }

        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr window);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            if (bodyFont != null) bodyFont.Dispose();
            if (titleFont != null) titleFont.Dispose();
            if (shortcutFont != null) shortcutFont.Dispose();
        }

        internal void LoadOptions(Settings settings, string notice, StartupState? login = StartupState.Disabled)
        {
            DisplayOptions(settings);
            startOnLogin.Enabled = login.HasValue && login.Value != StartupState.OtherPath;
            startOnLogin.Checked = login == StartupState.Enabled;
            string hint = login == StartupState.OtherPath
                ? "同名启动项不属于当前便携包。请按 README.md 核对，保存不会改动它。"
                : "点「编辑快捷键」录入新的组合。";
            ShowStatus(notice ?? hint, notice != null);
        }

        private void DisplayOptions(Settings settings)
        {
            savedOptions = settings;
            SetShortcutEditing(false);
            keep.Checked = settings.Keep;
            hold.Checked = !settings.Keep;
            closeOnFocusLoss.Checked = settings.CloseOnFocusLoss;
            closeOnFocusLoss.Enabled = settings.Keep;
        }

        private void SetShortcutEditing(bool editing)
        {
            shortcut.Recording = editing;
            shortcut.TabStop = editing;
            editShortcut.Visible = !editing;
            doneShortcut.Visible = editing;
            saveButton.Enabled = !editing;
            AcceptButton = editing ? doneShortcut : saveButton;
            if (!editing) shortcut.Shortcut = savedOptions.Shortcut;
        }

        private void CompleteShortcutEdit()
        {
            if (!TrySave(new Settings(shortcut.Shortcut, savedOptions.Keep, savedOptions.CloseOnFocusLoss)))
            {
                shortcut.Focus();
                return;
            }
            SetShortcutEditing(false);
            ShowStatus("快捷键已保存。", false);
            editShortcut.Focus();
        }

        private bool TrySave(Settings candidate, bool? login = null)
        {
            string error = save(candidate, login);
            if (error != null)
            {
                ShowStatus(error, true);
                return false;
            }
            savedOptions = candidate;
            return true;
        }

        private void ShortcutChanged(string error)
        {
            ShowStatus(error ?? "已录入 " + shortcut.Shortcut + "。点「完成」应用。", error != null);
        }

        private void CheckShortcut()
        {
            string error = probe(shortcut.Shortcut);
            ShowStatus(error ?? shortcut.Shortcut + " 当前可注册。", error != null);
            if (shortcut.Recording) shortcut.Focus();
        }

        private void ShowStatus(string message, bool error)
        {
            status.ForeColor = error ? Color.Firebrick : SystemColors.GrayText;
            status.Text = message;
            if (layoutDpi != 0) FitWindow(Screen.FromHandle(Handle).WorkingArea, Location);
        }

        private sealed class ShortcutBox : TextBox
        {
            private readonly Action<string> recorded;
            private Hotkey current;
            internal bool Recording { get; set; }

            internal ShortcutBox(Action<string> recorded)
            {
                this.recorded = recorded;
                ReadOnly = true;
                ShortcutsEnabled = false;
                BackColor = SystemColors.Window;
            }

            internal Hotkey Shortcut
            {
                get { return current; }
                set { current = value; Text = value.ToString(); SelectionLength = 0; }
            }

            protected override bool ProcessCmdKey(ref Message message, Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                if (!Recording || keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab) ||
                    keyData == Keys.Escape || keyData == Keys.Enter)
                    return base.ProcessCmdKey(ref message, keyData);
                if (Hotkey.IsModifier(key)) return true;
                var candidate = Hotkey.FromKeyData(keyData);
                string error = candidate.ValidationError;
                Shortcut = candidate;
                recorded(error);
                return true;
            }
        }
    }
}
