using System.Diagnostics;

namespace Endbar.Mac.Island;

public enum MacSnapZone { LeftHalf, RightHalf, Max, Center }

/// <summary>
/// Window snapping for the non-Windows shells. On macOS this asks System Events (Accessibility
/// permission required); on Linux it uses wmctrl when installed. Every call fails quietly.
/// </summary>
public static class MacWindowSnap
{
    public static bool Snap(MacSnapZone zone)
    {
        try
        {
            if (OperatingSystem.IsMacOS()) return SnapMac(zone);
            if (OperatingSystem.IsLinux()) return SnapLinux(zone);
        }
        catch { }
        return false;
    }

    private static bool SnapMac(MacSnapZone zone)
    {
        var (x, y, w, h) = Fractions(zone);
        string script = string.Format(System.Globalization.CultureInfo.InvariantCulture, """
tell application "Finder" to set b to bounds of window of desktop
set sw to item 3 of b
set sh to item 4 of b
tell application "System Events"
    set frontApp to first application process whose frontmost is true
    tell frontApp
        set position of front window to {{(item 1 of b) + ({0} * sw), (item 2 of b) + ({1} * sh)}}
        set size of front window to {{{2} * sw, {3} * sh}}
    end tell
end tell
""", x, y, w, h);
        return Run("osascript", new[] { "-e", script });
    }

    private static bool SnapLinux(MacSnapZone zone)
    {
        var (x, y, w, h) = Fractions(zone);
        // wmctrl takes absolute pixels; read the desktop size from xrandr's first mode.
        var size = Command("xrandr", "--current");
        int sw = 1920, sh = 1080;
        var match = System.Text.RegularExpressions.Regex.Match(size ?? "", @"current\s+(\d+)\s*x\s*(\d+)");
        if (match.Success)
        {
            sw = int.Parse(match.Groups[1].Value);
            sh = int.Parse(match.Groups[2].Value);
        }
        int px = (int)(x * sw), py = (int)(y * sh), pw = (int)(w * sw), ph = (int)(h * sh);
        return Run("wmctrl", new[] { "-r", ":ACTIVE:", "-e", $"0,{px},{py},{pw},{ph}" });
    }

    private static (double X, double Y, double W, double H) Fractions(MacSnapZone zone) => zone switch
    {
        MacSnapZone.LeftHalf => (0, 0, 0.5, 1),
        MacSnapZone.RightHalf => (0.5, 0, 0.5, 1),
        MacSnapZone.Max => (0, 0, 1, 1),
        _ => (0.16, 0.11, 0.68, 0.78)
    };

    private static bool Run(string exe, string[] args)
    {
        try
        {
            var info = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            foreach (var arg in args) info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            if (process is null) return false;
            process.WaitForExit(1500);
            return process.HasExited && process.ExitCode == 0;
        }
        catch { return false; }
    }

    private static string? Command(string exe, string args)
    {
        try
        {
            var info = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using var process = Process.Start(info);
            if (process is null) return null;
            var text = process.StandardOutput.ReadToEnd();
            process.WaitForExit(1000);
            return text;
        }
        catch { return null; }
    }
}
