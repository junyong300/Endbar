using System.IO;
using System.Windows.Media;
using Endbar.Core.Native;

namespace Endbar.Core;

public sealed class StartApp
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string? AppUserModelId { get; set; }
    public string? Args { get; set; }
    public string Kind { get; set; } = "app";
    public ImageSource? Icon { get; set; }
    /// <summary>true when this app currently has a visible window.</summary>
    public bool Running { get; set; }
    public int WindowCount { get; set; }
}

/// <summary>Start-menu apps, taskbar pins and the open windows.</summary>
public sealed class AppsService
{
    private static AppsService? _instance;
    public static AppsService I => _instance ??= new AppsService();

    private readonly object _sync = new();
    public List<StartApp> All { get; private set; } = new();
    public List<StartApp> Pinned { get; private set; } = new();

    /// <summary>Copy of the pinned list, safe to touch from the UI thread.</summary>
    public List<StartApp> PinnedSnapshot()
    {
        lock (_sync) return new List<StartApp>(Pinned);
    }
    public event Action? Changed;

    private DateTime _lastScan = DateTime.MinValue;

    public void Scan(bool force = false)
    {
        if (!force && (DateTime.UtcNow - _lastScan).TotalSeconds < 60) return;
        _lastScan = DateTime.UtcNow;
        var all = ScanStartMenu().OrderBy(a => a.Name).ToList();
        var pinned = ReadTaskbarPins();
        lock (_sync)
        {
            All = all;
            Pinned = pinned;
        }
        Changed?.Invoke();
    }

    private static IEnumerable<StartApp> ScanStartMenu()
    {
        var dirs = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs")
        };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in dirs)
        {
            if (!Directory.Exists(dir)) continue;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(dir, "*.lnk", SearchOption.AllDirectories); }
            catch { continue; }
            foreach (var lnk in files)
            {
                var name = Path.GetFileNameWithoutExtension(lnk);
                if (name.Contains("uninstall", StringComparison.OrdinalIgnoreCase)) continue;
                var target = ShellLink.ResolveTarget(lnk);
                if (string.IsNullOrWhiteSpace(target)) continue;
                if (!File.Exists(target)) continue;
                if (Path.GetFileName(target).Equals("unins000.exe", StringComparison.OrdinalIgnoreCase)) continue;
                var key = Path.GetFileName(target).ToLowerInvariant();
                if (!seen.Add(key)) continue;
                yield return new StartApp
                {
                    Name = name,
                    Path = target,
                    Args = null,
                    Kind = "app"
                };
            }
        }
    }

    private static List<StartApp> ReadTaskbarPins()
    {
        var list = new List<StartApp>();
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        if (!Directory.Exists(dir)) return list;
        try
        {
            foreach (var lnk in Directory.EnumerateFiles(dir, "*.lnk"))
            {
                var target = ShellLink.ResolveTarget(lnk);
                if (string.IsNullOrWhiteSpace(target)) continue;
                list.Add(new StartApp
                {
                    Name = Path.GetFileNameWithoutExtension(lnk),
                    Path = target,
                    Kind = "app"
                });
            }
        }
        catch { }
        return list;
    }

    public void ReloadIcons()
    {
        List<StartApp> all, pinned;
        lock (_sync) { all = new List<StartApp>(All); pinned = new List<StartApp>(Pinned); }
        foreach (var app in all) app.Icon ??= IconUtil.FromFile(app.Path);
        foreach (var app in pinned) app.Icon ??= IconUtil.FromFile(app.Path);
        Changed?.Invoke();
    }

    public StartApp? Find(string path) =>
        All.FirstOrDefault(a => string.Equals(a.Path, path, StringComparison.OrdinalIgnoreCase)) ??
        Pinned.FirstOrDefault(a => string.Equals(a.Path, path, StringComparison.OrdinalIgnoreCase));
}

