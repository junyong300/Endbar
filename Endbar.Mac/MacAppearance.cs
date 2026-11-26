using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Endbar.Mac;

/// <summary>
/// Light/dark appearance through System Events. macOS asks once for permission the first
/// time Endbar changes the appearance; read-only polling works without it on most systems.
/// </summary>
public sealed class MacAppearanceService
{
    public static MacAppearanceService I { get; } = new();

    public bool IsDark { get; private set; }
    public bool Known { get; private set; }
    public string Status { get; private set; } = "";
    private bool _denied;

    public void Poll()
    {
        if (!OperatingSystem.IsMacOS() || _denied) return;
        var raw = Run("tell application \"System Events\" to tell appearance preferences to get dark mode");
        var parsed = Parse(raw);
        if (parsed is null)
        {
            if (raw.Contains("-1743", StringComparison.Ordinal) || raw.Contains("Not authorized", StringComparison.OrdinalIgnoreCase))
            {
                _denied = true;
                Status = "Allow Endbar to control System Events in System Settings › Privacy";
            }
            return;
        }
        IsDark = parsed.Value;
        Known = true;
        Status = "";
    }

    public bool Toggle()
    {
        if (!OperatingSystem.IsMacOS() || _denied) return false;
        var target = IsDark ? "false" : "true";
        var raw = Run($"tell application \"System Events\" to tell appearance preferences to set dark mode to {target}");
        if (raw.Contains("-1743", StringComparison.Ordinal) || raw.Contains("Not authorized", StringComparison.OrdinalIgnoreCase))
        {
            _denied = true;
            Status = "Allow Endbar to control System Events in System Settings › Privacy";
            return false;
        }
        IsDark = target == "true";
        Known = true;
        return true;
    }

    /// <summary>AppleScript answers "true" / "false".</summary>
    internal static bool? Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var match = Regex.Match(raw, @"\b(true|false)\b", RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return match.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private static string Run(string script)
    {
        try
        {
            var info = new ProcessStartInfo("/usr/bin/osascript")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            info.ArgumentList.Add("-e");
            info.ArgumentList.Add(script);
            using var process = Process.Start(info);
            if (process is null) return "";
            var output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(2500))
            {
                try { process.Kill(); } catch { }
                return "";
            }
            return output.Trim();
        }
        catch { return ""; }
    }
}
