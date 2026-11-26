using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Countdown timer with presets in its popover.</summary>
public sealed class TimerWidget : MacWidget
{
    private readonly CountdownState _state = new();
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;
    private DateTime _last = DateTime.UtcNow;

    public override string Id => "timer";
    public override string Category => "productivity";
    public override string DisplayName => "Timer";
    public override double Aspect => 1.85;

    public TimerWidget()
    {
        _value = MacUi.Number("05:00", 13.5, Res("Lb.Text"));
        _sub = MacUi.Text("timer", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#FF9F0A") };
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        stack.Children.Add(_sub);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        var now = DateTime.UtcNow;
        var delta = now - _last;
        _last = now;
        if (_state.Tick(delta) || _state.Running) Update();
        else Update();
    }

    private void Update()
    {
        _value.Text = CountdownText(_state.Remaining);
        _meter.Value = _state.Progress;
        _sub.Text = _state.Running ? "running" : _state.Finished ? "done" : "paused";
        _value.Foreground = _state.Finished ? MacUi.FromHex("#FF9F0A") : Res("Lb.Text");
    }

    internal static string CountdownText(TimeSpan value)
    {
        if (value < TimeSpan.Zero) value = TimeSpan.Zero;
        return value.TotalHours >= 1
            ? ((int)value.TotalHours) + value.ToString(@"\:mm\:ss")
            : value.ToString(@"mm\:ss");
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 260 };
        root.Children.Add(MacUi.Text("Timer", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var display = MacUi.Number(CountdownText(_state.Remaining), 26, Res("Lb.Text"));
        display.HorizontalAlignment = HorizontalAlignment.Center;
        root.Children.Add(display);

        var presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var minutes in new[] { 1, 5, 10, 25, 50 })
        {
            presets.Children.Add(MacUi.Flat(minutes + "m", () =>
            {
                _state.Set(TimeSpan.FromMinutes(minutes));
                display.Text = CountdownText(_state.Remaining);
                Update();
            }, 10.5));
        }
        root.Children.Add(presets);

        var toggle = MacUi.Flat("Start", () =>
        {
            if (_state.Running) _state.Pause();
            else _state.Start();
            Update();
        });
        var reset = MacUi.Flat("Reset", () =>
        {
            _state.Reset();
            display.Text = CountdownText(_state.Remaining);
            Update();
        });
        root.Children.Add(MacUi.Row(8, toggle, reset));

        MacRuntime.I.Tick += CardTick;
        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };

        void CardTick()
        {
            display.Text = CountdownText(_state.Remaining);
        }
    }
}

/// <summary>Stopwatch with lap support.</summary>
public sealed class StopwatchWidget : MacWidget
{
    private readonly StopwatchState _state = new();
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private DateTime _last = DateTime.UtcNow;

    public override string Id => "stopwatch";
    public override string Category => "productivity";
    public override string DisplayName => "Stopwatch";
    public override double Aspect => 2.0;

    public StopwatchWidget()
    {
        _value = MacUi.Number("00:00.00", 12.5, Res("Lb.Text"));
        _sub = MacUi.Text("stopped", 8.2, Res("Lb.Text3"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_sub);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        var now = DateTime.UtcNow;
        var delta = now - _last;
        _last = now;
        _state.Tick(delta);
        Update();
    }

    private void Update()
    {
        _value.Text = StopwatchState.Format(_state.Elapsed);
        _value.FontFamily = MacUi.NumFont;
        _sub.Text = _state.Running ? "running" : _state.Elapsed > TimeSpan.Zero ? "paused" : "stopped";
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 240 };
        root.Children.Add(MacUi.Text("Stopwatch", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var display = MacUi.Number(StopwatchState.Format(_state.Elapsed), 24, Res("Lb.Text"));
        display.HorizontalAlignment = HorizontalAlignment.Center;
        root.Children.Add(display);

        var toggle = MacUi.Flat("Start", () =>
        {
            _state.Toggle();
            Update();
        });
        var lap = MacUi.Flat("Lap", () => { _state.Lap(); Update(); });
        var reset = MacUi.Flat("Reset", () => { _state.Reset(); Update(); });
        root.Children.Add(MacUi.Row(8, toggle, lap, reset));

        var laps = new StackPanel { Spacing = 3 };
        root.Children.Add(laps);
        void BuildLaps()
        {
            laps.Children.Clear();
            var items = _state.Laps.ToList();
            for (var i = 0; i < items.Count; i++)
            {
                laps.Children.Add(MacUi.Row(8,
                    MacUi.Text("Lap " + (i + 1), 10, Res("Lb.Text3")),
                    MacUi.Number(StopwatchState.Format(items[i]), 10.5, Res("Lb.Text2"))));
            }
        }
        BuildLaps();

        MacRuntime.I.Tick += () =>
        {
            display.Text = StopwatchState.Format(_state.Elapsed);
        };
        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}

/// <summary>Focus sessions: 25 minutes of work, 5 minutes of break.</summary>
public sealed class PomodoroWidget : MacWidget
{
    private readonly PomodoroState _state = new();
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;
    private DateTime _last = DateTime.UtcNow;

    public override string Id => "pomodoro";
    public override string Category => "productivity";
    public override string DisplayName => "Pomodoro";
    public override double Aspect => 1.85;

    public PomodoroWidget()
    {
        _value = MacUi.Number("25:00", 13.5, Res("Lb.Text"));
        _sub = MacUi.Text("focus", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#FF453A") };
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        stack.Children.Add(_sub);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        var now = DateTime.UtcNow;
        var delta = now - _last;
        _last = now;
        _state.Tick(delta);
        Update();
    }

    private void Update()
    {
        _value.Text = TimerWidget.CountdownText(_state.Remaining);
        _meter.Value = _state.Progress;
        _meter.FillBrush = _state.OnBreak ? MacUi.FromHex("#30D158") : MacUi.FromHex("#FF453A");
        _sub.Text = (_state.OnBreak ? "break" : "focus") + (_state.Running ? " · running" : "");
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 250 };
        root.Children.Add(MacUi.Text("Pomodoro", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var display = MacUi.Number(TimerWidget.CountdownText(_state.Remaining), 26, Res("Lb.Text"));
        display.HorizontalAlignment = HorizontalAlignment.Center;
        var phase = MacUi.Text("Focus session", 11, Res("Lb.Text3"));
        phase.HorizontalAlignment = HorizontalAlignment.Center;
        root.Children.Add(display);
        root.Children.Add(phase);

        var toggle = MacUi.Flat("Start", () =>
        {
            if (_state.Running) _state.Pause();
            else _state.Start();
            Update();
        });
        var reset = MacUi.Flat("Reset", () => { _state.Reset(); Update(); });
        root.Children.Add(MacUi.Row(8, toggle, reset));
        root.Children.Add(MacUi.Text("Completed today: " + _state.Completed, 10.5, Res("Lb.Text3")));

        MacRuntime.I.Tick += () =>
        {
            display.Text = TimerWidget.CountdownText(_state.Remaining);
            phase.Text = (_state.OnBreak ? "Break" : "Focus session") + " · " + _state.Completed + " done";
        };
        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}
