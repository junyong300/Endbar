using System.Diagnostics;
using System.IO;

namespace Endbar.Mac;

public sealed record MacAppsEntry(string Name, string Path, string IconPath);

/// <summary>
/// Applications the dock can launch. Icons are extracted once from each bundle's .icns with
/// <c>sips</c> and cached, so the dock never waits on icon work twice.
/// </summary>
public sealed class MacAppsService
{
    public static MacAppsService I { get; } = new();

    private readonly List<MacAppsEntry> _apps = new();
    private DateTime _scanned = DateTime.MinValue;
    private bool _scanning;

    public IReadOnlyList<MacAppsEntry> Apps => _apps;
    public bool Ready => _apps.Count > 0;

    /// <summary>Names of apps that currently have a process, for the running dot.</summary>
    public HashSet<string> Running { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    private static string CacheDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Library", "Caches", "Endbar", "icons");

    public void Refresh(bool force = false)
    {
        if (_scanning) return;
        if (!force && (DateTime.UtcNow - _scanned).TotalMinutes < 10) return;
        _scanned = DateTime.UtcNow;
        _scanning = true;
        _ = Task.Run(() =>
        {
            try
            {
                var found = new List<MacAppsEntry>();
                foreach (var root in new[]
                         {
                             "/Applications",
                             "/Applications/Utilities",
                             "/System/Applications",
                             "/System/Applications/Utilities",
                             Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications")
                         })
                {
                    if (!Directory.Exists(root)) continue;
                    foreach (var bundle in Directory.EnumerateDirectories(root, "*.app"))
                    {
                        var name = Path.GetFileNameWithoutExtension(bundle);
                        if (name.StartsWith('.')) continue;
                        found.Add(new MacAppsEntry(name, bundle, IconFor(bundle, name)));
                    }
                }

                var unique = found
                    .GroupBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                _apps.Clear();
                _apps.AddRange(unique);
            }
            catch { }
            finally { _scanning = false; }
        });
    }

    /// <summary>Converts the bundle's icon to a cached PNG; macOS does not load .icns in Avalonia.</summary>
    private static string IconFor(string bundle, string name)
    {
        try
        {
            Directory.CreateDirectory(CacheDir);
            var cached = Path.Combine(CacheDir, Safe(name) + ".png");
            if (File.Exists(cached) && File.GetLastWriteTimeUtc(cached) > Directory.GetLastWriteTimeUtc(bundle))
                return cached;

            var icns = FindIcns(bundle);
            if (icns is null) return "";
            Sips(icns, cached);
            return File.Exists(cached) ? cached : "";
        }
        catch { return ""; }
    }

    private static string? FindIcns(string bundle)
    {
        var resources = Path.Combine(bundle, "Contents", "Resources");
        if (!Directory.Exists(resources)) return null;
        var lines = Run("/usr/libexec/PlistBuddy", "-c", "Print :CFBundleIconFile",
            Path.Combine(bundle, "Contents", "Info.plist"));
        var declared = lines.Trim();
        if (declared.Length > 0)
        {
            var candidate = Path.Combine(resources, Path.HasExtension(declared) ? declared : declared + ".icns");
            if (File.Exists(candidate)) return candidate;
        }
        return Directory.EnumerateFiles(resources, "*.icns").FirstOrDefault();
    }

    private static void Sips(string icns, string target)
    {
        try
        {
            var info = new ProcessStartInfo("/usr/bin/sips")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var arg in new[] { "-s", "format", "png", "-Z", "64", icns, "--out", target }) info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            process?.WaitForExit(4000);
        }
        catch { }
    }

    public void PollRunning() => Running = RunningApps();

    public static void Launch(MacAppsEntry app)
    {
        try
        {
            var info = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false, CreateNoWindow = true };
            info.ArgumentList.Add("-a");
            info.ArgumentList.Add(app.Path);
            Process.Start(info)?.Dispose();
        }
        catch { }
    }

    public static void Activate(string bundlePath)
    {
        try
        {
            var info = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false, CreateNoWindow = true };
            info.ArgumentList.Add(bundlePath);
            Process.Start(info)?.Dispose();
        }
        catch { }
    }

    /// <summary>Names of running apps, so the dock can show a running dot.</summary>
    public static HashSet<string> RunningApps()
    {
        var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var output = Run("/bin/ps", "-axo", "comm=");
            foreach (var line in output.Split('\n'))
            {
                var path = line.Trim();
                var marker = path.IndexOf(".app/Contents/MacOS/", StringComparison.Ordinal);
                if (marker < 0) continue;
                var start = path.LastIndexOf('/', marker);
                if (start < 0) continue;
                running.Add(Path.GetFileNameWithoutExtension(path.Substring(start + 1, marker - start)));
            }
        }
        catch { }
        return running;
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

    private static string Safe(string name) =>
        string.Concat(name.Select(c => char.IsLetterOrDigit(c) ? c : '_'));
}




