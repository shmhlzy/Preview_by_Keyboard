using System;
using System.Collections.Generic;
using System.IO;
using TrackpadForceClick;

namespace KeyboardPeek
{
    internal static partial class Checks
    {
        private static void CheckPreviewToolPolicy()
        {
            var folders = new List<Environment.SpecialFolder>();
            bool custom = false;
            var elevated = Preview.PeekPath(true, (folder, path) =>
            {
                folders.Add(folder);
                return null;
            }, () => { custom = true; return "other-peek"; });
            Check(elevated == null && !custom && folders.Count == 2 &&
                folders.TrueForAll(folder => folder == Environment.SpecialFolder.ProgramFiles),
                "elevated Peek searches only machine installations");
            var normal = Preview.PeekPath(false, (folder, path) =>
                folder == Environment.SpecialFolder.LocalApplicationData ? "user-peek" : null, () => null);
            Check(normal == "user-peek", "normal Peek keeps per-user discovery");

            string archiveTool = LocalPreviewSevenZip.SevenZipPath(true,
                () => { throw new InvalidOperationException("elevated portable archive tool lookup"); },
                folder => { throw new InvalidOperationException("elevated external archive tool lookup"); });
            Check(archiveTool == null, "elevated archive listings fall back to the system tool");
            Check(LocalPreviewSevenZip.SevenZipPath(false, () => "bundled-archive-tool", folder => null)
                == "bundled-archive-tool", "normal archive listings keep the bundled tool");

            Check(LocalPreviewDwg.WorkerFailure(true, new UnauthorizedAccessException()) == LocalPreviewIssue.NetworkUnreadable,
                "a denied remote DWG read is reported as unreadable");
            Check(LocalPreviewDwg.WorkerFailure(true, new InvalidDataException()) == LocalPreviewIssue.DwgRenderFailed,
                "a malformed remote drawing remains a render failure");
        }
    }
}
