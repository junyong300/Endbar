using System.Collections.Concurrent;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows.Media;
using Endbar.UI;

namespace Endbar.Core;

internal static class IcalCache
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly ConcurrentDictionary<string, (DateTime at, string text)> Cache = new();

    public static async Task<string> GetAsync(string url)
    {
        if (Cache.TryGetValue(url, out var hit) && DateTime.UtcNow - hit.at < TimeSpan.FromMinutes(15))
            return hit.text;
        var text = await Http.GetStringAsync(url.Replace("webcal://", "https://"));
        Cache[url] = (DateTime.UtcNow, text);
        return text;
    }
}

internal static class IcalParser
{
    public static IEnumerable<CalendarEvent> Parse(string ics, CalendarSource src)
    {
        var events = new List<CalendarEvent>();
        if (string.IsNullOrWhiteSpace(ics)) return events;
        var unfolded = Regex.Replace(ics, "\r?\n[ \t]", "");
        var blocks = Regex.Matches(unfolded, "BEGIN:VEVENT(.*?)END:VEVENT", RegexOptions.Singleline);
        foreach (Match b in blocks)
        {
            var body = b.Groups[1].Value;
            var start = ParseDate(Field(body, "DTSTART"));
            if (start == null) continue;
            var end = ParseDate(Field(body, "DTEND")) ?? start.Value.AddHours(1);
            var title = Field(body, "SUMMARY") ?? "Event";
            events.Add(new CalendarEvent
            {
                Title = Unescape(title),
                Start = start.Value,
                End = end,
                AllDay = Field(body, "DTSTART")?.Length == 8 && !Field(body, "DTSTART")!.Contains('T'),
                Location = Field(body, "LOCATION"),
                Source = src.Name,
                Color = Theme.ParseColor(src.Color, Color.FromRgb(0x0A, 0x84, 0xFF)),
                Kind = "meeting"
            });
        }
        return events;
    }

    private static string? Field(string body, string key)
    {
        var m = Regex.Match(body, "^" + key + "[^:\\r\\n]*:(.*)$", RegexOptions.Multiline);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateTime.TryParseExact(value, "yyyyMMdd'T'HHmmss'Z'", null,
                System.Globalization.DateTimeStyles.AdjustToUniversal, out var utc)) return utc.ToLocalTime();
        if (DateTime.TryParseExact(value, "yyyyMMdd'T'HHmmss", null,
                System.Globalization.DateTimeStyles.None, out var local)) return local;
        if (DateTime.TryParseExact(value, "yyyyMMdd", null,
                System.Globalization.DateTimeStyles.None, out var day)) return day;
        return null;
    }

    private static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\,", ",").Replace("\\\\", "\\");
}

/// <summary>Events endbar derives itself: renewals, payouts, AI resets.</summary>
internal static class DerivedEvents
{
    public static IEnumerable<CalendarEvent> Build()
    {
        // Placeholder: real app derives these from connected accounts and AI windows.
        yield break;
    }
}

