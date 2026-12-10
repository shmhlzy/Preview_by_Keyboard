using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyboardPeek
{
    internal static class SettingsDpiChecks
    {
        internal static int Run(string images)
        {
            int cases = 0;
            using (var form = new SettingsForm(SystemIcons.Application, delegate { return null; }, delegate { return null; }))
            {
                form.ShowInTaskbar = false;
                form.LoadOptions(Settings.Defaults, null);
                form.Show();
                Application.DoEvents();
                int dpi = (int)GetDpiForWindow(form.Handle);
                Check(dpi >= 96 && Math.Abs(form.Font.Size - 9F * dpi / 72F) < 0.1F, "startup uses the actual DPI");
                if (images != null) Capture(form, images, "settings-native-" + (dpi * 100 / 96) + ".png");
                CheckLayout(form, dpi, false);
                cases++;

                var screens = Screen.AllScreens;
                var initial = Screen.FromHandle(form.Handle);
                var observed = new HashSet<int>();
                foreach (Screen display in screens)
                {
                    Rectangle monitor = display.WorkingArea;
                    form.Location = new Point(monitor.Left + (monitor.Width - form.Width) / 2,
                        monitor.Top + (monitor.Height - form.Height) / 2);
                    Application.DoEvents();
                    int monitorDpi = (int)GetDpiForWindow(form.Handle);
                    CheckMonitor(form, display, monitorDpi);
                    observed.Add(monitorDpi);
                    Console.WriteLine("Actual monitor {0}: {1} DPI", display.DeviceName, monitorDpi);
                    cases++;
                }
                if (screens.Length > 1 && observed.Count == 1)
                {
                    Screen other = Array.Find(screens, display => display.DeviceName != initial.DeviceName);
                    int simulated = dpi == 192 ? 240 : 192;
                    SendDpiChange(form, other, simulated);
                    CheckMonitor(form, other, simulated);
                    SendDpiChange(form, initial, dpi);
                    CheckMonitor(form, initial, dpi);
                    Console.WriteLine("Simulated WM_DPICHANGED across displays: {0} -> {1} -> {0} DPI", dpi, simulated);
                    cases += 2;
                }

                const string conflict = "Ctrl+Alt+Shift+Space 已被其他程序或 Windows 占用，请换一组快捷键后再保存。";
                form.LoadOptions(new Settings(Hotkey.Default, true, true), conflict);
                var work = Screen.FromHandle(form.Handle).WorkingArea;
                // The test changes the managed layout DPI while the native frame still has the display's minimum width.
                int narrowMinimum = GetSystemMetricsForDpi(28, GetDpiForWindow(form.Handle)) + 24; // SM_CXMIN
                foreach (int scale in new[] { 96, 144, 192, 240, 288, 96 })
                {
                    var regular = new Rectangle(work.Location, new Size(720 * scale / 96, 550 * scale / 96));
                    form.ApplyLayoutDpi(scale, regular, regular.Location);
                    Application.DoEvents();
                    CheckLayout(form, scale, false);
                    Check(regular.Contains(form.Bounds), "normal settings fit the work area");
                    cases++;

                    var narrow = new Rectangle(work.Location, new Size(Math.Max(narrowMinimum, 300 * scale / 96), 240 * scale / 96));
                    form.ApplyLayoutDpi(scale, narrow, narrow.Location);
                    Application.DoEvents();
                    CheckLayout(form, scale, true);
                    Check(narrow.Contains(form.Bounds), "constrained settings did not fit at " + scale + " DPI: " +
                        form.Bounds + " in " + narrow);
                    cases++;
                    Console.WriteLine("Settings and constrained layout at {0}%", scale * 100 / 96);
                }

                form.LoadOptions(Settings.Defaults, null);
                var content = (TableLayoutPanel)form.Controls["SettingsViewport"].Controls["SettingsContent"];
                var shortcutRow = (FlowLayoutPanel)content.GetControlFromPosition(0, 3);
                shortcutRow.Controls.OfType<Button>().Single(button => button.Text == "编辑快捷键").PerformClick();
                Check(shortcutRow.Controls.OfType<Button>().Single(button => button.Text == "完成").Visible,
                    "Done is displayed in the editing layout");
                foreach (int scale in new[] { 240, 288 })
                {
                    var narrow = new Rectangle(work.Location, new Size(300 * scale / 96, 240 * scale / 96));
                    form.ApplyLayoutDpi(scale, narrow, narrow.Location);
                    Application.DoEvents();
                    CheckLayout(form, scale, true);
                    cases++;
                }
            }
            return cases;
        }

        private static void CheckMonitor(SettingsForm form, Screen screen, int dpi)
        {
            Check(screen.DeviceName == Screen.FromHandle(form.Handle).DeviceName &&
                screen.WorkingArea.Contains(form.Bounds), "window fits on " + screen.DeviceName);
            Check(Math.Abs(form.Font.Size - 9F * dpi / 72F) < 0.1F, "font follows " + screen.DeviceName);
            int expectedWidth = (534 * dpi + 48) / 96;
            if (screen.WorkingArea.Width > expectedWidth + 80)
                Check(form.ClientSize.Width == expectedWidth, "window width follows display DPI");
            CheckLayout(form, dpi, false);
        }

        private static void SendDpiChange(SettingsForm form, Screen display, int dpi)
        {
            var work = display.WorkingArea;
            var suggested = new TrackpadForceClick.Native.Rect
            {
                Left = work.Left + work.Width / 4, Top = work.Top + work.Height / 4,
                Right = work.Left + work.Width * 3 / 4, Bottom = work.Top + work.Height * 3 / 4
            };
            SendMessage(form.Handle, 0x02E0, new IntPtr(dpi | (dpi << 16)), ref suggested);
            Application.DoEvents();
        }

        private static void CheckLayout(SettingsForm form, int dpi, bool scroll)
        {
            var viewport = (Panel)form.Controls["SettingsViewport"];
            var content = (TableLayoutPanel)viewport.Controls["SettingsContent"];
            string scale = dpi * 100 / 96 + "%";
            Check(viewport.VerticalScroll.Visible == scroll, "unexpected vertical scroll at " + scale +
                " in client " + form.ClientSize + ", viewport " + viewport.ClientSize +
                ", content " + content.Bounds + " / " + content.PreferredSize);
            Check(!viewport.HorizontalScroll.Visible, "horizontal scrolling at " + scale);
            Check(content.Width <= viewport.ClientSize.Width, "content is wider than the viewport at " + scale);
            foreach (Control control in content.Controls)
                CheckControl(control, scale);
            foreach (Control control in form.Controls)
                if (control != viewport) CheckControl(control, scale);
            var actions = (TableLayoutPanel)form.Controls["SettingsActions"];
            var reset = actions.GetControlFromPosition(0, 0);
            var save = actions.GetControlFromPosition(2, 0);
            Check(actions.Controls.Count == 2 && reset.Text == "恢复默认设置" && save.Text == "保存" &&
                reset.Left == actions.Padding.Left && save.Right == actions.ClientSize.Width - actions.Padding.Right &&
                form.ControlBox, "footer commands are reachable and aligned at " + scale);
            if (scroll)
            {
                viewport.ScrollControlIntoView(content.GetControlFromPosition(0, content.RowCount - 1));
                Application.DoEvents();
                Check(viewport.AutoScrollPosition.Y < 0, "bottom settings cannot be reached at " + scale);
                viewport.AutoScrollPosition = Point.Empty;
            }
        }

        private static void CheckControl(Control control, string scale)
        {
            string id = control.GetType().Name + " " + control.Text + " at " + scale;
            var parent = control.Parent.ClientRectangle;
            Check(parent.Contains(control.Bounds), id + " is cropped: " + control.Bounds + " in " + parent);
            var label = control as Label;
            if (label != null)
            {
                var measured = TextRenderer.MeasureText(label.Text, label.Font, new Size(label.Width, 32767),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
                Check(label.Height + 1 >= measured.Height, id + " loses text lines");
            }
            var edit = control as TextBox;
            if (edit != null)
            {
                var measured = TextRenderer.MeasureText(edit.Text, edit.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                Check(edit.Height >= edit.PreferredHeight && edit.ClientSize.Width >= measured.Width,
                    id + " clips the default shortcut");
            }
            if (control is Button || control is RadioButton || control is CheckBox)
            {
                Size preferred = control.GetPreferredSize(Size.Empty);
                Check(control.Width >= preferred.Width && control.Height >= preferred.Height, id + " clips the caption");
            }
            foreach (Control child in control.Controls)
                if (child.Visible) CheckControl(child, scale);
        }

        private static void Capture(Form form, string folder, string filename)
        {
            Directory.CreateDirectory(folder);
            using (var bitmap = new Bitmap(form.Width, form.Height))
            using (var canvas = Graphics.FromImage(bitmap))
            {
                var hdc = canvas.GetHdc();
                try { Check(PrintWindow(form.Handle, hdc, 2), "capture the native settings window"); }
                finally { canvas.ReleaseHdc(hdc); }
                bitmap.Save(Path.Combine(folder, filename), ImageFormat.Png);
            }
        }

        private static void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
        }

        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr window, IntPtr hdc, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, uint message,
            IntPtr wparam, ref TrackpadForceClick.Native.Rect rectangle);
    }
}
