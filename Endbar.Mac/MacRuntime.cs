using Avalonia.Threading;
using Endbar.Core;
using Endbar.Core.Accounts;

namespace Endbar.Mac;

/// <summary>
/// App-wide state for the macOS dock. Widgets subscribe to <see cref="Tick"/> (1 Hz) and read
/// snapshots; the usage readers do their own throttling and network work off the UI thread.
/// </summary>
public sealed class MacRuntime
{
    private static MacRuntime? _instance;
    public static MacRuntime I => _instance ??= new MacRuntime();

    public static MacRuntime Runtime => I;

    public AppSettings Settings => SettingsStore.Current;

    public ClaudeUsage ClaudeUsage => ClaudeUsage.I;
    public OpenCodeGoUsage OpenCodeUsage => OpenCodeGoUsage.I;
    public ChatGptUsage ChatGptUsage => ChatGptUsage.I;
    public AntigravityUsage AntigravityUsage => AntigravityUsage.I;

    public TodoService Todos { get; }

    public DateTime Now { get; private set; } = DateTime.Now;

    public event Action? Tick;
    public event Action? SettingsChanged;

    private readonly DispatcherTimer _timer;
    private int _tickCount;

    private MacRuntime()
    {
        // TodoService seeds demo rows when no file exists; on a fresh Mac we start with an empty list.
        var todoFile = Path.Combine(AppPaths.DataDir, "todos.json");
        Todos = new TodoService();
        if (!File.Exists(todoFile)) Todos.Items.Clear();

        // Same for notes: the shared store seeds demo content when the file is missing.
        if (!File.Exists(Path.Combine(AppPaths.DataDir, "notes.json")))
            Endbar.UI.Widgets.NotesStore.I.Notes.Clear();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            Now = DateTime.Now;
            ClaudeUsage.I.Poll();
            OpenCodeGoUsage.I.Poll();
            ChatGptUsage.I.Poll();
            AntigravityUsage.I.Poll();

            // System readings are throttled: CPU and traffic every tick, memory rarely, battery
            // every 15 s so `pmset` is not spawned once a second.
            var sys = MacSystemService.I;
            sys.Poll();
            sys.PollNetwork();
            if ((_tickCount % 5) == 0) sys.PollMemory();
            if ((_tickCount % 15) == 0) sys.PollBattery();
            if ((_tickCount % 5) == 0) MacScreenTimeService.I.Poll();
            if ((_tickCount % 20) == 0) MacVolumeService.I.Poll();
            if ((_tickCount % 30) == 0) MacAppearanceService.I.Poll();
            if ((_tickCount % 20) == 0) MacWifiService.I.Poll();
            if ((_tickCount % 10) == 0) MacSystemDeepService.I.PollDisk();
            if ((_tickCount % 5) == 0) MacSystemDeepService.I.PollProcesses();
            if ((_tickCount % 30) == 0) MacSystemDeepService.I.PollThermal();
            if ((_tickCount % 60) == 0) MacSystemDeepService.I.PollFolders();
            if ((_tickCount % 300) == 0) MacAppsService.I.Refresh();
            if ((_tickCount % 5) == 0) MacAppsService.I.PollRunning();
            if ((_tickCount % 2) == 0) MacMediaService.I.Poll();
            _tickCount++;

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


