namespace Endbar.UI.Widgets;

/// <summary>Clocks family: digital, flip, analog and world clocks.</summary>
public static partial class WidgetCatalog
{
    static partial void RegisterClocks(WidgetRegistry r)
    {
        r.Register(() => new DockClockTile());
        r.Register(() => new FlipClockTile());
        r.Register(() => new WorldClocksTile());
        r.Register(() => new WorldTimeTile());
        r.Register(() => new DockTodayTile());
        r.Register(() => new DockDateTile());
        r.Register(() => new DayNumberTile());
        r.Register(() => new AnalogMinimalTile());
        r.Register(() => new AnalogClassicTile());
        r.Register(() => new SegmentClockTile());
        r.Register(() => new ClockWeatherTile());
    }
}
