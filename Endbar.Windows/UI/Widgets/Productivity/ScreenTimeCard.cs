using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Screen Time card: today's measured foreground app time.</summary>
public sealed class ScreenTimeCard : Border
{
    private readonly ProdKit.Segmented _mode;
    private readonly ProdKit.Segmented _kind;
    private readonly TextBlock _period;
    private readonly TextBlock _total;
    private readonly TextBlock _delta;
    private readonly HourlyChart _chart;
    private readonly StackPanel _apps;
    private readonly TextBlock _longest;
    private readonly TextBlock _switches;
    private readonly TextBlock _firstUse;


    public ScreenTimeCard()
    {
        Padding = new Thickness(14);
        Width = 440;
        var root = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(ProdKit.CardTitle("Screen Time"));
        _mode = new ProdKit.Segmented(new[] { "Day" }, 0);
        _mode.Select(0);
        Grid.SetColumn(_mode, 1);
        header.Children.Add(_mode);
        root.Children.Add(header);

        _period = ProdKit.T("Today", 10.5, Theme.Brush("Lb.Text3"), FontWeights.Medium);
        _period.Margin = new Thickness(0, 14, 0, 0);
        root.Children.Add(_period);
        _total = ProdKit.Num("2h 30m", 30, Theme.Brush("Lb.Text"));
        _total.FontFamily = Ui.NumFont;
        root.Children.Add(_total);
        _delta = ProdKit.T("", 10.5, Theme.Brush("Lb.Text3"));
        _delta.Margin = new Thickness(0, 1, 0, 0);
        root.Children.Add(_delta);

        _chart = new HourlyChart
        {
            Height = 132,
            Margin = new Thickness(0, 12, 0, 0)
        };
        root.Children.Add(_chart);

        var usedHeader = new Grid { Margin = new Thickness(0, 10, 0, 6) };
        usedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        usedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var mostUsed = ProdKit.SectionLabel("Most used");
        mostUsed.Margin = new Thickness(0);
        usedHeader.Children.Add(mostUsed);
        _kind = new ProdKit.Segmented(new[] { "Apps" }, 0, 22);
        _kind.Select(0);
        _kind.Selected += _ => Sync();
        Grid.SetColumn(_kind, 1);
        usedHeader.Children.Add(_kind);
        root.Children.Add(usedHeader);

        _apps = new StackPanel();
        root.Children.Add(_apps);

        root.Children.Add(ProdKit.Line());
        var stats = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 0) };
        stats.Children.Add(Stat("Longest focus", out _longest));
        stats.Children.Add(Stat("App switches", out _switches));
        stats.Children.Add(Stat("First use", out _firstUse));
        root.Children.Add(stats);

        root.Children.Add(ProdKit.Line());
        var foot = new Grid();
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foot.Children.Add(ProdKit.T("Daily summary", 11.5, Theme.Brush("Lb.Text2")));
        var time = ProdKit.T("9:30 PM", 11.5, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        time.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(time, 1);
        foot.Children.Add(time);
        var toggle = new Border
        {
            Width = 30,
            Height = 17,
            CornerRadius = new CornerRadius(9),
            Background = Theme.Brush("Lb.Green"),
            VerticalAlignment = VerticalAlignment.Center
        };
        var knob = new Border
        {
            Width = 13,
            Height = 13,
            CornerRadius = new CornerRadius(6.5),
            Background = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 2, 0)
        };
        toggle.Child = knob;
        Grid.SetColumn(toggle, 2);
        foot.Children.Add(toggle);
        root.Children.Add(foot);

        Child = root;
        ProdKit.OnCardTick(this, _ =>
        {
            var now = DateTime.Now;
            if (now.Minute == _builtMinute) return;
            _builtMinute = now.Minute;
            Sync();
        });
        Sync();
    }

    private int _builtMinute = -1;

    private static FrameworkElement Stat(string label, out TextBlock value)
    {
        var col = new StackPanel();
        var lab = ProdKit.T(label, 9.5, Theme.Brush("Lb.Text3"));
        value = ProdKit.Num("–", 14, Theme.Brush("Lb.Text"));
        value.FontFamily = Ui.NumFont;
        value.Margin = new Thickness(0, 2, 0, 0);
        col.Children.Add(lab);
        col.Children.Add(value);
        return col;
    }

    private void Sync()
    {
        try
        {
            var now = AppRuntime.I.Now;
            double totalSeconds = AppRuntime.I.ScreenTime.TodaySeconds;
            var (vals, labels, _) = ProdData.Hourly(now);
            _period.Text = "Today";
            _chart.Values = vals;
            _chart.Labels = labels;
            _chart.MaxValue = Math.Max(0.5, vals.Max());
            _chart.InvalidateVisual();
            _total.Text = FormatTotal(totalSeconds);
            _delta.Text = "Measured on this device today";
            _delta.Foreground = Theme.Brush("Lb.Text3");

            var apps = ProdData.Apps(now);
            var list = apps.Select(a => (a.Name, a.Glyph, a.Seconds, a.Color)).ToList();
            double listTotal = Math.Max(1, list.Sum(a => a.Seconds));
            _apps.Children.Clear();
            foreach (var app in list.Take(7))
            {
                double pct = app.Seconds * 100.0 / listTotal;
                string pctText = pct < 1 ? "<1%" : Math.Round(pct) + "%";
                var row = ProdKit.ListRow(
                    ProdKit.AppIcon(app.Color, app.Glyph, 20),
                    app.Name,
                    "today",
                    FormatMinutes(app.Seconds),
                    pctText);
                row.Margin = new Thickness(0, 2, 0, 2);
                _apps.Children.Add(row);
            }

            _longest.Text = "—";
            _switches.Text = "—";
            _firstUse.Text = "—";
        }
        catch { }
    }

    private static string FormatTotal(double seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m";
        return t.Minutes + "m";
    }

    private static string FormatMinutes(int seconds)
    {
        if (seconds < 60) return "<1m";
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1) return t.Minutes == 0 ? $"{(int)t.TotalHours}h" : $"{(int)t.TotalHours}h {t.Minutes:00}m";
        return t.Minutes + "m";
    }
}
