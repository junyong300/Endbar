using Endbar.Mac.Widgets;

namespace Endbar.Mac;

/// <summary>The widget catalog available in the macOS build.</summary>
public static class MacWidgetRegistry
{
    private static readonly Dictionary<string, Func<MacWidget>> Factories = new()
    {
        ["clock"] = () => new ClockWidget(),
        ["claude-usage"] = () => new ClaudeQuotaWidget(),
        ["chatgpt-usage"] = () => new ChatGptQuotaWidget(),
        ["opencode-plan-usage"] = () => new OpenCodeQuotaWidget(),
        ["gemini-usage"] = () => new GeminiQuotaWidget(),
        ["ai-limits"] = () => new AiLimitsWidget(),
        ["calendar"] = () => new CalendarWidget(),
        ["todos"] = () => new TodosWidget(),
        ["weather"] = () => new WeatherWidget(),
        ["now-playing"] = () => new NowPlayingWidget(),
        ["cpu"] = () => new CpuWidget(),
        ["ram"] = () => new RamWidget(),
        ["battery-ring"] = () => new BatteryWidget(),
        ["network"] = () => new NetworkWidget(),
        ["timer"] = () => new TimerWidget(),
        ["stopwatch"] = () => new StopwatchWidget(),
        ["pomodoro"] = () => new PomodoroWidget(),
        ["notes"] = () => new NotesWidget(),
        ["currency"] = () => new CurrencyWidget(),
        ["analog-clock"] = () => new AnalogClockWidget(),
        ["world-clock"] = () => new WorldClockWidget(),
        ["screen-time"] = () => new ScreenTimeWidget(),
        ["volume"] = () => new VolumeWidget(),
        ["flip-clock"] = () => new FlipClockWidget(),
        ["segment-clock"] = () => new SegmentClockWidget(),
        ["recent-files"] = () => new FilesWidget(),
        ["appearance"] = () => new AppearanceWidget(),
        ["wifi"] = () => new WifiWidget(),
        ["agenda"] = () => new AgendaWidget(),
        ["apps"] = () => new AppsWidget(),
        ["storage"] = () => new StorageWidget(),
        ["top-cpu"] = () => new TopCpuWidget(),
        ["top-ram"] = () => new TopRamWidget(),
        ["thermal"] = () => new ThermalWidget(),
        ["trash"] = () => new TrashWidget(),
        ["downloads"] = () => new DownloadsWidget(),
        ["screenshot"] = () => new ScreenshotWidget(),
        ["day-progress"] = () => new DayProgressWidget(),
        ["month-progress"] = () => new MonthProgressWidget(),
        ["year-progress"] = () => new YearProgressWidget(),
        ["dock-date"] = () => new DateTileWidget(),
        ["day-number"] = () => new DayNumberWidget(),
        ["sunrise"] = () => new SunriseWidget(),
        ["seven-days"] = () => new SevenDayWidget()
    };

    public static IReadOnlyList<string> Defaults { get; } = new[]
    {
        "claude-usage", "gemini-usage", "now-playing", "calendar",
        "cpu", "ram", "battery-ring", "weather", "clock"
    };

    public static IEnumerable<(string Id, string Name, string Category)> Catalog =>
        Factories.Keys.Select(id =>
        {
            var probe = Factories[id]();
            return (id, probe.DisplayName, probe.Category);
        });

    public static MacWidget? Create(string id) =>
        Factories.TryGetValue(id, out var factory) ? factory() : null;

    /// <summary>Creates a widget bound to its settings entry so it can persist options.</summary>
    public static MacWidget? Create(Endbar.Core.WidgetInstance instance)
    {
        var widget = Create(instance.Id);
        if (widget is not null) widget.Instance = instance;
        return widget;
    }
}


