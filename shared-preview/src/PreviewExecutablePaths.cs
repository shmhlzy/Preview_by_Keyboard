using System;
using System.IO;
using System.Security;
using System.Security.Principal;

namespace TrackpadForceClick
{
    internal static class PreviewExecutablePaths
    {
        internal static readonly bool IsAdministrator = HasAdministratorToken();

        private static bool HasAdministratorToken()
        {
            using (var identity = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        internal static string InstalledExecutable(Environment.SpecialFolder folder, string relative, bool machineOnly)
        {
            string root = Environment.GetFolderPath(folder);
            if (string.IsNullOrEmpty(root)) return null;
            string executable = Path.Combine(root, relative);
            if (!File.Exists(executable)) return null;
            if (!machineOnly) return executable;

            // A machine installation must stay in the real Program Files tree.
            try
            {
                for (string part = executable; part != null; part = Path.GetDirectoryName(part))
                {
                    if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) return null;
                    if (string.Equals(part, root, StringComparison.OrdinalIgnoreCase)) return executable;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            return null;
        }
    }
}
