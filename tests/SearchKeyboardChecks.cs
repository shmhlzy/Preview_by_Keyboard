using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Forms;
using TrackpadForceClick;

namespace KeyboardPeek
{
    internal static partial class Checks
    {
        private static void CheckKeyboardSearch(string installedExe, string edition, string columns)
        {
            bool blocked = edition == "blocked";
            if (!blocked && edition != "everything") throw new ArgumentException("Unknown search fixture edition.");
            if (columns != "columns" && columns != "hidden" && columns != "offscreen")
                throw new ArgumentException("Unknown search fixture mode.");
            IntPtr original = Native.GetForegroundWindow();
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "search-fixture-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string fileName = blocked ? "Keyboard search fixture.exe" : "Everything.exe";
            string exe = Path.Combine(directory, fileName);
            try
            {
                File.Copy(Path.GetFullPath(installedExe), exe);
                var testShortcut = new Hotkey(Modifiers.Ctrl | Modifiers.Alt | Modifiers.Shift, Keys.F11);
                string config = Path.Combine(directory, "test.settings");
                var settings = new Settings(testShortcut, true, false);
                settings.Save(config);
                LocalPreviewChecks.SearchSmoke(exe, columns, (root, list, rows, expected) =>
                {
                    Focus(root);
                    list.SetFocus();
                    if (blocked)
                    {
                        Check(KeyboardSelection.Capture(root) == null, "unrecognized search executable is excluded");
                        return;
                    }
                    rows[0].SetFocus();
                    using (var app = new TrayApp(config))
                    using (var probe = new HotkeyWindow(delegate { }, delegate { }))
                    {
                        Wait(() => probe.Probe(testShortcut) != null, "file result window registers the test shortcut",
                            () => "foreground=" + Native.ClassName(Native.GetForegroundWindow()) + ", capture=" +
                                (KeyboardSelection.Capture(root) != null) + ", editing=" + Native.HasTextInputFocus(root));
                        Check(app.ApplySettings(settings) == null, "this test instance owns the search shortcut");
                        try
                        {
                            if (columns == "offscreen")
                            {
                                CheckOffscreenSearch(app, testShortcut, root, list, rows[0], expected);
                                return;
                            }
                            foreach (AutomationElement row in rows)
                            {
                                var item = (SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern);
                                item.Select();
                                row.SetFocus();
                                Wait(() => item.Current.IsSelected && Native.GetForegroundWindow() == root, "search row is selected");
                                var target = KeyboardSelection.Capture(root);
                                Check(target != null && target.KeyboardSelection, "keyboard selects the result list without a pointer hit");
                                SelectionIssue issue;
                                string path = KeyboardSelection.Read(target, null, out issue);
                                string marker;
                                Check(path != null && expected.ContainsKey(path), "read a distinct fixture path: " + issue);
                                marker = expected[path];
                                if (columns == "columns")
                                {
                                    System.Windows.Rect ignored;
                                    var cells = SearchResultSelection.Children(row, out ignored);
                                    Check(cells != null && cells.Contains(Path.GetDirectoryName(path)) &&
                                        Path.GetFileName(path) == row.Current.Name, "path and name match the selected row");
                                }
                                if (expected.Count == rows.Count)
                                {
                                    Check(app.ApplySettings(new Settings(testShortcut, false, false)) == null,
                                        "enable hold mode for search results");
                                    ChordDown(testShortcut, root);
                                    WaitForPreview(app, visual => HasText(visual, marker), "held shortcut renders a search result");
                                    ChordUp(testShortcut);
                                    Wait(() => app.CurrentPreview == null, "release closes the search result");
                                    Check(app.ApplySettings(settings) == null, "restore retained search previews");
                                }
                                Tap(testShortcut, root);
                                var session = WaitForPreview(app, visual => HasText(visual, marker), "keyboard renders the selected search result");
                                CheckPreviewMonitor(session, row);
                                Tap(testShortcut, root);
                                Wait(() => app.CurrentPreview == null, "same shortcut closes the retained search result");
                                expected.Remove(path);
                            }
                            Check(expected.Count == 0, "rendered duplicate leaf names and the Unicode row");
                            if (Native.ClassName(new IntPtr(list.Current.NativeWindowHandle)) == "SysListView32")
                            {
                                ((SelectionItemPattern)rows[0].GetCurrentPattern(SelectionItemPattern.Pattern)).AddToSelection();
                                SelectionIssue issue;
                                var target = KeyboardSelection.Capture(root);
                                Check(target != null && KeyboardSelection.Read(target, null, out issue) == null &&
                                    issue == SelectionIssue.Multiple, "multiple search selections cannot open a preview");
                            }
                        }
                        finally { ChordUp(testShortcut); }
                    }
                });
            }
            finally
            {
                if (original != IntPtr.Zero) Native.SetForegroundWindow(original);
                Directory.Delete(directory, true);
            }
        }

        private static void CheckOffscreenSearch(TrayApp app, Hotkey shortcut, IntPtr root,
            AutomationElement list, AutomationElement row, Dictionary<string, string> expected)
        {
            var item = (SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern);
            item.Select();
            row.SetFocus();
            var initial = KeyboardSelection.Capture(root);
            Check(initial != null, "capture the visible search row");
            SelectionIssue issue;
            string path = KeyboardSelection.Read(initial, null, out issue);
            Check(path != null && expected.ContainsKey(path), "resolve the visible selected row");
            var scroll = (ScrollPattern)list.GetCurrentPattern(ScrollPattern.Pattern);
            Check(scroll.Current.VerticallyScrollable, "the search fixture has multiple pages");
            scroll.SetScrollPercent(ScrollPattern.NoScroll, 100);
            Wait(() => row.Current.IsOffscreen ||
                System.Windows.Rect.Intersect(list.Current.BoundingRectangle, row.Current.BoundingRectangle).IsEmpty,
                "the selected search row scrolled out of view");
            Check(item.Current.IsSelected, "scrolling preserves the original selection");
            var scrolled = KeyboardSelection.Capture(root);
            Check(scrolled != null && KeyboardSelection.Read(scrolled, null, out issue) == path &&
                scrolled.ImageAnchor.IsEmpty, "read the same selected file using the list as its fallback anchor");
            Tap(shortcut, root);
            WaitForPreview(app, visual => HasText(visual, expected[path]), "preview the offscreen search row");
            Tap(shortcut, root);
            Wait(() => app.CurrentPreview == null, "close the offscreen preview");
        }
    }
}
