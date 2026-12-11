using System.Diagnostics;

namespace Endbar.Mac.Island;

/// <summary>Locks the session on macOS and Linux.</summary>
public static class MacLockScreen
{
    public static void Lock()
    {
        try
        {
            if (OperatingSystem.IsMacOS())
            {
                Process.Start(new ProcessStartInfo("osascript", new[]
                {
                    "-e", "tell application \"System Events\" to keystroke \"q\" using {control down, command down}"
                }) { UseShellExecute = false, CreateNoWindow = true });
            }
            else if (OperatingSystem.IsLinux())
            {
                Process.Start(new ProcessStartInfo("loginctl", "lock-session") { UseShellExecute = false, CreateNoWindow = true });
            }
        }
        catch { }
    }
}