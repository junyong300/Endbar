using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

public static class ProdData
{
    public static readonly Color Meeting = Color.FromRgb(0x0A, 0x84, 0xFF);
    public static readonly Color Payout = Color.FromRgb(0xBF, 0x5A, 0xF2);
    public static readonly Color Renewal = Color.FromRgb(0xFF, 0x37, 0x5F);
    public static readonly Color Task = Color.FromRgb(0xFF, 0x9F, 0x0A);
    public static readonly Color Personal = Color.FromRgb(0x30, 0xD1, 0x58);

    public static CalendarEvent Event(string title, DateTime start, DateTime end, Color color, string source, string kind, string? location) =>
        new()
        {
            Title = title,
            Start = start,
            End = end,
            Color = color,
            Source = source,
            Kind = kind,
            Location = location
        };

    public static IReadOnlyList<CalendarEvent> AllEvents(DateTime now) => AppRuntime.I.Calendar.Events;

    public static CalendarEvent? NextEvent(DateTime now) => AppRuntime.I.Calendar.NextEvent(now);

    public static (double[] Values, string[] Labels, int FirstHour) Hourly(DateTime now)
    {
        var buckets = AppRuntime.I.ScreenTime.HourBuckets;
        int first = Math.Max(0, now.Hour - 11);
        int count = now.Hour - first + 1;
        if (count < 4) { first = 0; count = now.Hour + 1; }
        var values = new double[Math.Max(1, count)];
        var labels = new string[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            int hour = first + i;
            values[i] = hour < buckets.Count ? buckets[hour] / 60.0 : 0;
            labels[i] = HourLabel(hour);
        }
        return (values, labels, first);
    }

    public static IReadOnlyList<(string Name, string Glyph, int Seconds, Color Color)> Apps(DateTime now) =>
        AppRuntime.I.ScreenTime.TopApps
            .Select(a => (Pretty(a.Name), Letter(a.Name), a.Seconds, ProdKit.ColorFor(a.Name)))
            .ToList();

    private static string HourLabel(int hour)
    {
        int h = ((hour % 24) + 24) % 24;
        string suffix = h < 12 ? "am" : "pm";
        int display = h % 12; if (display == 0) display = 12;
        return display + suffix;
    }

    private static string Letter(string name) => name.Length == 0 ? "?" : name[..1].ToUpperInvariant();

    private static string Pretty(string process) => process switch
    {
        "brave" => "Brave Browser",
        "chrome" => "Google Chrome",
        "msedge" => "Microsoft Edge",
        "WindowsTerminal" => "Windows Terminal",
        "Code" => "Visual Studio Code",
        "explorer" => "File Explorer",
        "Telegram" => "Telegram Desktop",
        "Obsidian" => "Obsidian",
        "Spotify" => "Spotify",
        "Discord" => "Discord",
        "notepad" => "Notepad",
        _ => process
    };
}
