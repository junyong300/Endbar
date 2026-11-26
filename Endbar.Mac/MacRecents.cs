using System.Diagnostics;
using System.IO;

namespace Endbar.Mac;

public sealed record RecentFile(string Path, string Name, string Folder, DateTime Modified);

/// <summary>
/// Recently changed files from the user's Downloads, Desktop and Documents folders.
/// Reads the filesystem only; nothing is uploaded or indexed.
/// </summary>
public static class MacRecents
{
    public static IReadOnlyList<RecentFile> Scan(int max = 8)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var roots = new[]
        {
            Path.Combine(home, "Downloads"),
            Path.Combine(home, "Desktop"),
            Path.Combine(home, "Documents")
        };
        return Scan(roots, max);
    }

    internal static IReadOnlyList<RecentFile> Scan(IEnumerable<string> roots, int max)
    {
        var files = new List<RecentFile>();
        foreach (var root in roots)
        {
            try
            {
                if (!Directory.Exists(root)) continue;
                foreach (var entry in new DirectoryInfo(root).EnumerateFiles())
                {
                    if (entry.Name.StartsWith('.')) continue;
                    if (entry.Attributes.HasFlag(FileAttributes.Hidden)) continue;
                    files.Add(new RecentFile(entry.FullName, entry.Name, Path.GetFileName(root), entry.LastWriteTime));
                }
            }
            catch { /* unreadable folder: skip it */ }
        }
        return files
            .OrderByDescending(f => f.Modified)
            .Take(Math.Max(1, max))
            .ToArray();
    }

    public static string Age(DateTime modified, DateTime now)
    {
        var span = now - modified;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalHours < 1) return (int)span.TotalMinutes + "m";
        if (span.TotalDays < 1) return (int)span.TotalHours + "h";
        if (span.TotalDays < 7) return (int)span.TotalDays + "d";
        return modified.ToString("d MMM");
    }

    public static void Open(string path)
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var info = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false, CreateNoWindow = true };
            info.ArgumentList.Add(path);
            Process.Start(info)?.Dispose();
        }
        catch { }
    }

    public static void Reveal(string path)
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var info = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false, CreateNoWindow = true };
            info.ArgumentList.Add("-R");
            info.ArgumentList.Add(path);
            Process.Start(info)?.Dispose();
        }
        catch { }
    }
}
