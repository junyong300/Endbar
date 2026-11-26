using System.Windows;
using System.Windows.Threading;
using Endbar.Core.Media;
using Endbar.Core.Accounts;

namespace Endbar.Core;

/// <summary>
/// Shared, app-wide runtime state. Widgets subscribe to <see cref="Tick"/> (1 Hz)
/// and read the live properties instead of polling systems themselves.
/// </summary>
public sealed class AppRuntime
{
    private static AppRuntime? _instance;
    public static AppRuntime I => _instance ??= new AppRuntime();

    public AppSettings Settings => SettingsStore.Current;
    public SystemMonitor System { get; }
    public MediaService Media { get; }
    public ToggleService Toggles { get; }
    public ScreenTimeTracker ScreenTime { get; }
    public CalendarService Calendar { get; }
    public TodoService Todos { get; }
    public ClaudeUsage ClaudeUsage => ClaudeUsage.I;
    public OpenCodeGoUsage OpenCodeUsage => OpenCodeGoUsage.I;
    public ChatGptUsage ChatGptUsage => ChatGptUsage.I;

    public DateTime Now { get; private set; } = DateTime.Now;
    public DateTime UtcNow => DateTime.UtcNow;

    public event Action? Tick;
    public event Action? SettingsChanged;

    private readonly DispatcherTimer _timer;

    private AppRuntime()
    {
        System = new SystemMonitor();
        Media = new MediaService();
        Toggles = new ToggleService();
        ScreenTime = new ScreenTimeTracker();
        Calendar = new CalendarService();
        Todos = new TodoService();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            Now = DateTime.Now;
            Media.Poll();
            ScreenTime.Poll();
            ClaudeUsage.I.Poll();
            OpenCodeGoUsage.I.Poll();
            ChatGptUsage.I.Poll();
            AntigravityUsage.I.Poll();
            Calendar.Refresh();   // self-throttled to every 10 min
            Tick?.Invoke();
        };
        _timer.Start();
    }

    public void NotifySettingsChanged()
    {
        SettingsStore.Save();
        SettingsChanged?.Invoke();
    }
}

