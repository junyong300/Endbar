using System.Windows.Media;

namespace Endbar.Core;

public sealed class CalendarEvent
{
    public string Id { get; set; } = Guid.NewGuid().ToString("n");
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool AllDay { get; set; }
    public string? Location { get; set; }
    public string Source { get; set; } = "iCal";
    public Color Color { get; set; } = Color.FromRgb(0x0A, 0x84, 0xFF);
    /// <summary>meeting | payout | renewal | limit | task | review</summary>
    public string Kind { get; set; } = "meeting";
    public string? IconPath { get; set; }
    public string? LogoKey { get; set; }
}

public sealed partial class CalendarService
{
    private DateTime _lastFetch = DateTime.MinValue;
    public List<CalendarEvent> Events { get; } = new();
    public event Action? Changed;

    public void Refresh(bool force = false)
    {
        if (!force && (DateTime.UtcNow - _lastFetch).TotalMinutes < 10) return;
        _lastFetch = DateTime.UtcNow;
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        var list = new List<CalendarEvent>();
        foreach (var src in SettingsStore.Current.Calendars)
        {
            try
            {
                var text = await IcalCache.GetAsync(src.Url);
                var s = src;
                list.AddRange(await Task.Run(() => IcalParser.Parse(text, s).ToList()));   // big feeds: parse off the UI thread
            }
            catch (Exception ex) { App.Log("calendar feed failed: " + ex.Message); }
        }
        App.Log($"calendar: {list.Count} events from {SettingsStore.Current.Calendars.Count} feed(s)");
        list.AddRange(DerivedEvents.Build());
        Events.Clear();
        Events.AddRange(list.OrderBy(e => e.Start));
        Changed?.Invoke();
    }

    public IEnumerable<CalendarEvent> ForDay(DateTime day) =>
        Events.Where(e => e.Start.Date <= day.Date && (e.End.Date >= day.Date || e.Start.Date == day.Date));

    public CalendarEvent? NextEvent(DateTime now) =>
        Events.Where(e => e.End >= now).OrderBy(e => e.Start).FirstOrDefault();
}
