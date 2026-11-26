using System.Net.Http;
using System.Text.RegularExpressions;
using Avalonia.Media;
using Endbar.Core;

namespace Endbar.Mac;

public sealed record MacCalEvent(string Title, DateTime Start, DateTime End, bool AllDay, string Source, Color Color);

/// <summary>
/// Reads the user's iCal feeds (the same URLs the Windows build stores in settings.json)
/// and keeps the next events ready for the dock.
/// </summary>
public sealed class MacCalendarService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly Dictionary<string, (DateTime At, string Text)> Cache = new();
    private DateTime _lastFetch = DateTime.MinValue;
    private bool _busy;

    public static MacCalendarService I { get; } = new();

    public List<MacCalEvent> Events { get; } = new();
    public event Action? Changed;

    public void Refresh(bool force = false)
    {
        if (_busy) return;
        if (!force && (DateTime.UtcNow - _lastFetch).TotalMinutes < 10) return;
        _lastFetch = DateTime.UtcNow;
        if (SettingsStore.Current.Calendars.Count == 0)
        {
            Events.Clear();
            Changed?.Invoke();
            return;
        }
        _busy = true;
        _ = Task.Run(FetchAsync);
    }

    private async Task FetchAsync()
    {
        var list = new List<MacCalEvent>();
        foreach (var source in SettingsStore.Current.Calendars)
        {
            try
            {
                var ics = await GetAsync(source.Url);
                var color = MacTheme.ParseColor(source.Color, Color.Parse("#0A84FF"));
                list.AddRange(Parse(ics, source.Name, color));
            }
            catch { /* a dead feed must not hide the rest */ }
        }
        Events.Clear();
        Events.AddRange(list.OrderBy(e => e.Start));
        _busy = false;
        Changed?.Invoke();
    }

    private static async Task<string> GetAsync(string url)
    {
        var key = url.Replace("webcal://", "https://");
        if (Cache.TryGetValue(key, out var hit) && DateTime.UtcNow - hit.At < TimeSpan.FromMinutes(15)) return hit.Text;
        var text = await Http.GetStringAsync(key);
        Cache[key] = (DateTime.UtcNow, text);
        return text;
    }

    private static IEnumerable<MacCalEvent> Parse(string ics, string sourceName, Color color)
    {
        var events = new List<MacCalEvent>();
        if (string.IsNullOrWhiteSpace(ics)) return events;
        var unfolded = Regex.Replace(ics, "\r?\n[ \t]", "");
        foreach (Match block in Regex.Matches(unfolded, "BEGIN:VEVENT(.*?)END:VEVENT", RegexOptions.Singleline))
        {
            var body = block.Groups[1].Value;
            var raw = Field(body, "DTSTART");
            var start = ParseDate(raw);
            if (start is null) continue;
            var end = ParseDate(Field(body, "DTEND")) ?? start.Value.AddHours(1);
            var title = Unescape(Field(body, "SUMMARY") ?? "Event");
            events.Add(new MacCalEvent(title, start.Value, end, raw!.Length == 8 && !raw.Contains('T'), sourceName, color));
        }
        return events;
    }

    private static string? Field(string body, string key)
    {
        var match = Regex.Match(body, "^" + key + "[^:\\r\\n]*:(.*)$", RegexOptions.Multiline);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateTime.TryParseExact(value, "yyyyMMdd'T'HHmmss'Z'", null,
                System.Globalization.DateTimeStyles.AdjustToUniversal, out var utc)) return utc.ToLocalTime();
        if (DateTime.TryParseExact(value, "yyyyMMdd'T'HHmmss", null, System.Globalization.DateTimeStyles.None, out var local)) return local;
        if (DateTime.TryParseExact(value, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var day)) return day;
        return null;
    }

    private static string Unescape(string s) =>
        s.Replace("\\n", "\n").Replace("\\,", ",").Replace("\\\\", "\\");

    public MacCalEvent? Next(DateTime now) => Events.Where(e => e.End >= now).OrderBy(e => e.Start).FirstOrDefault();

    public IEnumerable<MacCalEvent> Today(DateTime now) =>
        Events.Where(e => e.Start.Date == now.Date).OrderBy(e => e.Start).Take(8);
}
