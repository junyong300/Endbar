using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Endbar.Mac;

public sealed record ProcessLoad(string Command, double Cpu, double MemoryMb);

/// <summary>
/// Deeper system readings: disk usage, heavy processes, thermal throttling, Trash, Downloads and
/// the screenshot/wallpaper actions. Parsers are static so they can be tested with captured output.
/// </summary>
public sealed class MacSystemDeepService
{
    public static MacSystemDeepService I { get; } = new();

    public double DiskUsedGb { get; private set; }
    public double DiskTotalGb { get; private set; }
    public double DiskPercent => DiskTotalGb <= 0 ? 0 : Math.Clamp(DiskUsedGb / DiskTotalGb * 100, 0, 100);

    public IReadOnlyList<ProcessLoad> TopCpu { get; private set; } = Array.Empty<ProcessLoad>();
    public IReadOnlyList<ProcessLoad> TopMemory { get; private set; } = Array.Empty<ProcessLoad>();

    public int ThermalLimit { get; private set; } = -1;

    public int TrashItems { get; private set; }
    public double TrashMb { get; private set; }
    public int DownloadCount { get; private set; }

    public void PollDisk()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var parsed = ParseDf(Run("/bin/df", "-k", "/"));
            if (parsed is null) return;
            DiskUsedGb = parsed.Value.Used / 1024.0 / 1024.0;
            DiskTotalGb = parsed.Value.Total / 1024.0 / 1024.0;
        }
        catch { }
    }

    public void PollProcesses()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            TopCpu = ParsePs(Run("/bin/ps", "-Ao", "pcpu=,rss=,comm="), byCpu: true).Take(5).ToArray();
            TopMemory = ParsePs(Run("/bin/ps", "-Ao", "pcpu=,rss=,comm="), byCpu: false).Take(5).ToArray();
        }
        catch { }
    }

    public void PollThermal()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var limit = ParseThermal(Run("/usr/bin/pmset", "-g", "therm"));
            if (limit is not null) ThermalLimit = limit.Value;
        }
        catch { }
    }

    public void PollFolders()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var trash = Path.Combine(home, ".Trash");
            if (Directory.Exists(trash))
            {
                var items = Directory.EnumerateFileSystemEntries(trash).ToList();
                TrashItems = items.Count;
                double bytes = 0;
                foreach (var item in items) bytes += SizeOf(item);
                TrashMb = bytes / 1024.0 / 1024.0;
            }
            var downloads = Path.Combine(home, "Downloads");
            DownloadCount = Directory.Exists(downloads)
                ? Directory.EnumerateFileSystemEntries(downloads).Count()
                : 0;
        }
        catch { }
    }

    // ---- actions ---------------------------------------------------------

    public static string Screenshot()
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
            var path = Path.Combine(folder, "Endbar " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png");
            var info = new ProcessStartInfo("/usr/sbin/screencapture")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            info.ArgumentList.Add("-x");
            info.ArgumentList.Add(path);
            using var process = Process.Start(info);
            process?.WaitForExit(5000);
            return File.Exists(path) ? path : "";
        }
        catch { return ""; }
    }

    /// <summary>Sets every desktop's wallpaper through System Events (asks for permission once).</summary>
    public static bool SetWallpaper(string path)
    {
        if (!File.Exists(path)) return false;
        var script = $"tell application \"System Events\" to set picture of every desktop to POSIX file \"{path}\"";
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
        if (process is null) return false;
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit(3000);
        return process.ExitCode == 0 && !error.Contains("-1743", StringComparison.Ordinal);
    }

    // ---- parsers (pure) --------------------------------------------------

    internal static (long Used, long Total)? ParseDf(string text)
    {
        // Filesystem 1024-blocks Used Available Capacity iused ifree %iused Mounted
        foreach (var line in text.Split('\n').Skip(1))
        {
            var cols = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (cols.Length < 4) continue;
            if (!long.TryParse(cols[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var total)) continue;
            if (!long.TryParse(cols[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var used)) continue;
            if (total <= 0) continue;
            return (used, total);
        }
        return null;
    }

    internal static IReadOnlyList<ProcessLoad> ParsePs(string text, bool byCpu)
    {
        var list = new List<ProcessLoad>();
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.TrimStart();
            if (trimmed.Length == 0) continue;
            var parts = trimmed.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3) continue;
            if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var cpu)) continue;
            if (!double.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rss)) continue;
            var command = parts[2];
            var name = Path.GetFileName(command);
            if (name.Length == 0) continue;
            list.Add(new ProcessLoad(name, cpu, rss / 1024.0));
        }
        return list
            .OrderByDescending(p => byCpu ? p.Cpu : p.MemoryMb)
            .ToList();
    }

    /// <summary>CPU_Scheduler_Limit is 100 when the machine is not throttled.</summary>
    internal static int? ParseThermal(string text)
    {
        var match = Regex.Match(text, @"CPU_Scheduler_Limit\s*=\s*(\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var limit)) return Math.Clamp(limit, 0, 100);
        var speed = Regex.Match(text, @"CPU_Speed_Limit\s*=\s*(\d+)");
        if (speed.Success && int.TryParse(speed.Groups[1].Value, out var value)) return Math.Clamp(value, 0, 100);
        return null;
    }

    private static double SizeOf(string path)
    {
        try
        {
            if (File.Exists(path)) return new FileInfo(path).Length;
            if (!Directory.Exists(path)) return 0;
            double total = 0;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try { total += new FileInfo(file).Length; } catch { }
            }
            return total;
        }
        catch { return 0; }
    }

    private static string Run(string file, params string[] args)
    {
        try
        {
            var info = new ProcessStartInfo(file)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var arg in args) info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            if (process is null) return "";
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(4000);
            return output;
        }
        catch { return ""; }
    }
}
