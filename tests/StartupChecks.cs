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
                try { moved.Save(true, delegate { throw new IOException("Simulated settings write failure."); }); }
                catch (IOException) { rejected = true; }
                Check(rejected && original.Read() == StartupState.Enabled, "failed settings save restores startup state");
                moved.Save(true, delegate { });
                Check(moved.Read() == StartupState.Enabled, "saving from a moved installation updates startup");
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
            return 9;
        }

        private static void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
        }
    }
}
