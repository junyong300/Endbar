using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Endbar.Mac;

/// <summary>
/// Idle detection from IOKit's HIDIdleTime, used to count active screen time the way
/// macOS does (input within the last minute = active).
/// </summary>
public sealed class MacScreenTimeService
{
    public static MacScreenTimeService I { get; } = new();

    public TimeSpan ActiveToday { get; private set; }
    public TimeSpan Idle { get; private set; }
    public bool Available { get; private set; }

    private DateTime _day = DateTime.Today;
    private DateTime _last = DateTime.MinValue;

    public void Poll()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var now = DateTime.Now;
            if (now.Date != _day)
            {
                _day = now.Date;
                ActiveToday = TimeSpan.Zero;
            }

            var idle = ReadIdle();
            if (idle is null) return;
            Available = true;
            Idle = idle.Value;

            if (_last != DateTime.MinValue)
            {
                var delta = now - _last;
                if (delta > TimeSpan.Zero && delta < TimeSpan.FromSeconds(30) && idle.Value.TotalSeconds < 60)
                    ActiveToday += delta;
            }
            _last = now;
        }
        catch { }
    }

    private static TimeSpan? ReadIdle()
    {
        var info = new ProcessStartInfo("/usr/sbin/ioreg")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        info.ArgumentList.Add("-c");
        info.ArgumentList.Add("IOHIDSystem");
        using var process = Process.Start(info);
        if (process is null) return null;
        var text = process.StandardOutput.ReadToEnd();
        if (!process.WaitForExit(2000))
        {
            try { process.Kill(); } catch { }
            return null;
        }
        return ParseIdle(text);
    }

    /// <summary>HIDIdleTime is reported in nanoseconds.</summary>
    internal static TimeSpan? ParseIdle(string ioreg)
    {
        if (string.IsNullOrWhiteSpace(ioreg)) return null;
        var match = Regex.Match(ioreg, "HIDIdleTime\"\\s*=\\s*(\\d+)");
        if (!match.Success) return null;
        if (!long.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ns)) return null;
        if (ns < 0) return null;
        var seconds = ns / 1_000_000_000.0;
        return seconds > 60 * 60 * 24 * 30 ? TimeSpan.Zero : TimeSpan.FromSeconds(seconds);
    }

    public static string Format(TimeSpan value) =>
        value.TotalHours >= 1
            ? $"{(int)value.TotalHours}h {value.Minutes:00}m"
            : value.TotalMinutes >= 1 ? $"{(int)value.TotalMinutes}m" : "<1m";
}

/// <summary>System output volume through AppleScript, so no extra helper binary is needed.</summary>
public sealed class MacVolumeService
{
    public static MacVolumeService I { get; } = new();

    public int Volume { get; private set; } = -1;
    public bool Muted { get; private set; }
    public bool Available => Volume >= 0;

    public void Poll()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var raw = Run("get volume settings");
        var state = Parse(raw);
        if (state is null) return;
        Volume = state.Value.Volume;
        Muted = state.Value.Muted;
    }

    public void Set(int volume)
    {
        if (!OperatingSystem.IsMacOS()) return;
        volume = Math.Clamp(volume, 0, 100);
        Run($"set volume output volume {volume}");
        Volume = volume;
        if (volume > 0 && Muted)
        {
            Run("set volume output muted false");
            Muted = false;
        }
    }

    public void ToggleMute()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var target = !Muted;
        Run($"set volume output muted {(target ? "true" : "false")}");
        Muted = target;
    }

    /// <summary>Parses "output volume:42, input volume:80, alert volume:100, output muted:false".</summary>
    internal static (int Volume, bool Muted)? Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var volume = Regex.Match(raw, @"output volume:(\d+)");
        if (!volume.Success) return null;
        if (!int.TryParse(volume.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level)) return null;
        var muted = Regex.Match(raw, @"output muted:(true|false)");
        return (Math.Clamp(level, 0, 100), muted.Success && muted.Groups[1].Value == "true");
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
            if (!process.WaitForExit(2000))
            {
                try { process.Kill(); } catch { }
                return "";
            }
            return output;
        }
        catch { return ""; }
    }
}
