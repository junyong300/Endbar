using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Split-flap style clock: two stacked panels per digit group.</summary>
public sealed class FlipClockWidget : MacWidget
{
    private readonly TextBlock _hours;
    private readonly TextBlock _minutes;
    private readonly TextBlock _meridiem;

    public override string Id => "flip-clock";
    public override string Category => "time";
    public override string DisplayName => "Flip Clock";
    public override double Aspect => 2.15;

    public FlipClockWidget()
    {
        _hours = Digit();
        _minutes = Digit();
        _meridiem = MacUi.Text("", 8.4, Res("Lb.Text3"));

        var colon = MacUi.Text(":", 20, Res("Lb.Text3"), FontWeight.Bold);
        colon.Margin = new Thickness(2, -2, 2, 0);

        var right = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Vertical,
            Spacing = 2,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        right.Children.Add(_minutes);
        right.Children.Add(_meridiem);
        _meridiem.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;

        var row = MacUi.Row(0, Panel(_hours), colon, Panel(right));
        Content = new Border { Child = row, Padding = new Thickness(6, 0, 6, 0) };
        Update();
    }

    private static TextBlock Digit() => new()
    {
        Text = "--",
        FontSize = 17,
        FontFamily = MacUi.NumFont,
        FontWeight = FontWeight.Bold,
        Foreground = MacTheme.Brush("Lb.Text"),
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
    };

    private static Control Panel(Control child)
    {
        var inner = new Border
        {
            CornerRadius = new CornerRadius(5),
            Background = MacTheme.Brush("Lb.CardSolid"),
            Padding = new Thickness(6, 3, 6, 3),
            Child = child
        };
        var seam = new Border
        {
            Height = 1,
            Background = MacTheme.Brush("Lb.Line"),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        var grid = new Grid();
        grid.Children.Add(inner);
        grid.Children.Add(seam);
        return grid;
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var settings = MacRuntime.I.Settings;
        var now = MacRuntime.I.Now;
        var hours = settings.Hour12 ? now.Hour % 12 : now.Hour;
        if (settings.Hour12 && hours == 0) hours = 12;
        _hours.Text = settings.Hour12 ? hours.ToString() : hours.ToString("00");
        _minutes.Text = now.Minute.ToString("00");
        _meridiem.Text = settings.Hour12 ? (now.Hour < 12 ? "AM" : "PM") : "";
    }
}

/// <summary>Seven-segment clock drawn from rounded rectangles.</summary>
public sealed class SegmentClockWidget : MacWidget
{
    private readonly SegmentDisplay _display = new();

    public override string Id => "segment-clock";
    public override string Category => "time";
    public override string DisplayName => "Segment Clock";
    public override double Aspect => 2.4;

    public SegmentClockWidget()
    {
        Content = new Border { Child = _display, Padding = new Thickness(6, 3, 6, 3) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var now = MacRuntime.I.Now;
        var settings = MacRuntime.I.Settings;
        // The tile is narrow: hours and minutes stay legible, seconds would crowd the segments.
        _display.Text = settings.Hour12
            ? (now.Hour % 12 == 0 ? 12 : now.Hour % 12).ToString("00") + ":" + now.Minute.ToString("00")
            : now.Hour.ToString("00") + ":" + now.Minute.ToString("00");
        _display.InvalidateVisual();
    }
}

public sealed class SegmentDisplay : Control
{
    public string Text { get; set; } = "--:--";

    private static readonly Dictionary<char, string> Segments = new()
    {
        ['0'] = "abcdef", ['1'] = "bc", ['2'] = "abged", ['3'] = "abgcd", ['4'] = "fgbc",
        ['5'] = "afgcd", ['6'] = "afgedc", ['7'] = "abc", ['8'] = "abcdefg", ['9'] = "abcfgd",
        ['-'] = "g", [' '] = ""
    };

    public override void Render(DrawingContext ctx)
    {
        if (Bounds.Width < 10 || Bounds.Height < 10) return;
        var text = Text.Length == 0 ? "--:--" : Text;
        var digits = text.Count(c => c != ':');
        if (digits == 0) return;

        var gap = 2.0;
        var digitWidth = (Bounds.Width - (text.Length - 1) * gap) / text.Length;
        var lit = MacTheme.Brush("Lb.Text");

        var x = 0.0;
        foreach (var ch in text)
        {
            if (ch == ':')
            {
                var dot = Math.Max(1.6, digitWidth * 0.12);
                ctx.DrawEllipse(lit, null, new Point(x + digitWidth / 2, Bounds.Height * 0.34), dot, dot);
                ctx.DrawEllipse(lit, null, new Point(x + digitWidth / 2, Bounds.Height * 0.68), dot, dot);
            }
            else
            {
                DrawDigit(ctx, x, digitWidth, Bounds.Height, Segments.TryGetValue(ch, out var on) ? on : "", lit);
            }
            x += digitWidth + gap;
        }
    }

    private static void DrawDigit(DrawingContext ctx, double x, double width, double height, string on, IBrush lit)
    {
        var thickness = Math.Max(1.6, width * 0.16);
        var inset = thickness * 0.55;
        var midY = height / 2;
        var left = x + inset;
        var right = x + width - inset;
        var top = inset;
        var bottom = height - inset;

        void Seg(char name, Rect rect)
        {
            // Only lit segments are drawn: at 44 px tile height ghost segments turn into noise.
            if (!on.Contains(name)) return;
            ctx.DrawRectangle(lit, null, new RoundedRect(rect, thickness / 2));
        }

        var horizontalWidth = right - left - thickness;
        Seg('a', new Rect(left + thickness / 2, top, horizontalWidth, thickness));
        Seg('g', new Rect(left + thickness / 2, midY - thickness / 2, horizontalWidth, thickness));
        Seg('d', new Rect(left + thickness / 2, bottom - thickness, horizontalWidth, thickness));

        var upperHeight = midY - top - thickness * 1.4;
        var lowerHeight = bottom - midY - thickness * 1.4;
        Seg('f', new Rect(left, top + thickness / 2, thickness, Math.Max(1, upperHeight)));
        Seg('b', new Rect(right - thickness, top + thickness / 2, thickness, Math.Max(1, upperHeight)));
        Seg('e', new Rect(left, midY + thickness / 2, thickness, Math.Max(1, lowerHeight)));
        Seg('c', new Rect(right - thickness, midY + thickness / 2, thickness, Math.Max(1, lowerHeight)));
    }
}

