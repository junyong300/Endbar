using System.Windows;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Island;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>
/// Owns the island window and connects it to the app runtime: the 1 Hz refresh, the AI quota
/// watcher, the HUD triggers and the settings events.
/// </summary>
public sealed class IslandHost
{
    private static IslandHost? _instance;
    public static IslandHost? Current => _instance;

    private readonly IslandWindow _window;
    private readonly AiUsageWatcher _watcher;
    private int _lastVolume = -1;
    private int _lastBrightness = -1;
    private int _lastBattery = -1;
    private bool _lastCharging;
    private bool _lowBatteryShown;
    private DateTime _lastHud = DateTime.MinValue;

    public IslandWindow Window => _window;
    public IslandShell Shell => _window.Shell;

    public static IslandHost Start()
    {
        _instance?.Dispose();
        _instance = new IslandHost();
        return _instance;
    }

    private IslandHost()
    {
        SettingsStore.Load();
        Theme.Apply(SettingsStore.Current);

        _window = new IslandWindow();
        _watcher = AiUsageWatcher.I;
        _watcher.Enabled = SettingsStore.Current.UsageDropAlerts;
        _watcher.Threshold = Math.Max(0.2, SettingsStore.Current.UsageDropThreshold);

        IslandActions.Current = _window.Shell;
        _window.Shell.KeyboardWanted += () => _window.ActivateForInput();
        _watcher.Dropped += OnDropped;

        AppRuntime.I.Tick += OnTick;
        AppRuntime.I.Toggles.Changed += OnTogglesChanged;
        TimeHub.Changed += OnFocusChanged;

        _window.Show();
        _window.Deactivated += (_, _) => _window.ReleaseInputFocus();

    }

    private void OnDropped(UsageDrop drop)
    {
        try
        {
            _window.Show();
            _window.Shell.ShowUsageDrop(drop);
        }
        catch { }
    }

    private void OnTick()
    {
        try
        {
            _window.Shell.Tick();
            _watcher.Poll();
            WatchBattery();
        }
        catch { }
    }

    private void WatchBattery()
    {
        var settings = SettingsStore.Current;
        if (!settings.IslandHuds) return;
        var battery = AppRuntime.I.System.Battery;
        if (!battery.HasBattery) return;

        if (_lastBattery < 0)
        {
            _lastBattery = battery.Percent;
            _lastCharging = battery.Charging;
            return;
        }

        if (battery.Charging != _lastCharging)
        {
            _window.Shell.ShowHud(HudKind.Battery, battery.Percent, battery.Charging ? "charging · " + battery.Percent + "%" : battery.Percent + "%");
            _lastCharging = battery.Charging;
            _lastHud = DateTime.UtcNow;
        }
        else if (battery.Percent <= 20 && !battery.Charging && !_lowBatteryShown)
        {
            _lowBatteryShown = true;
            _window.Shell.ShowHud(HudKind.Battery, battery.Percent, battery.Percent + "% · plug in");
            _lastHud = DateTime.UtcNow;
        }
        else if (battery.Percent > 25 || battery.Charging)
        {
            _lowBatteryShown = false;
        }
        _lastBattery = battery.Percent;
    }

    private void OnTogglesChanged()
    {
        var settings = SettingsStore.Current;
        if (!settings.IslandHuds) return;
        if (DateTime.UtcNow - _lastHud < TimeSpan.FromMilliseconds(450)) return;

        var toggles = AppRuntime.I.Toggles;
        if (toggles.Volume != _lastVolume)
        {
            if (_lastVolume >= 0)
            {
                _window.Shell.ShowHud(HudKind.Volume, toggles.Muted ? 0 : toggles.Volume, toggles.Muted ? "muted" : null);
                _lastHud = DateTime.UtcNow;
            }
            _lastVolume = toggles.Volume;
        }
        if (toggles.Brightness is { } brightness && brightness != _lastBrightness)
        {
            if (_lastBrightness >= 0)
            {
                _window.Shell.ShowHud(HudKind.Brightness, brightness);
                _lastHud = DateTime.UtcNow;
            }
            _lastBrightness = brightness;
        }
    }

    private void OnFocusChanged()
    {
        if (!TimeHub.TimerFinished) return;
        _window.Shell.Toast("Timer done", "That's the timer");
    }

    /// <summary>--island-fake-drop: show a synthetic card so the animation can be checked live.</summary>
    public void ShowDemoDrop()
    {
        var reading = new UsageReading
        {
            Key = "claude/5h",
            Provider = "Claude",
            Brand = "claude",
            Window = "5h",
            Consumed = 45,
            Reset = "3h 10m",
            ValueText = "55% left",
            Shape = UsageShapes.Session
        };
        Shell.ShowUsageDrop(new UsageDrop
        {
            Reading = reading,
            FromConsumed = 38,
            ToConsumed = 45,
            FromDisplay = 62,
            ToDisplay = 55,
            Reset = false
        });
    }

    /// <summary>Diagnostics for the fake drop.</summary>
    private void LogDropState()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            try { App.Log($"demo drop: state mode={Shell.Mode} size={Shell.CurrentSize.Width:0}x{Shell.CurrentSize.Height:0} region={Shell.RegionSize}"); } catch { }
        };
        timer.Start();
    }

    /// <summary>True when the chosen style needs a different kind of window than the one showing.</summary>
    public bool NeedsNewWindow => IslandWindow.NeedsLayered(SettingsStore.Current.Style) != _window.IsLayered;

    /// <summary>Apply a settings change without restarting the app.</summary>
    public void Refresh()
    {
        var settings = SettingsStore.Current;
        _watcher.Enabled = settings.UsageDropAlerts;
        _watcher.Threshold = Math.Max(0.2, settings.UsageDropThreshold);
        Theme.Apply(settings);
        _window.Shell.ApplyStyle();
        _window.PositionWindow();
        _window.Shell.Tick();
    }

    public void Dispose()
    {
        try
        {
            AppRuntime.I.Tick -= OnTick;
            AppRuntime.I.Toggles.Changed -= OnTogglesChanged;
            TimeHub.Changed -= OnFocusChanged;
            _watcher.Dropped -= OnDropped;
            _window.Close();
        }
        catch { }
    }
}
