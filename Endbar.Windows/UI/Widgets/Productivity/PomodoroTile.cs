using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Pomodoro tile: red-bordered focus rounds you start and skip from the dock.</summary>
public sealed class PomodoroTile : WidgetBase
{
    private readonly TextBlock _phase;
    private readonly TextBlock _round;
    private readonly TextBlock _time;
    private readonly ProdKit.IconButton _play;
    private readonly Border _frame;
    private bool _wasBreak;

    public override string Id => "pomodoro";
    public override string Category => "productivity";
    public override string DisplayName => "Pomodoro";
    public override double Aspect => 3.16;
    public override Color? Tint => Theme.ColorOf("Lb.Red");
    public override double CardWidth => 340;

    public PomodoroTile()
    {
        var red = Theme.Brush("Lb.Red");
        _frame = new Border
        {
            Margin = new Thickness(1.5),
            CornerRadius = new CornerRadius(9.5),
            BorderBrush = red,
            BorderThickness = new Thickness(1.4),
            Background = Brushes.Transparent
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
        var head = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _phase = ProdKit.T("Focus", 8.2, red, FontWeights.SemiBold);
        _round = ProdKit.T("1/4", 6.6, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _round.Margin = new Thickness(4, 1.2, 0, 0);
        head.Children.Add(_phase);
        head.Children.Add(_round);
        _time = ProdKit.Num("25:00", 18, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        _time.Margin = new Thickness(0, -1, 0, 0);
        left.Children.Add(head);
        left.Children.Add(_time);
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        var skip = new ProdKit.IconButton(18, Ui.A(Colors.White, 0.10), ProdKit.Skip(7.6, Theme.Brush("Lb.Text")));
        skip.Margin = new Thickness(0, 0, 4.5, 0);
        ProdKit.Tap(skip, () => TimeHub.PomoSkip(AppRuntime.I.Now));
        _play = new ProdKit.IconButton(22.5, red, ProdKit.Play(9, Brushes.White));
        ProdKit.Tap(_play, () => TimeHub.PomoToggle(AppRuntime.I.Now));
        buttons.Children.Add(skip);
        buttons.Children.Add(_play);
        Grid.SetColumn(buttons, 1);
        grid.Children.Add(buttons);

        _frame.Child = grid;
        Content = _frame;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            TimeHub.Sync(rt.Now);
            bool brk = TimeHub.OnBreak;
            if (brk != _wasBreak)
            {
                _wasBreak = brk;
                var brush = brk ? Theme.Brush("Lb.Green") : Theme.Brush("Lb.Red");
                _frame.BorderBrush = brush;
                _phase.Foreground = brush;
                _play.Background = brush;
            }
            _phase.Text = brk ? "Break" : "Focus";
            _round.Text = $"{TimeHub.Round}/{TimeHub.Rounds}";
            _time.Text = TimeHub.MMSS(TimeHub.PomoLeft(rt.Now));
            bool running = TimeHub.PomoRunning;
            _play.Glyph(running ? ProdKit.Pause(8.4, Brushes.White) : ProdKit.Play(8.4, Brushes.White));
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new PomodoroCard();
}

/// <summary>Pomodoro card: timer, controls, round list and length editors.</summary>
public sealed class PomodoroCard : Border
{
    private readonly TextBlock _time;
    private readonly TextBlock _status;
    private readonly TextBlock _startLabel;
    private readonly Border _start;
    private readonly StackPanel _roundList;
    private readonly ProdKit.Stepper _focus, _break, _rounds;
    private readonly TextBlock _phase;

    public PomodoroCard()
    {
        Padding = new Thickness(14);
        Width = 340;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Pomodoro"));
        _status = ProdKit.T($"Focus {TimeHub.Round}/{TimeHub.Rounds}", 11, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        Grid.SetColumn(_status, 1);
        header.Children.Add(_status);
        root.Children.Add(header);

        var timerRow = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        timerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        timerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _time = ProdKit.Num("25:00", 42, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        timerRow.Children.Add(_time);
        var ctrl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var reset = ProdKit.PillButton("Reset", () => { TimeHub.PomoReset(); Sync(); });
        reset.Margin = new Thickness(0, 0, 6, 0);
        var skip = ProdKit.PillButton("Skip", () => { TimeHub.PomoSkip(AppRuntime.I.Now); Sync(); });
        skip.Margin = new Thickness(0, 0, 6, 0);
        _startLabel = ProdKit.T("Start", 11.5, Brushes.White, FontWeights.SemiBold, TextAlignment.Center);
        _startLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _start = new Border
        {
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(14, 5, 14, 5),
            Background = Theme.Brush("Lb.Red"),
            Child = _startLabel,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        _start.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            TimeHub.PomoToggle(AppRuntime.I.Now);
            Sync();
        };
        ctrl.Children.Add(reset);
        ctrl.Children.Add(skip);
        ctrl.Children.Add(_start);
        Grid.SetColumn(ctrl, 1);
        timerRow.Children.Add(ctrl);
        root.Children.Add(timerRow);

        _phase = ProdKit.T("Stay on one thing for 25 minutes.", 11, Theme.Brush("Lb.Text3"));
        _phase.Margin = new Thickness(0, 2, 0, 0);
        root.Children.Add(_phase);

        root.Children.Add(ProdKit.Line());

        root.Children.Add(ProdKit.SectionLabel("Length"));
        _focus = new ProdKit.Stepper("Focus", TimeHub.FocusMinutes, 1, 120, 5, "min");
        _break = new ProdKit.Stepper("Break", TimeHub.BreakMinutes, 1, 60, 1, "min");
        _rounds = new ProdKit.Stepper("Rounds", TimeHub.Rounds, 1, 12, 1, "");
        _focus.Margin = new Thickness(0, 0, 0, 4);
        _break.Margin = new Thickness(0, 0, 0, 4);
        _focus.ValueChanged += _ => ApplyLengths();
        _break.ValueChanged += _ => ApplyLengths();
        _rounds.ValueChanged += _ => ApplyLengths();
        root.Children.Add(_focus);
        root.Children.Add(_break);
        root.Children.Add(_rounds);

        root.Children.Add(ProdKit.Line());
        root.Children.Add(ProdKit.SectionLabel("Rounds"));
        _roundList = new StackPanel();
        root.Children.Add(_roundList);

        Child = root;
        ProdKit.OnCardTick(this, _ => Sync());
        Sync();
    }

    private void ApplyLengths()
    {
        TimeHub.PomoSetLengths(_focus.Value, _break.Value, _rounds.Value);
        Sync();
    }

    private void Sync()
    {
        try
        {
            var now = AppRuntime.I.Now;
            TimeHub.Sync(now);
            _time.Text = TimeHub.MMSS(TimeHub.PomoLeft(now));
            _status.Text = $"{(TimeHub.OnBreak ? "Break" : "Focus")} {TimeHub.Round}/{TimeHub.Rounds}";
            _startLabel.Text = TimeHub.PomoRunning ? "Pause" : "Start";
            _start.Background = TimeHub.PomoRunning
                ? Ui.A(Colors.White, 0.14)
                : TimeHub.OnBreak ? Theme.Brush("Lb.Green") : Theme.Brush("Lb.Red");
            _phase.Text = TimeHub.OnBreak
                ? "Break — stand up, look away from the screen."
                : $"Stay on one thing for {TimeHub.FocusMinutes} minutes.";

            _roundList.Children.Clear();
            for (int i = 1; i <= TimeHub.Rounds; i++)
            {
                bool done = i < TimeHub.Round || (i == TimeHub.Round && TimeHub.OnBreak);
                bool active = i == TimeHub.Round && !TimeHub.OnBreak;
                var row = new Grid { Height = 28 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var dot = new Border
                {
                    Width = 14,
                    Height = 14,
                    CornerRadius = new CornerRadius(7),
                    Background = done ? Theme.Brush("Lb.Green") : active ? Theme.Brush("Lb.Red") : Ui.A(Colors.White, 0.10),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 9, 0)
                };
                if (done)
                    dot.Child = ProdKit.Shape(ProdKit.CheckData, 8, 8, Brushes.White);
                row.Children.Add(dot);
                var label = ProdKit.T($"Focus {i}", 12, active ? Theme.Brush("Lb.Text") : Theme.Brush("Lb.Text2"),
                    active ? FontWeights.SemiBold : FontWeights.Normal);
                Grid.SetColumn(label, 1);
                row.Children.Add(label);
                var len = ProdKit.T($"{TimeHub.FocusMinutes} min", 11, Theme.Brush("Lb.Text3"), null, TextAlignment.Right);
                Grid.SetColumn(len, 2);
                row.Children.Add(len);
                _roundList.Children.Add(row);
            }
        }
        catch { }
    }
}
