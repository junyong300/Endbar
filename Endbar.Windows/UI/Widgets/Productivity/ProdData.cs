using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>
/// Sample data used by the productivity tiles when the real sources have nothing yet
/// (calendar not connected, screen time only just started). Values mirror the product
/// screenshots so a fresh install still looks like endbar.
/// </summary>
public static class ProdData
{
    // ------------------------------------------------------------------ calendar
    public static readonly Color Meeting = Color.FromRgb(0x0A, 0x84, 0xFF);
    public static readonly Color Payout = Color.FromRgb(0xBF, 0x5A, 0xF2);
    public static readonly Color Renewal = Color.FromRgb(0xFF, 0x37, 0x5F);
    public static readonly Color Task = Color.FromRgb(0xFF, 0x9F, 0x0A);
    public static readonly Color Personal = Color.FromRgb(0x30, 0xD1, 0x58);

    /// <summary>Fallback events generated around <paramref name="now"/> when no calendar is connected.</summary>
    public static List<CalendarEvent> FallbackEvents(DateTime now)
    {
        var list = new List<CalendarEvent>();
        var today = now.Date;

        // Next event: 23 minutes from now, on a 5-minute boundary.
        var soon = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0)
            .AddMinutes(23 - now.Minute % 5);
        if (soon <= now) soon = soon.AddMinutes(5);
        list.Add(Event("Design review", soon, soon.AddMinutes(60), Meeting, "Google", "meeting", "Zoom"));
        list.Add(Event("Payout · Stripe", today.AddDays(1).AddHours(10), today.AddDays(1).AddHours(10).AddMinutes(30), Payout, "Stripe", "payout", null));
        list.Add(Event("Renewal · Figma", today.AddDays(2).AddHours(9), today.AddDays(2).AddHours(9).AddMinutes(15), Renewal, "Renewal", "renewal", null));
        list.Add(Event("1:1 with Anna", today.AddDays(1).AddHours(14).AddMinutes(30), today.AddDays(1).AddHours(15), Personal, "Office", "meeting", "Meet"));
        list.Add(Event("Standup", today.AddDays(3).AddHours(9).AddMinutes(30), today.AddDays(3).AddHours(9).AddMinutes(45), Meeting, "Google", "meeting", "Meet"));
        list.Add(Event("Ship v0.1.11", today.AddDays(3).AddHours(17), today.AddDays(3).AddHours(17).AddMinutes(30), Task, "Tasks", "task", null));
        list.Add(Event("Sprint planning", today.AddDays(5).AddHours(11), today.AddDays(5).AddHours(12), Meeting, "Google", "meeting", "Zoom"));

        // Recurring schedule across the surrounding two months so the card's month
        // grid has dots on the right days.
        var first = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
        for (int i = 0; i < 80; i++)
        {
            var d = first.AddDays(i);
            if (d > today.AddMonths(2)) break;
            var dow = d.DayOfWeek;
            if (dow is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday)
                list.Add(Event("Standup", d.AddHours(9).AddMinutes(30), d.AddHours(9).AddMinutes(45), Meeting, "Google", "meeting", "Meet"));
            if (dow == DayOfWeek.Tuesday)
                list.Add(Event("Design review", d.AddHours(16), d.AddHours(17), Meeting, "Google", "meeting", "Zoom"));
            if (dow == DayOfWeek.Thursday)
                list.Add(Event("1:1 with Anna", d.AddHours(14).AddMinutes(30), d.AddHours(15), Personal, "Office", "meeting", "Meet"));
            if (d.Day == 1 || d.Day == 15)
                list.Add(Event("Payout · Stripe", d.AddHours(10), d.AddHours(10).AddMinutes(30), Payout, "Stripe", "payout", null));
            if (d.Day == 20)
                list.Add(Event("Renewal · Figma", d.AddHours(9), d.AddHours(9).AddMinutes(15), Renewal, "Renewal", "renewal", null));
        }
        return list;
    }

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

    /// <summary>Events from the live calendar service, or the sample set when nothing is connected.</summary>
    public static IReadOnlyList<CalendarEvent> AllEvents(DateTime now)
    {
        var live = AppRuntime.I.Calendar.Events;
        if (live.Count > 0) return live;
        if (_fallbackDay != now.Date) { _fallbackDay = now.Date; _fallback = FallbackEvents(now); }
        return _fallback;
    }

    private static DateTime _fallbackDay = DateTime.MinValue;
    private static List<CalendarEvent> _fallback = new();

    public static CalendarEvent? NextEvent(DateTime now)
    {
        var live = AppRuntime.I.Calendar.NextEvent(now);
        if (live != null) return live;
        return AllEvents(now).Where(e => e.End >= now).OrderBy(e => e.Start).FirstOrDefault();
    }

    // --------------------------------------------------------------- screen time
    /// <summary>Sample app usage (seconds) shown until real data has been collected.</summary>
    public static readonly (string Name, string Glyph, int Seconds, Color Color)[] SampleApps =
    {
        ("Brave Browser", "B", 4260, Color.FromRgb(0xFF, 0x6B, 0x35)),
        ("Windows Terminal", ">_", 3420, Color.FromRgb(0x2C, 0x2C, 0x2E)),
        ("File Explorer", "▤", 480, Color.FromRgb(0xFF, 0xD6, 0x0A)),
        ("SnappingTool.exe", "✂", 240, Color.FromRgb(0x0A, 0x84, 0xFF)),
        ("OBS Studio", "◉", 45, Color.FromRgb(0x64, 0xD2, 0xFF)),
        ("Telegram Desktop", "➤", 40, Color.FromRgb(0x37, 0xA5, 0xEE)),
        ("Photos", "▣", 30, Color.FromRgb(0xBF, 0x5A, 0xF2)),
        ("Hotspot.exe", "◈", 20, Color.FromRgb(0x30, 0xD1, 0x58))
    };

    public static int SampleTotalSeconds => SampleApps.Sum(a => a.Seconds);

    /// <summary>Hourly buckets (9am → 10pm) for the sample day.</summary>
    public static readonly double[] SampleHours =
    {
        0, 0, 18, 26, 24, 11, 0, 16, 22, 18, 9, 3, 0, 12
    };

    /// <summary>Hourly bars for the today card: live buckets when available, sample otherwise.</summary>
    public static (double[] Values, string[] Labels, int FirstHour) Hourly(DateTime now)
    {
        var buckets = AppRuntime.I.ScreenTime.HourBuckets;
        int total = 0;
        foreach (var b in buckets) total += b;
        if (total > 5)
        {
            int first = Math.Max(0, now.Hour - 11);
            int count = now.Hour - first + 1;
            if (count < 4) { first = 9; count = 14; }
            var vals = new double[Math.Max(1, count)];
            for (int i = 0; i < vals.Length; i++)
            {
                int h = first + i;
                vals[i] = h >= 0 && h < 24 ? buckets[h] / 60.0 : 0;
            }
            var labels = new string[vals.Length];
            for (int i = 0; i < labels.Length; i++) labels[i] = HourLabel(first + i);
            return (vals, labels, first);
        }
        var sv = SampleHours.Select(v => v / 60.0).ToArray();
        var sl = new string[sv.Length];
        for (int i = 0; i < sl.Length; i++) sl[i] = HourLabel(9 + i);
        return (sv, sl, 9);
    }

    private static string HourLabel(int hour)
    {
        int h = ((hour % 24) + 24) % 24;
        string suffix = h < 12 ? "am" : "pm";
        int display = h % 12; if (display == 0) display = 12;
        return display + suffix;
    }

    /// <summary>Top apps for the today card: live usage when available, sample otherwise.</summary>
    public static IReadOnlyList<(string Name, string Glyph, int Seconds, Color Color)> Apps(DateTime now)
    {
        var live = AppRuntime.I.ScreenTime.TopApps;
        if (live.Count > 0 && live.Sum(a => a.Seconds) > 30)
        {
            return live.Select((a, i) => (Pretty(a.Name), Letter(a.Name), a.Seconds, ProdKit.ColorFor(a.Name))).ToList();
        }
        return SampleApps;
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
