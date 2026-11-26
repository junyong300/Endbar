using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Endbar.Mac;

/// <summary>
/// macOS system readings. Values come from the same sources Activity Monitor uses
/// (host_statistics for CPU, vm_stat for memory, pmset for the battery, netstat for traffic).
/// Every parser is a pure function so it can be tested with captured output.
/// </summary>
public sealed class MacSystemService
{
    public static MacSystemService I { get; } = new();

    // ---- CPU -------------------------------------------------------------

    private const int HostCpuLoadInfo = 3;
    private ulong _prevUser, _prevSystem, _prevIdle, _prevNice;
    private bool _cpuPrimed;

    public double CpuPercent { get; private set; }
    public double Load1 { get; private set; }

    // ---- RAM -------------------------------------------------------------

    public double RamUsedGb { get; private set; }
    public double RamTotalGb { get; private set; }
    public double RamPercent => RamTotalGb <= 0 ? 0 : Math.Clamp(RamUsedGb / RamTotalGb * 100, 0, 100);
    private double _ramTotalBytes;

    // ---- battery ---------------------------------------------------------

    public int BatteryPercent { get; private set; } = -1;
    public bool BatteryCharging { get; private set; }
    public bool BatteryOnAc { get; private set; }
    public string BatteryTime { get; private set; } = "";

    // ---- network ---------------------------------------------------------

    private long _prevRx = -1, _prevTx = -1;
    private DateTime _prevNetAt = DateTime.MinValue;
    public double DownKbps { get; private set; }
    public double UpKbps { get; private set; }

    public void Poll()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            PollCpu();
            PollLoad();
        }
        catch { }
    }

    public void PollMemory()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            if (_ramTotalBytes <= 0)
            {
                var size = Run("/usr/sbin/sysctl", "-n hw.memsize").Trim();
                if (long.TryParse(size, out var bytes)) _ramTotalBytes = bytes;
                RamTotalGb = _ramTotalBytes / 1073741824.0;
            }
            var vm = Run("/usr/bin/vm_stat", "");
            var used = ParseVmStatUsedBytes(vm, _ramTotalBytes);
            if (used > 0) RamUsedGb = used / 1073741824.0;
        }
        catch { }
    }

    public void PollBattery()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var text = Run("/usr/bin/pmset", "-g batt");
            var state = ParsePmset(text);
            if (state is null) return;
            BatteryPercent = state.Percent;
            BatteryCharging = state.Charging;
            BatteryOnAc = state.OnAc;
            BatteryTime = state.TimeLeft;
        }
        catch { }
    }

    public void PollNetwork()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var text = Run("/usr/sbin/netstat", "-ib");
            if (!TryParseNetstat(text, out var rx, out var tx)) return;
            var now = DateTime.UtcNow;
            if (_prevRx >= 0 && _prevNetAt != DateTime.MinValue)
            {
                var seconds = (now - _prevNetAt).TotalSeconds;
                if (seconds > 0.2)
                {
                    DownKbps = Math.Max(0, (rx - _prevRx) / seconds / 1024.0);
                    UpKbps = Math.Max(0, (tx - _prevTx) / seconds / 1024.0);
                }
            }
            _prevRx = rx;
            _prevTx = tx;
            _prevNetAt = now;
        }
        catch { }
    }

    // ---- CPU -------------------------------------------------------------

    private void PollCpu()
    {
        const int size = 4 * sizeof(uint);
        var info = Marshal.AllocHGlobal(size);
        try
        {
            var count = 4;
            if (host_statistics(mach_host_self(), HostCpuLoadInfo, info, ref count) != 0) return;

            var user = (uint)Marshal.ReadInt32(info, 0);
            var system = (uint)Marshal.ReadInt32(info, 4);
            var idle = (uint)Marshal.ReadInt32(info, 8);
            var nice = (uint)Marshal.ReadInt32(info, 12);

            if (_cpuPrimed)
            {
                var dUser = (ulong)user - _prevUser;
                var dSystem = (ulong)system - _prevSystem;
                var dIdle = (ulong)idle - _prevIdle;
                var dNice = (ulong)nice - _prevNice;
                var total = dUser + dSystem + dIdle + dNice;
                if (total > 0) CpuPercent = Math.Clamp((dUser + dSystem + dNice) * 100.0 / total, 0, 100);
            }

            _prevUser = user;
            _prevSystem = system;
            _prevIdle = idle;
            _prevNice = nice;
            _cpuPrimed = true;
        }
        finally
        {
            Marshal.FreeHGlobal(info);
        }
    }

    private void PollLoad()
    {
        var raw = Run("/usr/sbin/sysctl", "-n vm.loadavg").Trim();
        // "{ 1.72 2.10 2.35 }"
        var parts = raw.Trim('{', '}', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 0 && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var load))
            Load1 = load;
    }

    // ---- parsers (pure, unit-testable) ------------------------------------

    internal sealed record BatteryState(int Percent, bool Charging, bool OnAc, string TimeLeft);

    internal static BatteryState? ParsePmset(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var percentMatch = Regex.Match(text, @"(\d{1,3})%");
        if (!percentMatch.Success) return null;
        var percent = int.Parse(percentMatch.Groups[1].Value, CultureInfo.InvariantCulture);

        var onAc = text.Contains("'AC Power'", StringComparison.OrdinalIgnoreCase);
        var charging = text.Contains("; charging;", StringComparison.OrdinalIgnoreCase);
        var charged = text.Contains("; charged;", StringComparison.OrdinalIgnoreCase);
        var time = Regex.Match(text, @"(\d+:\d{2}) remaining");
        string left;
        if (charging && !charged)
            left = time.Success ? time.Groups[1].Value + " to full" : "charging";
        else if (time.Success) left = time.Groups[1].Value + " left";
        else if (onAc) left = "on power";
        else left = "";

        return new BatteryState(percent, charging, onAc, left);
    }

    /// <summary>Used bytes from `vm_stat`, i.e. total minus free and reclaimable pages.</summary>
    internal static double ParseVmStatUsedBytes(string text, double totalBytes)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        var pageSizeMatch = Regex.Match(text, @"page size of (\d+) bytes");
        double pageSize = pageSizeMatch.Success ? double.Parse(pageSizeMatch.Groups[1].Value, CultureInfo.InvariantCulture) : 4096;

        double Pages(string label)
        {
            var match = Regex.Match(text, label + @":\s+(\d+)\.");
            return match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        }

        var free = Pages("Pages free");
        var inactive = Pages("Pages inactive");
        var speculative = Pages("Pages speculative");
        var reclaimable = (free + inactive + speculative) * pageSize;
        if (reclaimable <= 0 || totalBytes <= 0) return 0;
        var used = totalBytes - reclaimable;
        return used > 0 ? used : 0;
    }

    /// <summary>Totals received/sent bytes across physical interfaces from `netstat -ib`.</summary>
    internal static bool TryParseNetstat(string text, out long received, out long sent)
    {
        received = 0;
        sent = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in text.Split('\n').Skip(1))
        {
            var cols = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (cols.Length < 10) continue;
            var name = cols[0];
            // Skip loopback, tunnels and bridges so the numbers reflect real traffic.
            if (name.StartsWith("lo", StringComparison.Ordinal) || name.StartsWith("gif", StringComparison.Ordinal) ||
                name.StartsWith("stf", StringComparison.Ordinal) || name.StartsWith("utun", StringComparison.Ordinal) ||
                name.StartsWith("bridge", StringComparison.Ordinal) || name.StartsWith("awdl", StringComparison.Ordinal) ||
                name.StartsWith("llw", StringComparison.Ordinal)) continue;
            // netstat -ib columns: Name Mtu Network Address Ipkts Ierrs Ibytes Opkts Oerrs Obytes Coll
            if (!long.TryParse(cols[6], out var inBytes)) continue;
            if (!long.TryParse(cols[9], out var outBytes)) continue;
            if (inBytes <= 0 && outBytes <= 0) continue;
            if (!seen.Add(name)) continue;
            received += inBytes;
            sent += outBytes;
        }
        return received > 0 || sent > 0;
    }

    // ---- process helpers --------------------------------------------------

    private static string Run(string file, string args)
    {
        var info = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        if (args.Length > 0)
        {
            foreach (var arg in args.Split(' ', StringSplitOptions.RemoveEmptyEntries)) info.ArgumentList.Add(arg);
        }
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

    [DllImport("libSystem.B.dylib")]
    private static extern IntPtr mach_host_self();

    [DllImport("libSystem.B.dylib")]
    private static extern int host_statistics(IntPtr host, int flavor, IntPtr info, ref int count);
}
