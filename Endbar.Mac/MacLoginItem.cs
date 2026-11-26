using System.Diagnostics;
using System.Text;

namespace Endbar.Mac;

/// <summary>
/// Launch-at-login through a user LaunchAgent. Writing a plist is reversible and needs no
/// privileges, unlike installing a helper into a system location.
/// </summary>
public static class MacLoginItem
{
    public const string Label = "app.endbar.dock";

    public static string PlistPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Library", "LaunchAgents", Label + ".plist");

    public static bool IsEnabled => File.Exists(PlistPath);

    /// <summary>The plist macOS reads to start Endbar when the user logs in.</summary>
    internal static string BuildPlist(string executablePath, string workingDirectory) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0">
        <dict>
            <key>Label</key>
            <string>{Label}</string>
            <key>ProgramArguments</key>
            <array>
                <string>{executablePath}</string>
            </array>
            <key>WorkingDirectory</key>
            <string>{workingDirectory}</string>
            <key>RunAtLoad</key>
            <true/>
            <key>KeepAlive</key>
            <false/>
            <key>ProcessType</key>
            <string>Interactive</string>
        </dict>
        </plist>
        """;

    /// <summary>Path of the running executable, which lives inside the app bundle.</summary>
    public static string CurrentExecutable
    {
        get
        {
            var path = Environment.ProcessPath ?? "";
            return path.Length > 0 ? path : Path.Combine(AppContext.BaseDirectory, "endbar");
        }
    }

    public static bool Enable()
    {
        if (!OperatingSystem.IsMacOS()) return false;
        try
        {
            var directory = Path.GetDirectoryName(PlistPath);
            if (directory is null) return false;
            Directory.CreateDirectory(directory);
            File.WriteAllText(PlistPath, BuildPlist(CurrentExecutable, AppContext.BaseDirectory), Encoding.UTF8);
            return true;
        }
        catch { return false; }
    }

    public static bool Disable()
    {
        if (!OperatingSystem.IsMacOS()) return false;
        try
        {
            if (File.Exists(PlistPath)) File.Delete(PlistPath);
            return true;
        }
        catch { return false; }
    }

    public static bool Set(bool enabled) => enabled ? Enable() : Disable();

    /// <summary>Hands the new agent to launchd so the change applies without a re-login.</summary>
    public static void NotifyLaunchd()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var info = new ProcessStartInfo("/bin/launchctl")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            info.ArgumentList.Add("remove");
            info.ArgumentList.Add(Label);
            using var process = Process.Start(info);
            process?.WaitForExit(1500);
        }
        catch { }
    }
}
