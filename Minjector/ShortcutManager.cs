using System;
using System.IO;

namespace Minjector
{
    public static class ShortcutManager
    {
        public static void CreateShortcut(string shortcutName, string arguments, string description)
        {
            string exePath = Environment.ProcessPath!;

            string desktop = Environment.GetFolderPath(
                Environment.SpecialFolder.DesktopDirectory
            );

            string shortcutPath = Path.Combine(
                desktop,
                shortcutName + ".lnk"
            );

            Type shellType = Type.GetTypeFromProgID("WScript.Shell")!;

            dynamic shell = Activator.CreateInstance(shellType)!;

            dynamic shortcut = shell.CreateShortcut(shortcutPath);

            shortcut.TargetPath = exePath;
            shortcut.Arguments = arguments;
            shortcut.WorkingDirectory = Path.GetDirectoryName(exePath);
            shortcut.Description = description;
            shortcut.Save();
        }
    }
}