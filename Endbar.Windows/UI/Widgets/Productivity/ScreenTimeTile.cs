using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Screen Time: today's time in front of the PC, with the hour-by-hour mini chart.</summary>
public sealed class ScreenTimeTile : WidgetBase
{
    private readonly TextBlock _value;
    private readonly MiniBars _bars;

    public override string Id => "screen-time";
    public override string Category => "productivity";
    public override string DisplayName => "Screen Time";
    public override double Aspect => 3.71;
    public override Color? Tint => Theme.ColorOf("Lb.Blue");
    public override double CardWidth => 440;

    public ScreenTimeTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var watch = ScreenWatch(20);
        watch.Margin = new Thickness(12.5, 0, 0, 0);
        watch.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(watch, 0);
        root.Children.Add(watch);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 4, 0) };
        col.Children.Add(ProdKit.Label("Screen Time", 8.0));
        _value = ProdKit.Num("1h 38m", 15.5, Theme.Brush("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.Margin = new Thickness(0, -1, 0, 0);
        col.Children.Add(_value);
        Grid.SetColumn(col, 1);
        root.Children.Add(col);

        var barsHost = new Grid { Width = 46, Height = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        var rule = new DashRule
        {
            Stroke = Theme.Brush("Lb.Track"),
            Dash = 1.2,
            Gap = 2.0,
            Thickness = 0.5,
            VerticalAlignment = VerticalAlignment.Bottom,
            Height = 2,
            Margin = new Thickness(0, 0, 0, 2)
        };
        barsHost.Children.Add(rule);
        _bars = new MiniBars
        {
            Values = new List<double> { 12, 4, 0, 3, 10, 6 },
            Brush = Theme.Brush("Lb.Blue"),
            Width = 22,
            Height = 14,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 2)
        };
        barsHost.Children.Add(_bars);
        Grid.SetColumn(barsHost, 2);
        root.Children.Add(barsHost);

        Content = root;
    }

    /// <summary>Blue smartwatch glyph.</summary>
    public static FrameworkElement ScreenWatch(double height)
    {
        double scale = height / 20.0;
        var g = new Grid { Width = 16 * scale, Height = height };
        var body = new Border
        {
            Width = 14 * scale,
            Height = 13.5 * scale,
            CornerRadius = new CornerRadius(4 * scale),
            Background = new SolidColorBrush(Color.FromRgb(0x0A, 0x84, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var strapTop = new Border
        {
            Width = 7.5 * scale,
            Height = 4 * scale,
            CornerRadius = new CornerRadius(1.6 * scale),
            Background = new SolidColorBrush(Color.FromRgb(0x0A, 0x6F, 0xDB)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };
        var strapBottom = new Border
        {
            Width = 7.5 * scale,
            Height = 4 * scale,
            CornerRadius = new CornerRadius(1.6 * scale),
            Background = new SolidColorBrush(Color.FromRgb(0x0A, 0x6F, 0xDB)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        var face = new Border
        {
            Width = 8.4 * scale,
            Height = 8.4 * scale,
            CornerRadius = new CornerRadius(4.2 * scale),
            Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x62, 0xC4)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var hand = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M0 3.6 L0 0.6 M0 3.6 L2.4 4.4"),
            Stroke = Brushes.White,
            StrokeThickness = 0.9 * scale,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Stretch = Stretch.None,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 0)
        };
        g.Children.Add(strapTop);
        g.Children.Add(strapBottom);
        g.Children.Add(body);
        g.Children.Add(face);
        g.Children.Add(hand);
        return g;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var st = rt.ScreenTime;
            int secs = st.TodaySeconds;
            if (secs < 60) secs = ProdData.SampleTotalSeconds;
            _value.Text = Fmt.Duration(TimeSpan.FromSeconds(secs));

            var (vals, _, _) = ProdData.Hourly(rt.Now);
            var last = vals.Reverse().Take(6).Reverse().ToList();
            if (last.Count < 6) last = new List<double> { 12, 4, 0, 3, 10, 6 };
            _bars.Values = last;
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new ScreenTimeCard();
}

/// <summary>Miniature bar chart used on the Screen Time tile.</summary>
public sealed class MiniBars : FrameworkElement
{
    public IList<double> Values { get; set; } = new List<double>();
    public Brush Brush { get; set; } = Theme.Brush("Lb.Blue");
    public Brush Muted { get; set; } = Theme.Brush("Lb.Track");
    public double Gap { get; set; } = 1.2;
    public double Radius { get; set; } = 0.9;

    protected override void OnRender(DrawingContext dc)
    {
        var v = Values;
        if (v == null || v.Count == 0 || ActualWidth < 2 || ActualHeight < 2) return;
        double max = 1e-6;
        foreach (var x in v) if (x > max) max = x;
        double w = Math.Max(1.2, (ActualWidth - Gap * (v.Count - 1)) / v.Count);
        for (int i = 0; i < v.Count; i++)
        {
            double h = v[i] <= 0 ? 1.6 : Math.Max(1.6, v[i] / max * ActualHeight);
            var rect = new Rect(i * (w + Gap), ActualHeight - h, w, h);
            dc.DrawRoundedRectangle(v[i] <= 0 ? Muted : Brush, null, rect, Radius, Radius);
        }
    }
}

/// <summary>A plain dashed horizontal rule.</summary>
public sealed class DashRule : FrameworkElement
{
    public Brush Stroke { get; set; } = Brushes.Gray;
    public double Dash { get; set; } = 2;
    public double Gap { get; set; } = 2;
    public double Thickness { get; set; } = 1;

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var pen = new Pen(Stroke, Thickness) { DashStyle = new DashStyle(new[] { Dash, Gap }, 0) };
        dc.DrawLine(pen, new Point(0, ActualHeight / 2), new Point(ActualWidth, ActualHeight / 2));
    }
}

/// <summary>Hourly / weekly bar chart with axis labels for the Screen Time card.</summary>
public sealed class HourlyChart : FrameworkElement
{
    public IList<double> Values { get; set; } = new List<double>();
    public string[] Labels { get; set; } = Array.Empty<string>();
    public double MaxValue { get; set; } = 1;
    public Brush BarBrush { get; set; } = Theme.Brush("Lb.Blue");
    public Brush AxisBrush { get; set; } = Theme.Brush("Lb.Text3");
    public Brush GridBrush { get; set; } = Theme.Brush("Lb.Line");
    public double AxisWidth { get; set; } = 26;
    public double LabelHeight { get; set; } = 16;

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 4 || ActualHeight <= 4 || Values.Count == 0) return;
        double left = AxisWidth, bottom = ActualHeight - LabelHeight;
        double plotW = Math.Max(1, ActualWidth - left), plotH = Math.Max(1, bottom - 4);
        double max = Math.Max(MaxValue, Values.Max());
        if (max <= 0) max = 1;

        var penGrid = new Pen(GridBrush, 0.6);
        var typeface = new Typeface(Ui.TxtFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var ft = new FormattedText("", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            typeface, 9, AxisBrush, 1.0);
        void Text(string s, Point at, TextAlignment align = TextAlignment.Right)
        {
            ft = new FormattedText(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                typeface, 9, AxisBrush, 1.0);
            double x = align == TextAlignment.Right ? at.X - ft.Width : at.X;
            dc.DrawText(ft, new Point(x, at.Y));
        }

        // horizontal grid + y labels (3 steps)
        for (int i = 0; i <= 3; i++)
        {
            double v = max * i / 3.0;
            double y = bottom - plotH * i / 3.0;
            dc.DrawLine(penGrid, new Point(left, y), new Point(ActualWidth, y));
            if (i > 0) Text(ValueLabel(v), new Point(left - 6, y - 6));
        }

        double n = Values.Count;
        double slot = plotW / n;
        double barW = Math.Max(2.4, slot * 0.52);
        for (int i = 0; i < n; i++)
        {
            double h = Math.Max(1.2, Values[i] / max * plotH);
            double x = left + slot * i + (slot - barW) / 2;
            var rect = new Rect(x, bottom - h, barW, h);
            dc.DrawRoundedRectangle(Values[i] <= 0 ? Theme.Brush("Lb.Track") : BarBrush, null, rect, 1.6, 1.6);
            if (i < Labels.Length)
            {
                var lf = new FormattedText(Labels[i], System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, typeface, 9, AxisBrush, 1.0);
                double lx = left + slot * i + (slot - lf.Width) / 2;
                if (i % Math.Max(1, n / 8) == 0) dc.DrawText(lf, new Point(lx, bottom + 3));
            }
        }
    }

    private static string ValueLabel(double hours)
    {
        int minutes = (int)Math.Round(hours * 60);
        if (minutes <= 0) return "0";
        if (minutes < 60) return minutes + "m";
        int h = minutes / 60, m = minutes % 60;
        return m == 0 ? h + "h" : $"{h}h {m}m";
    }
}

