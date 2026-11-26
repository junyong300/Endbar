using System.IO;

namespace Endbar.Core;

/// <summary>Where Endbar keeps its data: %APPDATA%\Endbar.</summary>
public static class AppPaths
{
    public const string ProductName = "Endbar";

    /// <summary>Data folder used before the rename; read once so old settings carry over.</summary>
    private const string LegacyDataFolder = "lumabar";

    public static string DataDir { get; } = Init();

    private static string Init()
    {
        // dev/test runs point this at a scratch folder so they never touch the real settings
        if (Environment.GetEnvironmentVariable("ENDBAR_DATA_DIR") is { Length: > 0 } custom)
        {
            try { Directory.CreateDirectory(custom); } catch { }
            return custom;
        }
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(roaming, ProductName);
        var old = Path.Combine(roaming, LegacyDataFolder);
        try
        {
            if (!Directory.Exists(dir) && Directory.Exists(old))
            {
                // one-time copy so settings, calendars, todos and notes carry over
                foreach (var f in Directory.GetFiles(old, "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(dir, Path.GetRelativePath(old, f));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(f, target, overwrite: false);
                }
            }
            Directory.CreateDirectory(dir);
        }
        catch { }
        return dir;
    }
}
