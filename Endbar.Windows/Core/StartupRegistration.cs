using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Endbar.Core;

/// <summary>
/// Keeps Endbar in the per-user Run key so it starts with Windows. No administrator rights
/// are needed and the entry disappears when the option is switched off.
/// </summary>
public static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Endbar";

    /// <summary>Executable to launch: the installed app, otherwise the running one.</summary>
    private static string ExecutablePath
    {
        get
        {
            var installed = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Endbar", "endbar.exe");
            if (File.Exists(installed)) return installed;
            var running = Environment.ProcessPath;
            return string.IsNullOrEmpty(running) ? installed : running;
        }
    }

    public static bool IsEnabled()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string value && value.Length > 0;
        }
        catch { return false; }
    }

    public static bool Set(bool enabled)
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            if (key is null) return false;
            if (enabled)
            {
                var path = ExecutablePath;
                if (!File.Exists(path)) return false;
                key.SetValue(ValueName, "\"" + path + "\"");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch { return false; }
    }

    /// <summary>The command Windows will run at login, or null when disabled.</summary>
    public static string? RegisteredCommand()
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) as string;
        }
        catch { return null; }
    }

    /// <summary>Starts the installed build so the user sees the app the next launch will use.</summary>
    public static void Relaunch()
    {
        try
        {
            var path = ExecutablePath;
            if (!File.Exists(path)) return;
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch { }
    }
}

