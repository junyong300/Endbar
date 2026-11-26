using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Segment Clock: the time as a seven-segment display under the weekday and date.</summary>
public sealed class SegmentClockTile : WidgetBase
{
    private readonly SegmentFace _face;
    private readonly TextBlock _weekday;
    private readonly TextBlock _date;

    public override string Id => "segment-clock";
    public override string Category => "clocks";
    public override string DisplayName => "Segment Clock";
    public override double Aspect => 2.68;

    public SegmentClockTile()
    {
        var root = new Grid();
        var face = new SegmentFace
        {
            Margin = new Thickness(3.6, 13.0, 3.6, 2.0),
            VerticalAlignment = VerticalAlignment.Bottom,
            Height = 26.5
        };
        _face = face;
        root.Children.Add(face);

        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(3.4, 3.0, 0, 0)
        };
        var pill = new Border
        {
            CornerRadius = new CornerRadius(999),
            BorderBrush = Theme.Brush("Lb.Red"),
            BorderThickness = new Thickness(0.7),
            Padding = new Thickness(2.8, 0.8, 2.8, 0.8),
            VerticalAlignment = VerticalAlignment.Center
        };
        _weekday = ProdKit.T("SUNDAY", 4.8, Theme.Brush("Lb.Red"), FontWeights.Bold, TextAlignment.Center);
        _weekday.HorizontalAlignment = HorizontalAlignment.Center;
        pill.Child = _weekday;
        _date = ProdKit.T("11 OCT", 6.5, Theme.Brush("Lb.Text"), FontWeights.Bold);
        _date.Margin = new Thickness(4.5, 0, 0, 0);
        header.Children.Add(pill);
        header.Children.Add(_date);
        root.Children.Add(header);

        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _weekday.Text = rt.Now.ToString("dddd", CultureInfo.InvariantCulture).ToUpperInvariant();
            _date.Text = rt.Now.ToString("d MMM", CultureInfo.InvariantCulture).ToUpperInvariant();
            var s = rt.Settings;
            int hour = s.Hour12 ? (rt.Now.Hour % 12 == 0 ? 12 : rt.Now.Hour % 12) : rt.Now.Hour;
            _face.Text = hour.ToString("00", CultureInfo.InvariantCulture) + ":" + rt.Now.Minute.ToString("00", CultureInfo.InvariantCulture);
            _face.InvalidateVisual();
        }
        catch { }
    }
}

/// <summary>Wide seven-segment digits, drawn slightly wider than the stock panel control.</summary>
public sealed class SegmentFace : FrameworkElement
{
    public string Text { get; set; } = "06:43";

    private const double DesignWidth = 110.0;
    private const double DigitHeight = 26.0;
    private const double DigitWidth = 22.6;
    private const double DigitAdvance = 25.0;
    private const double ColonAdvance = 9.0;

    private static readonly Dictionary<char, string> Map = new()
    {
        ['0'] = "abcdef", ['1'] = "bc", ['2'] = "abged", ['3'] = "abgcd", ['4'] = "fgbc",
        ['5'] = "afgcd", ['6'] = "afgedc", ['7'] = "abc", ['8'] = "abcdefg", ['9'] = "abcdfg"
    };

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 8 || ActualHeight < 4) return;
        double s = Math.Min(ActualWidth / DesignWidth, ActualHeight / DigitHeight);
        bool light = Theme.IsLight(SettingsStore.Current.Style);
        var on = Theme.Brush("Lb.Text");
        var off = light ? (Brush)new SolidColorBrush(Color.FromArgb(0x08, 0, 0, 0)) : new SolidColorBrush(Color.FromArgb(0x0A, 255, 255, 255));

        double t = DigitHeight * 0.095 * s;
        double y = (ActualHeight - DigitHeight * s) / 2;
        double x = (ActualWidth - Measure(Text) * s) / 2;

        foreach (var ch in Text ?? "")
        {
            if (Map.TryGetValue(ch, out var lit))
            {
                DrawDigit(dc, x, y, DigitWidth * s, DigitHeight * s, t, lit, on, off);
                x += DigitAdvance * s;
            }
            else if (ch == ':')
            {
                var brush = on;
                dc.DrawRoundedRectangle(brush, null, new Rect(x + 2.2 * s, y + DigitHeight * 0.28 * s, t * 1.05, t * 1.05), t * 0.45, t * 0.45);
                dc.DrawRoundedRectangle(brush, null, new Rect(x + 2.2 * s, y + DigitHeight * 0.63 * s, t * 1.05, t * 1.05), t * 0.45, t * 0.45);
                x += ColonAdvance * s;
            }
            else
            {
                x += DigitAdvance * 0.4 * s;
            }
        }
    }

    private static double Measure(string text)
    {
        double w = 0;
        foreach (var ch in text)
            w += ch == ':' ? ColonAdvance : DigitAdvance;
        return w - (DigitAdvance - DigitWidth);
    }

    private static void DrawDigit(DrawingContext dc, double x, double y, double w, double h, double t,
        string lit, Brush on, Brush off)
    {
        double half = h / 2;
        double vlen = half - 1.55 * t;
        void H(string seg, double cx, double cy, double len)
        {
            var brush = lit.Contains(seg) ? on : off;
            dc.DrawRoundedRectangle(brush, null, new Rect(cx - len / 2, cy - t / 2, len, t), t / 2, t / 2);
        }
        void V(string seg, double cx, double cy, double len)
        {
            var brush = lit.Contains(seg) ? on : off;
            dc.DrawRoundedRectangle(brush, null, new Rect(cx - t / 2, cy - len / 2, t, len), t / 2, t / 2);
        }
        double segLen = w - 2.2 * t;
        H("a", x + w / 2, y + t / 2, segLen);
        H("g", x + w / 2, y + half, segLen);
        H("d", x + w / 2, y + h - t / 2, segLen);
        V("f", x + t / 2, y + half / 2 + t * 0.25, vlen);
        V("b", x + w - t / 2, y + half / 2 + t * 0.25, vlen);
        V("e", x + t / 2, y + half + half / 2 - t * 0.25, vlen);
        V("c", x + w - t / 2, y + half + half / 2 - t * 0.25, vlen);
    }
}

/// <summary>Analog Minimal: hands and hour ticks on a bare face, nothing else.</summary>
public sealed class AnalogMinimalTile : WidgetBase
{
    private readonly AnalogFace _face;

    public override string Id => "analog-minimal";
    public override string Category => "clocks";
    public override string DisplayName => "Analog Minimal";
    public override double Aspect => 1.0;

    public AnalogMinimalTile()
    {
        _face = new AnalogFace { Style = AnalogStyle.Minimal, Margin = new Thickness(6) };
        Content = _face;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _face.Time = rt.Now;
            _face.ShowSeconds = rt.Settings.ShowSeconds;
            _face.InvalidateVisual();
        }
        catch { }
    }
}

/// <summary>Analog Classic: white numerals on a dark circular face.</summary>
public sealed class AnalogClassicTile : WidgetBase
{
    private readonly AnalogFace _face;

    public override string Id => "analog-classic";
    public override string Category => "clocks";
    public override string DisplayName => "Analog Classic";
    public override double Aspect => 1.0;

    public AnalogClassicTile()
    {
        _face = new AnalogFace { Style = AnalogStyle.ClassicDark, Margin = new Thickness(5) };
        Content = _face;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _face.Time = rt.Now;
            _face.ShowSeconds = rt.Settings.ShowSeconds;
            _face.InvalidateVisual();
        }
        catch { }
    }
}
