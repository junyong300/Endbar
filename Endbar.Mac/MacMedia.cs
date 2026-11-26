using System.Diagnostics;

namespace Endbar.Mac;

public sealed record NowPlayingInfo(string Title, string Artist, string Album, bool Playing, string App);

/// <summary>
/// Reads what Music or Spotify is playing. macOS asks once for permission to control the
/// player; if the user declines, Endbar simply shows nothing instead of failing.
/// </summary>
public sealed class MacMediaService
{
    public static MacMediaService I { get; } = new();

    public NowPlayingInfo? Current { get; private set; }
    public string Status { get; private set; } = "Nothing playing";
    private bool _denied;

    private const string Separator = "|||";

    private const string MusicScript =
        "tell application \"Music\"\n" +
        "if player state is stopped then return \"\"\n" +
        "return (name of current track) & \"" + Separator + "\" & (artist of current track) & \"" + Separator + "\" & " +
        "(album of current track) & \"" + Separator + "\" & \"playing\"\n" +
        "end tell";

    private const string SpotifyScript =
        "tell application \"Spotify\"\n" +
        "if player state is stopped then return \"\"\n" +
        "return (name of current track) & \"" + Separator + "\" & (artist of current track) & \"" + Separator + "\" & " +
        "(album of current track) & \"" + Separator + "\" & \"playing\"\n" +
        "end tell";

    public void Poll()
    {
        if (!OperatingSystem.IsMacOS() || _denied) return;
        try
        {
            string? app = null;
            string? script = null;
            if (Running("Music"))
            {
                app = "Music";
                script = MusicScript;
            }
            else if (Running("Spotify"))
            {
                app = "Spotify";
                script = SpotifyScript;
            }

            if (app is null || script is null)
            {
                Current = null;
                Status = "Nothing playing";
                return;
            }

            var raw = Run("/usr/bin/osascript", "-e", script);
            if (raw.StartsWith("execution error", StringComparison.OrdinalIgnoreCase) ||
                raw.Contains("Not authorized", StringComparison.OrdinalIgnoreCase) ||
                raw.Contains("(-1743)", StringComparison.Ordinal))
            {
                // Automation permission was declined: stop asking on every tick.
                _denied = true;
                Status = "Allow Endbar to control Music in System Settings › Privacy";
                return;
            }

            Current = Parse(raw, app);
            Status = Current is null ? "Nothing playing" : app + " · playing";
        }
        catch
        {
            Current = null;
        }
    }

    internal static NowPlayingInfo? Parse(string raw, string app)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var parts = raw.Trim().Split(Separator);
        if (parts.Length < 4) return null;
        var title = parts[0].Trim();
        if (title.Length == 0) return null;
        return new NowPlayingInfo(title, parts[1].Trim(), parts[2].Trim(),
            parts[3].Trim().Equals("playing", StringComparison.OrdinalIgnoreCase), app);
    }

    private static bool Running(string process)
    {
        try
        {
            var info = new ProcessStartInfo("/usr/bin/pgrep") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            info.ArgumentList.Add("-x");
            info.ArgumentList.Add(process);
            using var p = Process.Start(info);
            return p is not null && p.WaitForExit(800) && p.ExitCode == 0;
        }
        catch { return false; }
    }

    private static string Run(string file, params string[] args)
    {
        try
        {
            var info = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var arg in args) info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            if (process is null) return "";
            var output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(3000))
            {
                try { process.Kill(); } catch { }
                return "";
            }
            return output;
        }
        catch { return ""; }
    }
}
