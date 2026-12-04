using System.IO;

namespace Endbar.Core;

/// <summary>Where Endbar keeps its data: %APPDATA%\Endbar.</summary>
public static class AppPaths
{
    public const string ProductName = "Endbar";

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
        try
        {
            Directory.CreateDirectory(dir);
        }
        catch { }
        return dir;
    }
}
