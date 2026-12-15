using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KeyboardPeek
{
    internal sealed class StartupFixture : IDisposable
    {
        internal readonly string Key = @"Software\KeyboardPeek.Test." + Guid.NewGuid().ToString("N");
        internal readonly StartupRegistration Registration;

        internal StartupFixture()
        {
            Registration = new StartupRegistration(Application.ExecutablePath, Key);
        }

        public void Dispose() { Registry.CurrentUser.DeleteSubKey(Key, false); }
    }

    internal static class StartupChecks
    {
        internal static int Run(string executable)
        {
            using (var test = new StartupFixture())
            {
                string firstPath = Path.Combine(Path.GetTempPath(), "Keyboard Peek Before", "KeyboardPeek.exe");
                string newPath = Path.Combine(Path.GetTempPath(), "Keyboard Peek After", "KeyboardPeek.exe");
                var original = new StartupRegistration(firstPath, test.Key);
                var moved = new StartupRegistration(newPath, test.Key);
                Check(original.Read() == StartupState.Disabled, "startup defaults to disabled");
                original.Save(false, delegate { });
                using (var run = Registry.CurrentUser.OpenSubKey(test.Key, false))
                    Check(run == null, "saving default settings doesn't create a startup key");
                original.Save(true, delegate { });
                using (var run = Registry.CurrentUser.OpenSubKey(test.Key, true))
                {
                    Check((string)run.GetValue("KeyboardPeek") == "\"" + Path.GetFullPath(firstPath) + "\" --tray",
                        "startup records a quoted executable and tray argument");
                    Check(run.GetValueKind("KeyboardPeek") == RegistryValueKind.String, "startup uses REG_SZ");
                    run.SetValue("AnotherProgram", "leave this entry unchanged");
                }
                Check(original.Read() == StartupState.Enabled && moved.Read() == StartupState.OtherPath,
                    "a moved installation reports a stale login path");
                bool rejected = false;
                try { moved.Save(true, delegate { }); } catch (IOException) { rejected = true; }
                Check(rejected && original.Read() == StartupState.Enabled, "moved program cannot replace the existing command");
                rejected = false;
                try { original.Save(false, delegate { throw new IOException("Simulated settings write failure."); }); }
                catch (IOException) { rejected = true; }
                Check(rejected && original.Read() == StartupState.Enabled, "failed settings save restores startup state");
                string stateKey = test.Key + ".State";
                try
                {
                    using (var approved = Registry.CurrentUser.CreateSubKey(stateKey))
                    {
                        approved.SetValue("KeyboardPeek", new byte[] { 2, 0, 0, 0 }, RegistryValueKind.Binary);
                        approved.SetValue("Neighbor", "keep");
                    }
                    bool rejectedForeign = false;
                    try { StartupCleanup.Remove(newPath, test.Key, message => true); }
                    catch (IOException) { rejectedForeign = true; }
                    Check(rejectedForeign && original.Read() == StartupState.Enabled, "preserve another package");
                    Check(!StartupCleanup.Remove(firstPath, test.Key, message => false) && original.Read() == StartupState.Enabled, "cancel before changes");
                    bool changed = false;
                    try
                    {
                        StartupCleanup.Remove(firstPath, test.Key, delegate(string message) {
                            using (var approved = Registry.CurrentUser.OpenSubKey(stateKey, true))
                                approved.SetValue("KeyboardPeek", new byte[] { 3, 0, 0, 0 }, RegistryValueKind.Binary);
                            return true;
                        });
                    }
                    catch (IOException) { changed = true; }
                    Check(changed && original.Read() == StartupState.Enabled, "recheck the approved state");
                    Check(StartupCleanup.Remove(firstPath, test.Key, message => message.Contains(firstPath)), "remove matching package");
                    using (var approved = Registry.CurrentUser.OpenSubKey(stateKey, true))
                    {
                        Check(approved.GetValue("KeyboardPeek") == null &&
                            (string)approved.GetValue("Neighbor") == "keep", "only matching state removed");
                        approved.SetValue("KeyboardPeek", new byte[] { 2, 0, 0, 0 }, RegistryValueKind.Binary);
                        Check(!StartupCleanup.Remove(firstPath, test.Key, message => true) &&
                            approved.GetValue("KeyboardPeek") != null, "orphan status stays");
                    }
                }
                finally { Registry.CurrentUser.DeleteSubKey(stateKey, false); }
                moved.Save(true, delegate { });
                Check(moved.Read() == StartupState.Enabled, "can enable new path after removal");
                moved.Save(false, delegate { });
                using (var run = Registry.CurrentUser.OpenSubKey(test.Key, false))
                    Check(moved.Read() == StartupState.Disabled && run.GetValue("AnotherProgram") != null,
                        "disabling startup only removes the app's own value");
            }

            // When login has already started the tray, a second --tray instance must exit silently.
            using (var instance = new Mutex(false, @"Local\KeyboardPeek"))
            using (var child = Process.Start(new ProcessStartInfo(Path.GetFullPath(executable), StartupRegistration.TrayArgument)
                { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden }))
            {
                try { Check(child.WaitForExit(4500) && child.ExitCode == 0, "a duplicate startup invocation exits quietly"); }
                finally
                {
                    if (!child.HasExited)
                    {
                        child.Kill();
                        child.WaitForExit(3000);
                    }
                }
            }
            Console.WriteLine("Verified login registration, path updates, rollback, and a quiet duplicate tray launch.");
            return 16;
        }

        private static void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
        }
    }
}
