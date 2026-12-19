using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using Microsoft.Win32.SafeHandles;
using UiaRect = System.Windows.Rect;

namespace TrackpadForceClick
{
    internal enum SearchSource
    {
        None, Everything,
    }

    // Search results belong to a particular window. A second SDK query can have
    // a different filter, order or database, even if the visible text is identical.
    internal static class SearchResultSelection
    {
        private const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;
        [ThreadStatic] private static WindowIdentity lastKeyboardWindow;

        private sealed class WindowIdentity
        {
            internal IntPtr Window;
            internal int ProcessId;
            internal string ClassName, Image;
            internal object SearchPrograms;
            internal SearchSource Source;
        }

        internal static bool IsList(string type)
        {
            return type.Equals("SysListView32", IgnoreCase) || type.Equals("EVERYTHING_LISTVIEW", IgnoreCase);
        }

        private static bool IsEverythingWindow(string type)
        {
            return type.Equals("EVERYTHING", IgnoreCase) || type.StartsWith("EVERYTHING_(", IgnoreCase);
        }

        internal static SearchSource Identify(string executable, string windowClass)
        {
            if (string.IsNullOrEmpty(executable) || !executable.EndsWith(".exe", IgnoreCase)) return SearchSource.None;
            string name = Path.GetFileNameWithoutExtension(executable);
            if ((name.Equals("Everything", IgnoreCase) || name.Equals("Everything64", IgnoreCase) ||
                name.Equals("Everything32", IgnoreCase)) && IsEverythingWindow(windowClass)) return SearchSource.Everything;
            return SearchSource.None;
        }

        internal static PreviewTarget Surface(Point point, IntPtr hit, IntPtr root, IntPtr foregroundAtDown)
        {
            // Only a list itself can initiate a press. Header, editor and
            // search-box HWNDs are never promoted to the list underneath.
            if (hit == IntPtr.Zero || root == IntPtr.Zero || !IsList(Native.ClassName(hit)) ||
                Native.GetAncestor(hit, 2) != root || !Native.IsWindowVisible(hit)) return null;
            uint pid;
            if (Native.GetWindowThreadProcessId(root, out pid) == 0 || !Native.OwnedBy(hit, (int)pid)) return null;
            string image = ReadProcessImage((int)pid);
            var source = Identify(image, Native.ClassName(root));
            if (source == SearchSource.None) return null;
            return CreateTarget(root, foregroundAtDown, hit, (int)pid, source, point, image);
        }

        internal static PreviewTarget CaptureKeyboard(IntPtr root)
        {
            if (root == IntPtr.Zero || Native.GetForegroundWindow() != root) return null;
            string windowClass = Native.ClassName(root);
            if (!IsEverythingWindow(windowClass)) return null;
            uint pid;
            if (Native.GetWindowThreadProcessId(root, out pid) == 0) return null;
            var window = IdentifyKeyboardWindow(root, (int)pid, windowClass);
            var source = window.Source;
            if (source == SearchSource.None) return null;
            IntPtr list = Native.SingleVisibleChild(root, IsList, null);
            Native.Rect bounds;
            if (list == IntPtr.Zero || Native.GetAncestor(list, 2) != root || !Native.OwnedBy(list, (int)pid) ||
                !Native.GetWindowRect(list, out bounds) ||
                bounds.Left >= bounds.Right || bounds.Top >= bounds.Bottom) return null;
            var point = new Point(bounds.Left + (bounds.Right - bounds.Left) / 2,
                bounds.Top + (bounds.Bottom - bounds.Top) / 2);
            var target = CreateTarget(root, root, list, (int)pid, source, point, window.Image);
            target.KeyboardSelection = true;
            return target;
        }

        private static WindowIdentity IdentifyKeyboardWindow(IntPtr root, int pid, string windowClass)
        {
            object searchPrograms = null;
            var cached = lastKeyboardWindow;
            if (cached != null && cached.Window == root && cached.ProcessId == pid &&
                cached.ClassName == windowClass && ReferenceEquals(cached.SearchPrograms, searchPrograms))
                return cached;
            string image = ReadProcessImage(pid);
            lastKeyboardWindow = new WindowIdentity { Window = root, ProcessId = pid, ClassName = windowClass,
                SearchPrograms = searchPrograms, Image = image, Source = Identify(image, windowClass) };
            return lastKeyboardWindow;
        }

        private static PreviewTarget CreateTarget(IntPtr root, IntPtr foregroundAtDown, IntPtr list,
            int pid, SearchSource source, Point point, string image)
        {
            return new PreviewTarget { Search = source, SearchPid = pid, SearchImage = image, ShellView = list, Hit = list,
                Foreground = root, ForegroundAtDown = foregroundAtDown, Point = point };
        }

        private static string ReadProcessImage(int pid)
        {
            const uint queryLimitedInformation = 0x1000;
            using (var process = OpenProcess(queryLimitedInformation, false, pid))
            {
                if (process.IsInvalid) return null;
                var path = new StringBuilder(512);
                int size = path.Capacity;
                if (QueryFullProcessImageName(process, 0, path, ref size)) return path.ToString();
                if (Marshal.GetLastWin32Error() != 122) return null; // ERROR_INSUFFICIENT_BUFFER
                path.Capacity = 32768;
                size = path.Capacity;
                return QueryFullProcessImageName(process, 0, path, ref size) ? path.ToString() : null;
            }
        }

        internal static PreviewTarget Capture(IntPtr root, IntPtr atDown)
        {
            Point point;
            if (Native.GetForegroundWindow() != root || !Native.GetPhysicalCursorPos(out point)) return null;
            foreach (int key in new[] { 0x10, 0x11, 0x12, 0x5b, 0x5c })
                if (Native.GetAsyncKeyState(key) < 0) return null;
            return Surface(point, Native.WindowFromPhysicalPoint(point), root, atDown);
        }

        internal static bool AtPoint(UiaRect list, UiaRect row, Point point)
        {
            return !row.IsEmpty && row.Width > 0 && row.Height > 0 && list.Contains(point.X, point.Y) &&
                row.Contains(point.X, point.Y) && point.X < row.Right && point.Y < row.Bottom;
        }

        private static bool ValidLeaf(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 255 || name.EndsWith(".", StringComparison.Ordinal) ||
                name.EndsWith(" ", StringComparison.Ordinal) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            string device = name.Split('.')[0].TrimEnd().ToUpperInvariant();
            return device != "CON" && device != "NUL" && device != "PRN" && device != "AUX" &&
                device != "CONIN$" && device != "CONOUT$" && !(device.Length == 4 &&
                (device.StartsWith("COM", StringComparison.Ordinal) || device.StartsWith("LPT", StringComparison.Ordinal)) &&
                "0123456789¹²³".IndexOf(device[3]) >= 0);
        }

        private static bool LooksShortened(string value)
        {
            // An ellipsis inside a real name (e.g. “draft…final.txt”) is valid.
            return value.EndsWith("…", StringComparison.Ordinal) || value.IndexOf("…\\", StringComparison.Ordinal) >= 0 ||
                value.EndsWith("...", StringComparison.Ordinal) || value.IndexOf("...\\", StringComparison.Ordinal) >= 0;
        }

        internal static string CheckedFullPath(string value, string expectedName)
        {
            if (string.IsNullOrEmpty(value) || value.Length >= 32767 || LooksShortened(value)) return null;
            string path = CommonPickerSelection.CanonicalPath(value);
            if (path == null) return null;
            string leaf = Path.GetFileName(path);
            if (!ValidLeaf(leaf) || (!string.Equals(leaf,expectedName,StringComparison.Ordinal) &&
                !string.Equals(path,expectedName,StringComparison.Ordinal))) return null;
            return path;
        }

        // Read columns by header and in their current display order. A hidden
        // Path column must never turn a size, date or unrelated string into a path.
        internal static string FromColumns(string rowName, IList<string> headers, IList<string> cells)
        {
            bool conflict;
            return FromColumns(rowName, headers, cells, out conflict);
        }

        internal static string FromColumns(string rowName, IList<string> headers, IList<string> cells, out bool conflict)
        {
            conflict = true;
            if (string.IsNullOrEmpty(rowName) || headers == null || cells == null || headers.Count != cells.Count) return null;
            string parent = null, full = null, name = null;
            for (int i = 0; i < headers.Count; i++)
            {
                switch ((headers[i] ?? "").Trim().ToUpperInvariant())
                {
                    case "NAME": case "FILE NAME": case "FILENAME": case "名称": case "文件名":
                    case "名稱": case "檔名": case "文件名称": case "檔案名稱":
                        if (name != null || string.IsNullOrEmpty(cells[i])) return null;
                        name = cells[i]; break;
                    case "FOLDER": case "LOCATION": case "PATH": case "FOLDER PATH": case "DIRECTORY": case "路径": case "路徑":
                    case "所在路径": case "目录": case "文件夹路径": case "資料夾路徑":
                        if (parent != null || string.IsNullOrEmpty(cells[i])) return null;
                        parent = cells[i]; break;
                    case "FULL PATH": case "FULL PATH AND NAME": case "完整路径": case "完整路徑":
                    case "完整路径和名称": case "完整路径和文件名": case "完整路徑和檔名":
                    case "FULL PATH AND FILE NAME": case "FULL PATH AND FILENAME":
                    case "全路径": case "完整文件名":
                        if (full != null || string.IsNullOrEmpty(cells[i])) return null;
                        full = cells[i]; break;
                }
            }
            if (name == null) name = rowName;
            if (!string.Equals(rowName,name,StringComparison.Ordinal) &&
                !string.Equals(rowName,full,StringComparison.Ordinal)) return null;
            string absolute = CheckedFullPath(name, name);
            if (full != null)
            {
                var verified = CheckedFullPath(full, name);
                if (verified == null || (absolute != null && !string.Equals(verified, absolute, StringComparison.Ordinal))) return null;
                absolute = verified;
            }
            if (parent != null)
            {
                string directory = CommonPickerSelection.CanonicalPath(parent);
                string leaf = absolute == null ? name : Path.GetFileName(absolute);
                if (directory == null || !ValidLeaf(leaf)) return null;
                string candidate = CheckedFullPath(directory.TrimEnd('\\') + "\\" + leaf, leaf);
                if (candidate == null || (absolute != null && !string.Equals(candidate, absolute, StringComparison.Ordinal))) return null;
                absolute = candidate;
            }
            // Unknown columns, such as a shortcut target, neither identify nor contradict the result.
            conflict = false;
            return absolute;
        }

        internal static List<string> Children(AutomationElement parent, out UiaRect firstCell)
        {
            firstCell = UiaRect.Empty;
            if (parent == null) return null;
            var walker = TreeWalker.RawViewWalker;
            var values = new List<string>();
            for (var cell = walker.GetFirstChild(parent); cell != null; cell = walker.GetNextSibling(cell))
            {
                if (values.Count == 64) return null;
                if (values.Count == 0) firstCell = cell.Current.BoundingRectangle;
                values.Add(cell.Current.Name);
            }
            return values;
        }

        private static string DirectPath(PreviewTarget target, AutomationElement row, string name)
        {
            IntPtr header = FindWindowEx(target.ShellView, IntPtr.Zero, "SysHeader32", null);
            if (header != IntPtr.Zero && Native.OwnedBy(header, target.SearchPid) && Native.IsWindowVisible(header))
            {
                UiaRect ignored;
                var cells = Children(row, out target.HitNameCellBounds);
                if (cells == null) return null;
                if (cells.Count != 0)
                {
                    var titles = Children(AutomationElement.FromHandle(header), out ignored);
                    if (titles == null || cells.Count != titles.Count) return null;
                    bool conflict;
                    var path = FromColumns(name, titles, cells, out conflict);
                    if (path != null || conflict) return path;
                }
            }
            string absolute = CheckedFullPath(name, name);
            if (absolute != null) return absolute;
            string statusPath = StatusPath(target, name);
            if (statusPath != null) return statusPath;
            // Everything 1.5 also exposes the focused path when Path is hidden.
            // Accept it only for the focused, singly selected row of this window.
            if (!row.Current.HasKeyboardFocus) return null;
            IntPtr focus = FindWindowEx(target.Foreground, IntPtr.Zero, "EVERYTHING_RESULT_LIST_FOCUS", null);
            if (focus == IntPtr.Zero || !Native.OwnedBy(focus,target.SearchPid)) return null;
            const int capacity = 32768;
            var text = new char[capacity];
            var buffer = GCHandle.Alloc(text, GCHandleType.Pinned);
            try
            {
                IntPtr length;
                int error;
                if (!Native.TrySendPreviewMessage(focus, 0x000D, new IntPtr(capacity), buffer.AddrOfPinnedObject(), out length, out error))
                {
                    CheckAccess(error);
                    return null;
                }
                if (length.ToInt64() <= 0 || length.ToInt64() >= capacity - 1) return null;
                return CheckedFullPath(new string(text, 0, length.ToInt32()), name);
            }
            finally { buffer.Free(); }
        }

        // The pre-1.4 owner-drawn list exposes the name and selection but no
        // subitems. Its first status pane can expose the selected absolute path.
        private static string StatusPath(PreviewTarget target, string name)
        {
            IntPtr bar = FindWindowEx(target.Foreground, IntPtr.Zero, "msctls_statusbar32", null);
            if (bar == IntPtr.Zero || !Native.OwnedBy(bar,target.SearchPid) || !Native.IsWindowVisible(bar)) return null;
            return StatusText(AutomationElement.FromHandle(bar), name);
        }

        internal static string StatusText(AutomationElement status, string name)
        {
            if (status == null) return null;
            var pane = TreeWalker.RawViewWalker.GetFirstChild(status);
            if (pane == null || pane.Current.IsOffscreen) return null;
            return CheckedFullPath(pane.Current.Name, name);
        }

        internal static void CheckAccess(int error)
        {
            if (error == 5) throw new UnauthorizedAccessException();
        }

        internal static string Read(PreviewTarget target, out SelectionIssue issue)
        {
            try { return ReadRow(target, out issue); }
            catch (UnauthorizedAccessException) { issue = SelectionIssue.SearchAccessDenied; return null; }
            catch (COMException ex)
            {
                if (ex.ErrorCode != unchecked((int)0x80070005)) throw;
                issue = SelectionIssue.SearchAccessDenied;
                return null;
            }
        }

        private static string ReadRow(PreviewTarget target, out SelectionIssue issue)
        {
            issue = SelectionIssue.ViewPending;
            if (target.Search == SearchSource.None || !Native.OwnedBy(target.Foreground,target.SearchPid) ||
                !Native.OwnedBy(target.ShellView,target.SearchPid) || !Native.IsWindowVisible(target.ShellView) ||
                Native.GetAncestor(target.ShellView,2) != target.Foreground) return null;
            string currentImage = PreviewPipe.ProcessImage(target.SearchPid);
            if (string.IsNullOrEmpty(currentImage) ||
                !string.Equals(currentImage, target.SearchImage, StringComparison.OrdinalIgnoreCase) ||
                Identify(currentImage, Native.ClassName(target.Foreground)) != target.Search)
            { issue = SelectionIssue.SearchRowChanged; return null; }
            if (Native.HasTextInputFocus(target.Foreground,target.ShellView))
            { issue = SelectionIssue.Editing; return null; }

            // Avoid materializing thousands of selected rows in a native list.
            if (Native.ClassName(target.ShellView).Equals("SysListView32",IgnoreCase))
            {
                long count;
                int error;
                if (!Native.TryGetListSelectionCount(target.ShellView, out count, out error))
                {
                    CheckAccess(error);
                    return null;
                }
                if (count > 1) { issue = SelectionIssue.Multiple; return null; }
            }
            var list = AutomationElement.FromHandle(target.ShellView);
            object pattern;
            if (list == null || list.Current.ProcessId != target.SearchPid ||
                !list.TryGetCurrentPattern(SelectionPattern.Pattern,out pattern)) return null;
            var selection = (SelectionPattern)pattern;
            var selected = selection.Current.GetSelection();
            if (selected.Length != 1)
            { issue = selected.Length > 1 ? SelectionIssue.Multiple : SelectionIssue.SelectionPending; return null; }
            var row = selected[0];
            var current = row.Current;
            var bounds = current.BoundingRectangle;
            if (current.ProcessId != target.SearchPid ||
                (current.ControlType != ControlType.DataItem && current.ControlType != ControlType.ListItem) ||
                (!target.KeyboardSelection && (current.IsOffscreen ||
                    !AtPoint(list.Current.BoundingRectangle, bounds, target.Point))))
            { issue = SelectionIssue.SelectionPending; return null; }

            string name = current.Name;
            if (target.KeyboardSelection) target.HitNameCellBounds = UiaRect.Empty;
            string path = DirectPath(target,row,name);
            if (path == null) { issue = SelectionIssue.SearchPathUnavailable; return null; }
            if (target.SearchPath != null && !string.Equals(path,target.SearchPath,StringComparison.Ordinal))
            { issue = SelectionIssue.SearchRowChanged; return null; }
            if (!Native.OwnedBy(target.Foreground, target.SearchPid) || !Native.OwnedBy(target.ShellView, target.SearchPid) ||
                Native.GetAncestor(target.ShellView, 2) != target.Foreground || row.Current.Name != name)
            { issue = SelectionIssue.SearchRowChanged; return null; }
            if (target.KeyboardSelection)
            {
                // A query or sort can replace the selected row while reading its cells.
                var remaining = selection.Current.GetSelection();
                if (remaining.Length != 1 || !Automation.Compare(row, remaining[0]))
                { issue = SelectionIssue.SearchRowChanged; return null; }
                bounds = row.Current.BoundingRectangle;
                var listBounds = list.Current.BoundingRectangle;
                var visible = UiaRect.Intersect(listBounds, bounds);
                if (row.Current.IsOffscreen || visible.IsEmpty || visible.Width <= 0 || visible.Height <= 0)
                {
                    bounds = UiaRect.Empty;
                    visible = listBounds;
                }
                if (!visible.IsEmpty && visible.Width > 0 && visible.Height > 0)
                    target.Point = new Point((int)Math.Floor(visible.Left + visible.Width / 2),
                        (int)Math.Floor(visible.Top + visible.Height / 2));
            }
            else if (!AtPoint(list.Current.BoundingRectangle, row.Current.BoundingRectangle, target.Point))
            { issue = SelectionIssue.SearchRowChanged; return null; }

            target.SearchBounds = bounds;
            target.SearchPath = path;
            target.SelectedDisplayName = Path.GetFileName(path);
            target.ImageAnchor = bounds.IsEmpty ? Rectangle.Empty :
                PeekImageAnchor.FromHit(bounds,UiaRect.Empty,target.HitNameCellBounds,target.ShellView);
            issue = SelectionIssue.None;
            return path;
        }

        [DllImport("kernel32.dll")]
        private static extern SafeWaitHandle OpenProcess(uint access, bool inherit, int processId);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(SafeWaitHandle process, uint flags, StringBuilder path, ref int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string type, string title);
    }
}
