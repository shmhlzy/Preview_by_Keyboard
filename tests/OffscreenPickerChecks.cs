using System;
using System.IO;
using System.Windows.Automation;
using System.Windows.Forms;
using TrackpadForceClick;

namespace KeyboardPeek
{
    internal static partial class Checks
    {
        private static void CheckPickerOffscreen()
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picker-scroll-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "keyboard-test.txt"), Body);
                for (int index = 0; index < 96; index++)
                    File.WriteAllText(Path.Combine(folder, "row-" + index.ToString("D3") + ".txt"), "Other result");
                var shortcut = new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11);
                string config = Path.Combine(folder, "test.settings");
                new Settings(shortcut, true, false).Save(config);
                using (var app = new TrayApp(config))
                    CheckPicker(app, shortcut, folder, "save", scrollSelection: true);
            }
            finally { Directory.Delete(folder, true); }
        }

        private static void ScrollPickerSelectionOffscreen(IntPtr dialog, AutomationElement row)
        {
            var target = KeyboardSelection.Capture(dialog);
            Check(target != null, "picker list is ready before scrolling");
            var view = AutomationElement.FromHandle(target.ShellView);
            object pattern;
            if (!view.TryGetCurrentPattern(ScrollPattern.Pattern, out pattern))
            {
                var provider = view.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.IsScrollPatternAvailableProperty, true));
                Check(provider != null && provider.TryGetCurrentPattern(ScrollPattern.Pattern, out pattern),
                    "picker exposes a scrollable list");
            }
            var scroll = (ScrollPattern)pattern;
            var state = scroll.Current;
            Check(state.VerticallyScrollable || state.HorizontallyScrollable, "picker contains more than one view of files");
            if (state.VerticallyScrollable)
                scroll.SetScrollPercent(ScrollPattern.NoScroll, state.VerticalScrollPercent <= 50 ? 100 : 0);
            else
                scroll.SetScrollPercent(state.HorizontalScrollPercent <= 50 ? 100 : 0, ScrollPattern.NoScroll);
            Wait(() => row.Current.IsOffscreen, "picker selected row scrolled out of view");
            var selected = (SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern);
            Check(selected.Current.IsSelected, "picker scroll retains its selection");
            target = KeyboardSelection.Capture(dialog);
            Check(target != null, "capture the picker list after scrolling");
            SelectionIssue issue;
            string path = KeyboardSelection.Read(target, null, out issue);
            Check(path != null && target.ImageAnchor.IsEmpty, "picker resolves an offscreen selection using the list anchor: " + issue);
        }
    }
}
