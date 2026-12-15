using System;
using System.IO;
using Microsoft.Win32;

namespace KeyboardPeek
{
    internal enum StartupState { Disabled, Enabled, OtherPath }

    internal sealed class StartupRegistration
    {
        internal const string TrayArgument = "--tray";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "KeyboardPeek";
        private const int MaximumCommandLength = 260;
        private readonly string key, command, executable;

        internal bool ShowCleanup(System.Windows.Forms.IWin32Window owner)
        {
            return StartupCleanup.Show(owner, executable, key);
        }

        internal StartupRegistration(string executable, string key = RunKey)
        {
            this.key = key;
            this.executable = executable;
            command = TrackpadForceClick.Preview.QuoteItemPath(Path.GetFullPath(executable)) + " " + TrayArgument;
        }

        internal StartupState Read()
        {
            var value = ReadValue();
            if (value == null) return StartupState.Disabled;
            return IsCurrent(value) ? StartupState.Enabled : StartupState.OtherPath;
        }

        internal void Save(bool enabled, Action saveSettings)
        {
            var before = ReadValue();
            if (before != null && !IsCurrent(before))
                throw new IOException("同名启动项不属于当前便携包，已保留。请按 README.md 手动核对。");
            if (enabled && command.Length > MaximumCommandLength)
                throw new IOException("程序路径过长，请移至较短的路径后再启用登录启动。");

            if (enabled ? IsCurrent(before) : before == null)
            {
                saveSettings();
                return;
            }

            WriteValue(enabled ? new RunValue(command, RegistryValueKind.String) : null);
            try { saveSettings(); }
            catch (Exception failure)
            {
                try
                {
                    var current = ReadValue();
                    if (enabled ? IsCurrent(current) : current == null) WriteValue(before);
                }
                catch (Exception rollback)
                {
                    throw new IOException("设置保存失败，且无法还原登录启动项。", new AggregateException(failure, rollback));
                }
                throw;
            }
        }

        private bool IsCurrent(RunValue value)
        {
            string text = value == null ? null : value.Data as string;
            return text != null && value.Kind == RegistryValueKind.String &&
                text.EndsWith(" " + TrayArgument, StringComparison.Ordinal) &&
                string.Equals(text, command, StringComparison.OrdinalIgnoreCase);
        }

        private RunValue ReadValue()
        {
            using (var run = Registry.CurrentUser.OpenSubKey(key, false))
            {
                if (run == null) return null;
                object data = run.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (data != null) return new RunValue(data, run.GetValueKind(ValueName));
                if (Array.Exists(run.GetValueNames(), name => string.Equals(name, ValueName, StringComparison.OrdinalIgnoreCase)))
                    throw new IOException("无法读取现有的登录启动项。");
                return null;
            }
        }

        private void WriteValue(RunValue value)
        {
            using (var run = value == null ? Registry.CurrentUser.OpenSubKey(key, true) : Registry.CurrentUser.CreateSubKey(key))
            {
                if (value == null)
                {
                    if (run != null) run.DeleteValue(ValueName, false);
                    return;
                }
                if (run == null) throw new IOException("无法打开当前用户的登录启动项。");
                run.SetValue(ValueName, value.Data, value.Kind);
            }
        }

        private sealed class RunValue
        {
            internal readonly object Data;
            internal readonly RegistryValueKind Kind;

            internal RunValue(object data, RegistryValueKind kind)
            {
                Data = data;
                Kind = kind;
            }
        }
    }
}
