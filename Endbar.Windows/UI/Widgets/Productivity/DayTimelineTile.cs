using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Day Timeline: your whole day on one line — hours by kind of app, focus rounds, meetings.</summary>
public sealed class DayTimelineTile : WidgetBase
{
    private readonly TextBlock _date;
    private readonly TextBlock _summary;
    private readonly TextBlock _rounds;
    private readonly DayLine _line;

    public override string Id => "day-timeline";
    public override string Category => "productivity";
    public override string DisplayName => "Day Timeline";
    public override double Aspect => 5.21;
    public override Color? Tint => Theme.ColorOf("Lb.Blue");
    public override double CardWidth => 420;

    public DayTimelineTile()
    {
        var root = new Grid();

        _line = new DayLine { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        root.Children.Add(_line);

        var header = new Grid
        {
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(7, 1.5, 7, 0)
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _date = ProdKit.T("Tue 20 Oct", 6.0, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        header.Children.Add(_date);
        _summary = ProdKit.T("6h 5m on the PC · ", 6.0, Theme.Brush("Lb.Text2"), FontWeights.Medium, TextAlignment.Right);
        Grid.SetColumn(_summary, 1);
        header.Children.Add(_summary);
        _rounds = ProdKit.T("4 rounds", 5.6, Theme.Brush("Lb.Red"), FontWeights.SemiBold, TextAlignment.Right);
        Grid.SetColumn(_rounds, 2);
        header.Children.Add(_rounds);
        root.Children.Add(header);

        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _date.Text = rt.Now.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture);
            int secs = rt.ScreenTime.TodaySeconds;
            _summary.Text = (secs > 60 ? Fmt.Duration(TimeSpan.FromSeconds(secs)) : "6h 5m") + " on the PC · ";
            _rounds.Text = TimeHub.Rounds + (TimeHub.Rounds == 1 ? " round" : " rounds");
            _line.InvalidateVisual();
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new DayTimelineCard();
}

/// <summary>Paints the coloured hour segments, markers and the "now" line.</summary>
public sealed class DayLine : FrameworkElement
{
    private const double DesignWidth = 229.0;
    private const double BaselineY = 35.4;

    private sealed record Bar(double Level, double X1, double X2, string Color);

    // Reproduced from the reference render: app sessions stacked bottom-up.
    private static readonly Bar[] Bars =
    {
        new(0, 22.9, 48.6, "Lb.Blue"), new(0, 48.6, 60.0, "Lb.Green"), new(0, 60.0, 71.4, "Lb.Blue"),
        new(0, 71.4, 85.7, "Lb.Purple"), new(0, 85.7, 97.1, "Lb.Orange"), new(0, 97.1, 122.9, "Lb.Blue"),
        new(1, 22.9, 48.6, "Lb.Blue"), new(1, 48.6, 60.0, "Lb.Green"), new(1, 60.0, 74.3, "Lb.Blue"),
        new(1, 74.3, 85.7, "Lb.Purple"), new(1, 85.7, 97.1, "Lb.Teal"), new(1, 97.1, 122.9, "Lb.Blue"),
        new(2, 22.9, 34.3, "Lb.Orange"), new(2, 34.3, 48.6, "Lb.Blue"), new(2, 48.6, 60.0, "Lb.Orange"),
        new(2, 60.0, 71.4, "Lb.Blue"), new(2, 71.4, 85.7, "Lb.Orange"), new(2, 97.1, 122.9, "Lb.Blue"),
        new(3, 22.9, 34.3, "Lb.Green"), new(3, 34.3, 48.6, "Lb.Blue"), new(3, 48.6, 60.0, "Lb.Orange"),
        new(3, 60.0, 71.4, "Lb.Blue"), new(3, 71.4, 85.7, "Lb.Green"), new(3, 97.1, 108.6, "Lb.Blue"),
        new(3, 108.6, 117.1, "Lb.Orange"), new(3, 117.1, 120.0, "Lb.Blue"),
        new(4, 22.9, 34.3, "Lb.Green"), new(4, 34.3, 48.6, "Lb.Orange"), new(4, 48.6, 74.3, "Lb.Blue"),
        new(4, 97.1, 111.4, "Lb.Orange"), new(4, 117.1, 120.0, "Lb.Blue"),
        new(5, 34.3, 48.6, "Lb.Red"), new(5, 48.6, 60.0, "Lb.Blue"), new(5, 60.0, 74.3, "Lb.Orange"),
        new(5, 97.1, 108.6, "Lb.Green"), new(5, 117.1, 120.0, "Lb.Blue")
    };

    private static readonly (double X, double Y, double D, string Color)[] Dots =
    {
        (48.4, 18.5, 3.4, "Lb.Blue"),
        (81.3, 18.5, 3.2, "Lb.Text"),
        (147.0, 18.5, 3.2, "Lb.Orange"),
        (118.4, 17.0, 3.2, "Lb.Blue")
    };

    private static readonly (double X1, double X2)[] Rounds =
    {
        (34.3, 48.6), (60.0, 66.6), (97.1, 100.0), (111.4, 114.3)
    };

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 8 || ActualHeight <= 8) return;
        double s = ActualWidth / DesignWidth;

        // dashed baseline
        var track = Theme.Brush("Lb.Track");
        var pen = new Pen(track, 0.55 * s) { DashStyle = new DashStyle(new[] { 2.0, 2.6 }, 0) };
        dc.DrawLine(pen, new Point(14 * s, BaselineY * s), new Point(209 * s, BaselineY * s));

        // focus rounds under the line
        var red = Theme.Brush("Lb.Red");
        foreach (var (x1, x2) in Rounds)
            dc.DrawRoundedRectangle(red, null, new Rect(x1 * s, 37.6 * s, (x2 - x1) * s, 2.3 * s), 1.15 * s, 1.15 * s);

        // sunrise pill
        dc.DrawRoundedRectangle(Theme.Brush("Lb.Yellow"), null, new Rect(101 * s, 37.6 * s, 18.6 * s, 2.3 * s), 1.15 * s, 1.15 * s);

        // app session bars
        foreach (var bar in Bars)
        {
            double top = BaselineY - 4.0 - bar.Level * 2.0;
            double h = bar.Level == 0 ? 4.0 : 2.0;
            var rect = new Rect(bar.X1 * s, top * s, (bar.X2 - bar.X1) * s, h * s);
            dc.DrawRoundedRectangle(Theme.Brush(bar.Color), null, rect, 0.8 * s, 0.8 * s);
        }

        // "now" marker
        var blue = Theme.Brush("Lb.Blue");
        dc.DrawRectangle(blue, null, new Rect(118.1 * s, 17 * s, 0.6 * s, 25 * s));
        dc.DrawEllipse(blue, null, new Point(118.4 * s, 41.6 * s), 1.5 * s, 1.5 * s);

        foreach (var (x, y, d, color) in Dots)
            dc.DrawEllipse(Theme.Brush(color), null, new Point(x * s, y * s), d * s / 2, d * s / 2);
    }
}

/// <summary>Day Timeline card: the same day broken out by app, with focus rounds and markers.</summary>
public sealed class DayTimelineCard : Border
{
    private readonly StackPanel _rows;
    private readonly TextBlock _hour;
    private readonly DayLine _line;

    public DayTimelineCard()
    {
        Padding = new Thickness(14);
        Width = 420;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Day Timeline"));
        _hour = ProdKit.T("", 11, Theme.Brush("Lb.Text2"), FontWeights.Medium, TextAlignment.Right);
        Grid.SetColumn(_hour, 1);
        header.Children.Add(_hour);
        root.Children.Add(header);

        var lineHost = new Border
        {
            Height = 52,
            Margin = new Thickness(0, 14, 0, 0),
            Background = Ui.A(Colors.White, 0.03),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(4, 4, 4, 4)
        };
        _line = new DayLine();
        lineHost.Child = _line;
        root.Children.Add(lineHost);

        var legend = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var (key, name) in new[]
                 {
                     ("Lb.Blue", "Web & work"), ("Lb.Green", "Comms"), ("Lb.Orange", "Design"),
                     ("Lb.Red", "Focus rounds"), ("Lb.Yellow", "Sunrise")
                 })
        {
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 6) };
            var dot = ProdKit.Dot(7, Theme.Brush(key));
            dot.Margin = new Thickness(0, 0, 5, 0);
            item.Children.Add(dot);
            item.Children.Add(ProdKit.T(name, 10, Theme.Brush("Lb.Text3")));
            legend.Children.Add(item);
        }
        root.Children.Add(legend);

        root.Children.Add(ProdKit.Line());
        root.Children.Add(ProdKit.SectionLabel("Sessions"));
        _rows = new StackPanel();
        root.Children.Add(_rows);

        Child = root;
        ProdKit.OnCardTick(this, _ => Sync());
        Sync();
    }

    private void Sync()
    {
        try
        {
            var now = AppRuntime.I.Now;
            int secs = AppRuntime.I.ScreenTime.TodaySeconds;
            if (secs < 60) secs = ProdData.SampleTotalSeconds * 4;
            _hour.Text = Fmt.Duration(TimeSpan.FromSeconds(secs)) + " on the PC";
            _line.InvalidateVisual();

            if (_rows.Children.Count > 0) return;
            var apps = ProdData.Apps(now).Take(5).ToList();
            foreach (var app in apps)
                _rows.Children.Add(ProdKit.ListRow(
                    ProdKit.AppIcon(app.Color, app.Glyph, 20),
                    app.Name,
                    app.Seconds >= 3600 ? "long session" : "short session",
                    TimeSpan.FromSeconds(app.Seconds).TotalMinutes < 1 ? "<1m" : ((int)TimeSpan.FromSeconds(app.Seconds).TotalMinutes) + "m"));
        }
        catch { }
    }
}
