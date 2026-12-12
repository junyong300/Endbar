using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;

namespace Endbar.Core;

public enum DockStyle { Black, White, Liquid, Ios, Midnight, Clear }
/// <summary>Whether AI tiles show quota already used or still available.</summary>
public enum AiUsageMeasure { Used, Remaining }
/// <summary>Screen edge the dock sits on. Existing Bottom/Top values are serialized by name.</summary>
public enum DockEdge { Bottom, Top, Left, Right }
public enum DockSize { S, M, L }
/// <summary>Which shell Endbar runs: the island or the classic dock bar.</summary>
public enum ShellMode { Island, Dock }
public enum TaskbarMode { Off, Hidden, AutoHide }

public sealed class WidgetInstance
{
    public string Id { get; set; } = "";
    public Dictionary<string, string> Settings { get; set; } = new();
    /// <summary>User-set length along a horizontal dock, in design px (44 = one tile). Null = widget default.</summary>
    public double? Length { get; set; }
    /// <summary>User-set length along a vertical (Left/Right) dock, in design px. Null = widget default.</summary>
    public double? VerticalLength { get; set; }
}

public sealed class PinnedApp
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string? Args { get; set; }
    public string? IconPath { get; set; }
    /// <summary>app | store | folder | file | url</summary>
    public string Kind { get; set; } = "app";
    public string? Group { get; set; }
}

public sealed class AppGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Name { get; set; } = "Group";
    public List<string> AppIds { get; set; } = new();
}

public sealed class CalendarSource
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Name { get; set; } = "Calendar";
    public string Url { get; set; } = "";
    public string Color { get; set; } = "#0A84FF";
    public string Source { get; set; } = "ical";
}

public sealed class QuietHours
{
    public bool Enabled { get; set; } = true;
    public string From { get; set; } = "22:00";
    public string To { get; set; } = "08:00";
}

public sealed class Automations
{
    public bool PauseMusicBeforeMeeting { get; set; } = true;
    public bool WarnAiLimit { get; set; } = true;
    public bool RemindRenewal { get; set; } = true;
    public bool ReviewToTodos { get; set; } = true;
    public QuietHours QuietHours { get; set; } = new();
}

public sealed class WeatherSettings
{
    public string City { get; set; } = "Lisbon";
    public double Lat { get; set; } = 38.7223;
    public double Lon { get; set; } = -9.1393;
    /// <summary>c | f</summary>
    public string Unit { get; set; } = "c";
}

public sealed class Activation
{
    public string Key { get; set; } = "";
    public bool Active { get; set; } = true;
}

public sealed class AppSettings
{
    public DockStyle Style { get; set; } = DockStyle.Black;
    public string Accent { get; set; } = "#0A84FF";
    public DockSize Size { get; set; } = DockSize.M;
    public DockEdge Edge { get; set; } = DockEdge.Bottom;
    public bool FullWidth { get; set; }
    public double? DockWidth { get; set; }
    public double Padding { get; set; } = 6;
    public double Spacing { get; set; } = 6;
    public double DistanceFromEdge { get; set; }
    public bool AutoHide { get; set; }
    /// <summary>Reserve the dock's strip like the taskbar does, so maximized windows stop clear of it.</summary>
    public bool ReserveSpace { get; set; } = true;

    /// <summary>Island (the top-of-screen panel) or the classic dock.</summary>
    public ShellMode Shell { get; set; } = ShellMode.Island;
    /// <summary>Gap between the island and the top of the work area, in DIPs.</summary>
    public double IslandGap { get; set; } = 6;
    /// <summary>Announce the moment an AI quota window goes down.</summary>
    public bool UsageDropAlerts { get; set; } = true;
    /// <summary>Smallest fall (percentage points) worth a notification.</summary>
    public double UsageDropThreshold { get; set; } = 1.0;
    /// <summary>Show the volume/brightness/battery HUDs out of the island.</summary>
    public bool IslandHuds { get; set; } = true;
    /// <summary>True once the island has introduced itself, so the intro shows only once.</summary>
    public bool IslandIntroShown { get; set; }
    /// <summary>Last island tab that was open, restored when the panel reopens.</summary>
    public string IslandPage { get; set; } = "home";

    public bool Locked { get; set; }
    public bool Magnification { get; set; } = true;
    public double MagnifyScale { get; set; } = 1.35;


    public bool ShowAppNames { get; set; } = true;
    public bool ShowWindowPreviews { get; set; } = true;
    /// <summary>Start button + app icons on the left. Off: Endbar is widgets only and leaves apps to the Windows taskbar.</summary>
    public bool ShowAppIcons { get; set; }
    /// <summary>true once the first-run setup screen has been finished or skipped.</summary>
    public bool SetupDone { get; set; }
    public bool ShowSeconds { get; set; } = true;
    /// <summary>AI tiles show consumed quota ("used") or what is left ("remaining").</summary>
    public AiUsageMeasure AiUsage { get; set; } = AiUsageMeasure.Used;
    /// <summary>URL (or local path) override for latest.json; empty uses the embedded release URL or adjacent file.</summary>
    public string UpdateManifestUrl { get; set; } = "";
    /// <summary>Version whose notes have already been shown after an update.</summary>
    public string SeenVersion { get; set; } = "";    public bool Hour12 { get; set; } = true;
    public bool LaunchAtStartup { get; set; }
    public TaskbarMode Taskbar { get; set; } = TaskbarMode.Off;
    public string DisplayMode { get; set; } = "main";
    public bool FloatOverWindows { get; set; } = true;
    public bool ReduceMotion { get; set; }

    public List<WidgetInstance> Widgets { get; set; } = new();
    public List<PinnedApp> Pinned { get; set; } = new();
    public List<AppGroup> Groups { get; set; } = new();
    public List<CalendarSource> Calendars { get; set; } = new();
    public Dictionary<string, Dictionary<string, string>> Accounts { get; set; } = new();
    public Automations Automations { get; set; } = new();
    public WeatherSettings Weather { get; set; } = new();
    public Activation Activation { get; set; } = new();

    [JsonIgnore]
    public double TileHeight => Size switch { DockSize.S => 36, DockSize.L => 52, _ => 44 };

    [JsonIgnore]
    public double DockTileThickness => IsVertical ? TileHeight * 1.28 : TileHeight;

    [JsonIgnore]
    public double DockPadding => Padding;

    [JsonIgnore]
    public double DockHeight => DockTileThickness + DockPadding * 2;

    /// <summary>True when the dock runs up and down a side edge (Left/Right).</summary>
    [JsonIgnore]
    public bool IsVertical => Edge is DockEdge.Left or DockEdge.Right;
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string Dir => Path.Combine(
        Endbar.Core.AppPaths.DataDir);

    private static string FilePath => Path.Combine(Dir, "settings.json");

    public static AppSettings Current { get; private set; } = Defaults();

    public static AppSettings Defaults()
    {
        return new AppSettings
        {
            Widgets = new List<WidgetInstance>
            {
                new() { Id = "screen-time" },
                new() { Id = "ai-limits" },
                new() { Id = "gemini-usage" },
                new() { Id = "now-playing" },
                new() { Id = "calendar" },
                new() { Id = "cpu" },
                new() { Id = "ram" },
                new() { Id = "battery-ring" },
                new() { Id = "weather" },
                new() { Id = "tray" },
                new() { Id = "clock" }
            }
        };
    }

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, Options);
                if (loaded != null)
                {
                    Current = loaded;
                    if (Current.Widgets.Count == 0) Current.Widgets = Defaults().Widgets;
                    return;
                }
            }
        }
        catch { /* fall through to defaults */ }
        Current = Defaults();
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, Options));
        }
        catch { }
    }

    public static void Reset()
    {
        Current = Defaults();
        Save();
    }
}


