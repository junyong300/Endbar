using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Stopwatch: start, pause and lap from the bar; the card keeps every lap.</summary>
public sealed class StopwatchTile : WidgetBase
{
    private readonly TextBlock _time;
    private readonly ProdKit.IconButton _play;

    public override string Id => "stopwatch";
    public override string Category => "productivity";
    public override string DisplayName => "Stopwatch";
    public override double Aspect => 3.14;
    public override Color? Tint => Theme.ColorOf("Lb.Orange");
    public override double CardWidth => 340;

    public StopwatchTile()
    {
        var orange = Theme.Brush("Lb.Orange");
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        left.Children.Add(ProdKit.T("Stopwatch", 8.4, orange, FontWeights.SemiBold));
        _time = ProdKit.Num("0:00", 18, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        left.Children.Add(_time);
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);

        _play = new ProdKit.IconButton(23.5, orange, ProdKit.Play(9, Brushes.White));
        _play.Margin = new Thickness(0, 0, 9, 0);
        ProdKit.Tap(_play, () => TimeHub.SwToggle(AppRuntime.I.Now));
        Grid.SetColumn(_play, 1);
        grid.Children.Add(_play);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _time.Text = TimeHub.StopwatchText(TimeHub.SwElapsed(rt.Now).TotalSeconds, TimeHub.SwRunning);
            _play.Glyph(TimeHub.SwRunning ? ProdKit.Pause(8, Brushes.White) : ProdKit.Play(8, Brushes.White));
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new StopwatchCard();
}

/// <summary>Stopwatch card: big elapsed time, controls and the lap list.</summary>
public sealed class StopwatchCard : Border
{
    private readonly TextBlock _time;
    private readonly TextBlock _startLabel;
    private readonly Border _start;
    private readonly StackPanel _laps;
    private readonly TextBlock _empty;

    public StopwatchCard()
    {
        Padding = new Thickness(14);
        Width = 340;
        var root = new StackPanel();

        root.Children.Add(ProdKit.CardTitle("Stopwatch"));

        var row = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _time = ProdKit.Num("0:00.0", 40, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        row.Children.Add(_time);
        _startLabel = ProdKit.T("Start", 11.5, Brushes.White, FontWeights.SemiBold, TextAlignment.Center);
        _start = new Border
        {
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(18, 7, 18, 7),
            Background = Theme.Brush("Lb.Orange"),
            Child = _startLabel,
            Cursor = System.Windows.Input.Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        _start.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            TimeHub.SwToggle(AppRuntime.I.Now);
            Sync();
        };
        Grid.SetColumn(_start, 1);
        row.Children.Add(_start);
        root.Children.Add(row);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var lap = ProdKit.PillButton("Lap", () => { TimeHub.SwLap(AppRuntime.I.Now); Sync(); });
        lap.Margin = new Thickness(0, 0, 6, 0);
        var reset = ProdKit.PillButton("Reset", () => { TimeHub.SwReset(); Sync(); });
        actions.Children.Add(lap);
        actions.Children.Add(reset);
        root.Children.Add(actions);

        root.Children.Add(ProdKit.Line());
        root.Children.Add(ProdKit.SectionLabel("Laps"));
        _empty = ProdKit.T("No laps yet — press Lap while running.", 11, Theme.Brush("Lb.Text3"));
        root.Children.Add(_empty);
        _laps = new StackPanel();
        root.Children.Add(_laps);

        Child = root;
        ProdKit.OnCardTick(this, _ => Sync());
        Sync();
    }

    private void Sync()
    {
        try
        {
            var now = AppRuntime.I.Now;
            _time.Text = TimeHub.StopwatchText(TimeHub.SwElapsed(now).TotalSeconds, TimeHub.SwRunning);
            _startLabel.Text = TimeHub.SwRunning ? "Pause" : "Start";
            _start.Background = TimeHub.SwRunning ? Ui.A(Colors.White, 0.14) : Theme.Brush("Lb.Orange");

            var laps = TimeHub.Laps;
            _empty.Visibility = laps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_laps.Children.Count != laps.Count) Rebuild(laps);
            else UpdateTimes(laps);
        }
        catch { }
    }

    private void Rebuild(List<TimeSpan> laps)
    {
        _laps.Children.Clear();
        for (int i = 0; i < laps.Count; i++)
        {
            var g = new Grid { Height = 30 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = ProdKit.T($"Lap {laps.Count - i}", 12, Theme.Brush("Lb.Text2"));
            g.Children.Add(name);
            var split = ProdKit.T("", 12, Theme.Brush("Lb.Text3"), null, TextAlignment.Right);
            split.MinWidth = 52;
            Grid.SetColumn(split, 1);
            g.Children.Add(split);
            var total = ProdKit.Num("", 12, Theme.Brush("Lb.Text"));
            total.MinWidth = 58;
            total.TextAlignment = TextAlignment.Right;
            total.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(total, 2);
            g.Children.Add(total);
            _laps.Children.Add(g);
        }
        UpdateTimes(laps);
    }

    private void UpdateTimes(List<TimeSpan> laps)
    {
        for (int i = 0; i < laps.Count && i < _laps.Children.Count; i++)
        {
            if (_laps.Children[i] is not Grid g || g.Children.Count < 3) continue;
            var total = laps[i];
            var prev = i + 1 < laps.Count ? laps[i + 1] : TimeSpan.Zero;
            if (g.Children[1] is TextBlock split) split.Text = "+" + Format(total - prev);
            if (g.Children[2] is TextBlock tot) tot.Text = Format(total);
        }
    }

    private static string Format(TimeSpan t) => TimeHub.StopwatchText(t.TotalSeconds, true);
}
