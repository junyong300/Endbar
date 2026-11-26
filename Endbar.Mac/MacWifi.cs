using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Endbar.Mac;

/// <summary>
/// Wi-Fi power and network state through <c>networksetup</c>. The interface is discovered
/// from the hardware-port list instead of assuming <c>en0</c>, which is wrong on Macs that
/// use Ethernet or Thunderbolt bridges.
/// </summary>
public sealed class MacWifiService
{
    public static MacWifiService I { get; } = new();

    public string Device { get; private set; } = "";
    public bool Powered { get; private set; }
    public string Network { get; private set; } = "";
    public bool Known { get; private set; }

    public void Poll()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            if (Device.Length == 0)
            {
                Device = FindDevice(Run("/usr/sbin/networksetup", "-listallhardwareports")) ?? "";
                if (Device.Length == 0) return;
            }

            var power = Run("/usr/sbin/networksetup", "-getairportpower", Device);
            var powered = ParsePower(power);
            if (powered is null) return;
            Powered = powered.Value;
            Known = true;

            Network = Powered
                ? ParseNetwork(Run("/usr/sbin/networksetup", "-getairportnetwork", Device)) ?? ""
                : "";
        }
        catch { }
    }

    public void Toggle()
    {
        if (Device.Length == 0) Poll();
        if (Device.Length == 0) return;
        var target = Powered ? "off" : "on";
        Run("/usr/sbin/networksetup", "-setairportpower", Device, target);
        Powered = target == "on";
        if (!Powered) Network = "";
    }

    /// <summary>Finds the Wi-Fi device name in `networksetup -listallhardwareports` output.</summary>
    internal static string? FindDevice(string listing)
    {
        if (string.IsNullOrWhiteSpace(listing)) return null;
        var blocks = listing.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var block in blocks)
        {
            if (!block.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase) &&
                !block.Contains("AirPort", StringComparison.OrdinalIgnoreCase)) continue;
            var device = Regex.Match(block, @"Device:\s*(\S+)");
            if (device.Success) return device.Groups[1].Value;
        }
        return null;
    }

    /// <summary>Parses "Wi-Fi Power (en0): On".</summary>
    internal static bool? ParsePower(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var match = Regex.Match(raw, @":\s*(On|Off)\b", RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return match.Groups[1].Value.Equals("On", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Parses "Current Wi-Fi Network: Office-5G" and the not-associated variants.</summary>
    internal static string? ParseNetwork(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var match = Regex.Match(raw, @"Current Wi-Fi Network:\s*(.+)");
        if (match.Success) return match.Groups[1].Value.Trim();
        return null;
    }

    private static string Run(params string[] args)
    {
        try
        {
            var info = new ProcessStartInfo(args[0])
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            for (var i = 1; i < args.Length; i++) info.ArgumentList.Add(args[i]);
            using var process = Process.Start(info);
            if (process is null) return "";
            var output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(2500))
            {
                try { process.Kill(); } catch { }
                return "";
            }
            return output;
        }
        catch { return ""; }
    }
}
