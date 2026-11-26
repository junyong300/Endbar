namespace Endbar.UI.Widgets;

/// <summary>Productivity family: screen time, focus timers, tasks, notes, calendar, currency.</summary>
public static partial class WidgetCatalog
{
    static partial void RegisterProductivity(WidgetRegistry r)
    {
        r.Register(() => new DayTimelineTile());
        r.Register(() => new ScreenTimeTile());
        r.Register(() => new PomodoroTile());
        r.Register(() => new TimerTile());
        r.Register(() => new StopwatchTile());
        r.Register(() => new TodosTile());
        r.Register(() => new NotesTile());
        r.Register(() => new CalendarTile());
        r.Register(() => new WhatsAppTile());
        r.Register(() => new CurrencyTile());
    }
}
