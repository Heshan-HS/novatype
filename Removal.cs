using System;
using System.Diagnostics;
using System.IO;

namespace NovaTypeInstaller
{
    /// <summary>
    /// Takes NovaType's own files out of the install folder. Anything else in the folder belongs to the user and stays.
    /// </summary>
    public static class Removal
    {
        public const string App = "NovaType.exe", Icon = "novatype.ico", Uninstaller = "Uninstall-NovaType.exe";

        /// <summary>Deletes the program and its icon. Returns true when the folder also holds files that are not NovaType's.</summary>
        public static bool DeleteFiles(string dir)
        {
            if (!Directory.Exists(dir)) return false;
            foreach (string name in new[] { App, Icon })
            {
                string file = Path.Combine(dir, name);
                if (!File.Exists(file)) continue;
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
            }
            foreach (string entry in Directory.GetFileSystemEntries(dir))
                if (!string.Equals(Path.GetFileName(entry), Uninstaller, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// A running program cannot delete itself, so a hidden command does it after this one closes. It tries for
        /// about 15 seconds. Its rmdir has no /s, so Windows refuses to remove the folder unless it is empty.
        /// </summary>
        public static Process DeleteUninstallerAfterExit(string dir)
        {
            if (!Directory.Exists(dir)) return null;
            var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                "/d /c (for /l %i in (1,1,15) do @if exist \"%NT_FILE%\" (ping -n 2 127.0.0.1 >nul & del /f /q \"%NT_FILE%\" 2>nul)) & rmdir \"%NT_DIR%\" 2>nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetTempPath() // a folder in use as the working folder cannot be removed
            };
            // Passed as variables so that a % or & in a folder name is not read as part of the command
            info.EnvironmentVariables["NT_FILE"] = Path.Combine(dir, Uninstaller);
            info.EnvironmentVariables["NT_DIR"] = dir;
            return Process.Start(info);
        }
    }
}
