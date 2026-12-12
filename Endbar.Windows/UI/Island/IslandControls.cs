using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Island;

/// <summary>Anything that animates on the shared island frame loop.</summary>
public interface IIslandTick
{
    /// <summary>Advance one frame; return true while still moving.</summary>
    bool Tick(double dt);
}

/// <summary>
/// One frame pump for the whole island. Springs register themselves, ask for a kick when they
/// change target, and drop out the moment they settle - an idle island costs zero frames.
/// </summary>
public static class IslandAnimationHub
{
    private static readonly List<IIslandTick> Ticks = new();
    private static readonly IslandFrameLoop Loop = new();

    static IslandAnimationHub()
    {
        Loop.Frame += OnFrame;
    }

    public static void Add(IIslandTick tick)
    {
        if (!Ticks.Contains(tick)) Ticks.Add(tick);
    }

    public static void Remove(IIslandTick tick) => Ticks.Remove(tick);

    /// <summary>True while the frame pump is running, i.e. something is animating.</summary>
    public static bool Running => Loop.Running;

    /// <summary>Registered ticks (diagnostics: should not grow with every drop card).</summary>
    public static int Count => Ticks.Count;

    /// <summary>Start the pump if anything is registered and moving.</summary>
    public static void Kick()
    {
        if (Ticks.Count == 0 || Loop.Running) return;
        Loop.Start();
    }

    /// <summary>Advance every tick one frame. Used by the offline preview renderer, which has no
    /// compositor to raise Rendering events.</summary>
    public static void Pump(double dt) => OnFrame(dt);

    private static void OnFrame(double dt)
    {
        bool busy = false;
        // Ticks may unsubscribe from inside Tick; snapshot to stay safe.
        var snapshot = Ticks.ToArray();
        foreach (var tick in snapshot)
        {
            try { busy |= tick.Tick(dt); }
            catch (Exception ex)
            {
                App.Log("anim tick failed (" + tick.GetType().Name + "): " + ex);
                Ticks.Remove(tick);
            }
        }
        if (!busy) Loop.Stop();
    }
}

/// <summary>A rounded usage bar that animates its fill and flashes the distance it just fell.</summary>
public sealed class UsageMeter : FrameworkElement, IIslandTick
{
    private readonly Spring _value = new(0) { Stiffness = 210, Damping = 26 };
    private readonly Spring _ghost = new(0) { Stiffness = 120, Damping = 24 };
    private readonly Spring _glow = new(0) { Stiffness = 260, Damping = 30 };
    private double _target;

    public double Thickness { get; set; } = 8;
    public Brush TrackBrush { get; set; } = IslandPalette.Track;
    public Brush FillBrush { get; set; } = IslandPalette.AccentFill;
    public Brush GhostBrush { get; set; } = IslandPalette.AccentGhost;
    public double CornerRadius { get; set; } = 4;
    public bool ShowMarker { get; set; } = true;

    /// <summary>Value the label should currently show, 0..100 (-1 = unknown).</summary>
    public double Displayed => _target < 0 ? -1 : Math.Clamp(_value.Value, 0, 100);

    public event Action? Changed;

    public UsageMeter()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = false;
        Height = Thickness;
        IslandAnimationHub.Add(this);
    }

    /// <summary>Jump to a value without animation (first paint).</summary>
    public void Jump(double percent)
    {
        _target = percent;
        _value.Jump(percent < 0 ? 0 : percent);
        _ghost.Jump(percent < 0 ? 0 : percent);
        _glow.Jump(0);
        InvalidateVisual();
    }

    /// <summary>Ease to a value; <paramref name="from"/> draws the distance lost.</summary>
    public void Present(double percent, double? from = null)
    {
        if (Math.Abs(percent - _target) < 0.01 && from == null) return;
        if (from is { } f && Math.Abs(f - percent) > 0.4)
        {
            _value.Jump(f);
            _ghost.Jump(f);
            _glow.Jump(1);
            _value.To(percent);
            _ghost.To(percent);
            _glow.To(0);
        }
        else
        {
            _value.To(percent < 0 ? 0 : percent);
        }
        _target = percent;
        IslandAnimationHub.Kick();
    }

    public bool Tick(double dt)
    {
        bool moving = _value.Step(dt);
        moving |= _ghost.Step(dt);
        moving |= _glow.Step(dt);
        if (moving)
        {
            InvalidateVisual();
            Changed?.Invoke();
        }
        return moving;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = Math.Max(Thickness, ActualHeight);
        if (w <= 0) return;
        double r = Math.Min(CornerRadius, h / 2);
        var track = new Rect(0, 0, w, h);
        dc.DrawRoundedRectangle(TrackBrush, null, track, r, r);

        double value = Math.Clamp(_value.Value, 0, 100);
        double ghost = Math.Clamp(_ghost.Value, 0, 100);
        if (ghost > value + 0.2)
        {
            var ghostRect = new Rect(w * value / 100.0, 0, w * (ghost - value) / 100.0, h);
            var brush = GhostBrush;
            if (brush is SolidColorBrush s)
            {
                double a = 0.55 * Math.Clamp(_glow.Value, 0, 1);
                brush = new SolidColorBrush(Color.FromArgb((byte)(a * 255), s.Color.R, s.Color.G, s.Color.B));
            }
            dc.DrawRoundedRectangle(brush, null, ghostRect, r, r);
        }

        if (value > 0.15)
        {
            var fill = new Rect(0, 0, Math.Max(r * 1.2, w * value / 100.0), h);
            dc.DrawRoundedRectangle(FillBrush, null, fill, r, r);
            // Specular top highlight keeps the bar looking like liquid glass.
            var shine = new Rect(fill.X + 1, 0.6, Math.Max(0, fill.Width - 2), Math.Max(1, h * 0.34));
            dc.DrawRoundedRectangle(IslandPalette.Shine, null, shine, Math.Min(shine.Height / 2, r), Math.Min(shine.Height / 2, r));
        }

        if (ShowMarker && value > 0.6 && value < 99.4)
        {
            double x = Math.Min(w - 1, Math.Max(1, w * value / 100.0));
            var pen = new Pen(IslandPalette.Marker, 1.4);
            dc.DrawLine(pen, new Point(x, -1.5), new Point(x, h + 1.5));
        }
    }
}

/// <summary>Circular gauge with a spring-eased sweep and an optional glyph in the middle.</summary>
public sealed class RingGauge : FrameworkElement, IIslandTick
{
    private readonly Spring _value = new(0) { Stiffness = 200, Damping = 24 };
    private double _target;
    private const double Start = -90, Sweep = 360;

    public double Stroke { get; set; } = 5;
    public Brush TrackBrush { get; set; } = IslandPalette.Track;
    public Brush FillBrush { get; set; } = IslandPalette.AccentFill;
    public bool ShowValue { get; set; } = true;
    public string Unit { get; set; } = "";
    public double FontSize { get; set; } = 19;

    public RingGauge()
    {
        IsHitTestVisible = false;
        IslandAnimationHub.Add(this);
    }

    public void Jump(double percent)
    {
        _target = percent;
        _value.Jump(percent);
        InvalidateVisual();
    }

    public void Present(double percent)
    {
        if (Math.Abs(percent - _target) < 0.05) return;
        _target = percent;
        _value.To(percent);
        IslandAnimationHub.Kick();
    }

    public bool Tick(double dt)
    {
        bool moving = _value.Step(dt);
        if (moving) InvalidateVisual();
        return moving;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 2) return;
        var centre = new Point(ActualWidth / 2, ActualHeight / 2);
        double radius = size / 2 - Stroke / 2 - 1;

        dc.DrawGeometry(null, new Pen(TrackBrush, Stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
            Arc(centre, radius, Start, Sweep));

        double pct = Math.Clamp(_value.Value, 0, 100);
        if (pct > 0.4)
        {
            dc.DrawGeometry(null, new Pen(FillBrush, Stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
                Arc(centre, radius, Start, Math.Max(0.6, Sweep * pct / 100.0)));
        }

        if (ShowValue)
        {
            var text = new FormattedText(
                Math.Round(pct).ToString("0"),
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(IslandPalette.NumFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                FontSize,
                IslandPalette.Text,
                VisualTreeHelper.GetDpi(this).PixelsPerDip)
            {
                TextAlignment = TextAlignment.Center
            };
            dc.DrawText(text, new Point(centre.X - text.Width / 2, centre.Y - text.Height / 2 + (Unit.Length > 0 ? -4 : 0)));
            if (Unit.Length > 0)
            {
                var unit = new FormattedText(Unit, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    new Typeface(IslandPalette.TxtFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), FontSize * 0.42, IslandPalette.Text2, VisualTreeHelper.GetDpi(this).PixelsPerDip)
                {
                    TextAlignment = TextAlignment.Center
                };
                dc.DrawText(unit, new Point(centre.X - unit.Width / 2, centre.Y + text.Height / 2 - 8));
            }
        }
    }

    private static Geometry Arc(Point c, double r, double startDeg, double sweepDeg)
    {
        double a0 = startDeg * Math.PI / 180;
        var p0 = new Point(c.X + r * Math.Cos(a0), c.Y + r * Math.Sin(a0));
        var figure = new PathFigure { StartPoint = p0, IsClosed = sweepDeg >= 359.5, IsFilled = false };
        if (sweepDeg >= 359.5)
        {
            var full = new PathGeometry();
            var fig = new PathFigure { StartPoint = new Point(c.X, c.Y - r), IsClosed = true, IsFilled = false };
            fig.Segments.Add(new ArcSegment(new Point(c.X, c.Y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new ArcSegment(new Point(c.X, c.Y - r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            full.Figures.Add(fig);
            full.Freeze();
            return full;
        }
        double a1 = (startDeg + sweepDeg) * Math.PI / 180;
        var p1 = new Point(c.X + r * Math.Cos(a1), c.Y + r * Math.Sin(a1));
        figure.Segments.Add(new ArcSegment(p1, new Size(r, r), 0, sweepDeg > 180, SweepDirection.Clockwise, true));
        var geo = new PathGeometry();
        geo.Figures.Add(figure);
        geo.Freeze();
        return geo;
    }
}

/// <summary>Sparkline of the usage shape, drawn under an AI row.</summary>
public sealed class Sparkline : FrameworkElement
{
    public double[] Values { get; set; } = Array.Empty<double>();
    public Brush Stroke { get; set; } = IslandPalette.AccentFill;
    public double Thickness { get; set; } = 1.2;
    public bool Fill { get; set; } = true;

    protected override void OnRender(DrawingContext dc)
    {
        var v = Values;
        if (v.Length < 2 || ActualWidth < 4 || ActualHeight < 3) return;
        double min = v.Min(), max = v.Max();
        double span = Math.Max(0.001, max - min);
        double stepX = ActualWidth / (v.Length - 1);
        var points = new Point[v.Length];
        for (int i = 0; i < v.Length; i++)
            points[i] = new Point(i * stepX, ActualHeight - (v[i] - min) / span * (ActualHeight - 1) - 0.5);

        if (Fill)
        {
            var area = new PathFigure { StartPoint = new Point(0, ActualHeight) };
            area.Segments.Add(new LineSegment(points[0], true));
            foreach (var p in points.Skip(1)) area.Segments.Add(new LineSegment(p, true));
            area.Segments.Add(new LineSegment(new Point(ActualWidth, ActualHeight), true));
            area.IsClosed = true;
            var geo = new PathGeometry();
            geo.Figures.Add(area);
            var brush = Stroke is SolidColorBrush s
                ? new LinearGradientBrush(Color.FromArgb(0x40, s.Color.R, s.Color.G, s.Color.B), Color.FromArgb(0x00, s.Color.R, s.Color.G, s.Color.B), 90)
                : (Brush)Brushes.Transparent;
            dc.DrawGeometry(brush, null, geo);
        }

        var line = new StreamGeometry();
        using (var ctx = line.Open())
        {
            ctx.BeginFigure(points[0], false, false);
            ctx.PolyLineTo(points.Skip(1).ToArray(), true, true);
        }
        line.Freeze();
        dc.DrawGeometry(null, new Pen(Stroke, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, line);
    }
}

/// <summary>Colours, fonts and small builders shared across the island.</summary>
public static class IslandPalette
{
    public static FontFamily TxtFont { get; } = new("Segoe UI Variable Text, Segoe UI");
    public static FontFamily NumFont { get; } = new("Segoe UI Variable Display, Segoe UI Semibold, Segoe UI");

    public static Brush Text => Theme.Brush("Eb.Text");
    public static Brush Text2 => Theme.Brush("Eb.Text2");
    public static Brush Text3 => Theme.Brush("Eb.Text3");
    public static Brush Accent => Theme.Brush("Eb.Accent");
    public static Color AccentColor => Theme.Accent;
    public static Brush Line => Theme.Brush("Eb.Line");
    public static Brush Track => Theme.Brush("Eb.Track");
    public static Brush Hover => Theme.Brush("Eb.Hover");
    public static Brush Card => Theme.Brush("Eb.Card");
    public static Brush Green => Theme.Brush("Eb.Green");
    public static Brush Red => Theme.Brush("Eb.Red");
    public static Brush Orange => Theme.Brush("Eb.Orange");
    public static Brush Blue => Theme.Brush("Eb.Blue");
    public static Brush Teal => Theme.Brush("Eb.Teal");
    public static Brush Purple => Theme.Brush("Eb.Purple");
    public static Brush Yellow => Theme.Brush("Eb.Yellow");

    /// <summary>Green for "remaining", red for "used" - the one colour every AI bar shares.</summary>
    public static Color MeasureColor => Theme.ParseColor(AiMeasure.BarHex, Colors.LimeGreen);

    public static Brush MeasureBrush => new SolidColorBrush(MeasureColor);

    public static Brush MeasureFill => new LinearGradientBrush(
        new GradientStopCollection
        {
            new GradientStop(MeasureColor, 0),
            new GradientStop(Lighten(MeasureColor, 0.3), 1)
        }, new Point(0, 0.5), new Point(1, 0.5));

    public static Brush MeasureGhost => new SolidColorBrush(Color.FromArgb(0x73, MeasureColor.R, MeasureColor.G, MeasureColor.B));

    public static Brush AccentFill => new LinearGradientBrush(
        new GradientStopCollection
        {
            new GradientStop(Shift(Theme.Accent), 0),
            new GradientStop(Lighten(Theme.Accent, 0.34), 1)
        }, new Point(0, 0.5), new Point(1, 0.5));

    public static Brush AccentGhost => new SolidColorBrush(Shift(Theme.Accent, 0.55));
    public static Brush Shine => new SolidColorBrush(Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF));
    public static Brush Marker => new SolidColorBrush(Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF));

    public static Color Shift(Color c, double alpha = 1) =>
        Color.FromArgb((byte)Math.Clamp(alpha * 255, 0, 255), c.R, c.G, c.B);

    public static Color Lighten(Color c, double amount) => Color.FromArgb(c.A,
        (byte)Math.Clamp(c.R + (255 - c.R) * amount, 0, 255),
        (byte)Math.Clamp(c.G + (255 - c.G) * amount, 0, 255),
        (byte)Math.Clamp(c.B + (255 - c.B) * amount, 0, 255));

    public static Brush Alpha(Color c, double alpha) => new SolidColorBrush(Shift(c, alpha));

    public static TextBlock Txt(string text, double size, Brush? brush = null, FontWeight? weight = null, double? spacing = null)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? Text,
            FontWeight = weight ?? FontWeights.Normal,
            FontFamily = TxtFont,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (spacing is { } s) tb.LineHeight = size * s;
        return tb;
    }

    public static TextBlock Num(string text, double size, Brush? brush = null, double? spacing = null)
    {
        var tb = Txt(text, size, brush ?? Text, FontWeights.SemiBold, spacing);
        tb.FontFamily = NumFont;
        return tb;
    }

    /// <summary>Small rounded label, e.g. "-12%" or "resets in 3h".</summary>
    public static Border Chip(UIElement child, Brush fill, double radius = 999, Thickness? padding = null)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(radius),
            Background = fill,
            Padding = padding ?? new Thickness(7, 2.5, 7, 2.5),
            Child = child,
            SnapsToDevicePixels = true,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    public static Border PillText(string text, Brush fill, Brush fg, double size = 10.5, FontWeight? weight = null)
        => Chip(Txt(text, size, fg, weight ?? FontWeights.SemiBold), fill, 999, new Thickness(7, 2.5, 7, 2.5));

    /// <summary>Rounded card surface used inside pages.</summary>
    public static Border Surface(UIElement? child = null, double radius = 14, double pad = 12)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(radius),
            Background = Card,
            BorderBrush = Line,
            BorderThickness = new Thickness(0.7),
            Padding = new Thickness(pad),
            Child = child,
            SnapsToDevicePixels = true
        };
    }

    public static TextBlock Section(string text) => Txt(text, 10.5, Text3, FontWeights.SemiBold);

    public static Border Divider(double height = 1) => new()
    {
        Height = height,
        Background = Line,
        VerticalAlignment = VerticalAlignment.Stretch
    };

    public static DropShadowEffect SoftShadow(double blur = 18, double opacity = 0.35, double depth = 0) =>
        new() { BlurRadius = blur, ShadowDepth = depth, Opacity = opacity, Color = Colors.Black, Direction = 270 };
}

/// <summary>A clickable round/rect surface with a hover wash that eases in.</summary>
public sealed class IslandButton : Border
{
    private readonly Border _wash;
    private readonly Action _onClick;
    private double _hover;

    public IslandButton(UIElement content, Action onClick, double size = 28, bool round = true, Brush? fill = null)
    {
        _onClick = onClick;
        Width = size;
        Height = size;
        CornerRadius = new CornerRadius(round ? size / 2 : 8);
        Background = fill ?? Brushes.Transparent;
        _wash = new Border
        {
            CornerRadius = CornerRadius,
            Background = IslandPalette.Hover,
            Opacity = 0,
            IsHitTestVisible = false
        };
        Child = new Grid { Children = { _wash, content } };
        Cursor = Cursors.Hand;
        SnapsToDevicePixels = true;
        MouseEnter += (_, _) => Animate(1);
        MouseLeave += (_, _) => Animate(0);
        MouseLeftButtonDown += (_, e) => { e.Handled = true; _onClick(); };
    }

    private void Animate(double to)
    {
        var fade = new System.Windows.Media.Animation.DoubleAnimation(to, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
        };
        _wash.BeginAnimation(OpacityProperty, fade);
        _hover = to;
    }
}

/// <summary>Vivid per-provider accents for bars and rings (the brand mark keeps its own colour).</summary>
public static class ProviderAccent
{
    public static Color ColorOf(string brand) => brand switch
    {
        "claude" => Color.FromRgb(0xD9, 0x77, 0x57),
        "chatgpt" => Color.FromRgb(0x10, 0xA3, 0x7F),
        "gemini" => Color.FromRgb(0x4C, 0x8B, 0xF5),
        "grok" => Color.FromRgb(0xB9, 0xC2, 0xD0),
        "deepseek" => Color.FromRgb(0x53, 0x77, 0xFF),
        "glm" => Color.FromRgb(0x6E, 0x7C, 0xE8),
        "opencode" => Color.FromRgb(0x8B, 0x9C, 0xFF),
        "cursor" => Color.FromRgb(0xE6, 0xE6, 0xEA),
        _ => Theme.Accent
    };

    public static Brush BrushOf(string brand) => new SolidColorBrush(ColorOf(brand));

    public static Brush FillOf(string brand)
    {
        var colour = ColorOf(brand);
        return new LinearGradientBrush(
            new GradientStopCollection
            {
                new GradientStop(colour, 0),
                new GradientStop(IslandPalette.Lighten(colour, 0.35), 1)
            }, new Point(0, 0.5), new Point(1, 0.5));
    }
}
/// <summary>A soft spectrum visualiser: bars breathe while audio plays and settle flat when it stops.</summary>
public sealed class Visualizer : FrameworkElement, IIslandTick
{
    private readonly double[] _bars = new double[34];
    private readonly double[] _targets = new double[34];
    private readonly Random _random = new(7);
    private double _phase;
    private bool _running;

    public bool Playing
    {
        get => _running;
        set
        {
            if (_running == value) return;
            _running = value;
            if (value)
            {
                _phase = 0;
                IslandAnimationHub.Add(this);
                IslandAnimationHub.Kick();
            }
        }
    }

    public Brush FillBrush { get; set; } = IslandPalette.AccentFill;
    public double BarWidth { get; set; } = 3;
    public double Gap { get; set; } = 4;

    public Visualizer()
    {
        IsHitTestVisible = false;
        for (int i = 0; i < _bars.Length; i++) _bars[i] = 0.06;
    }

    public bool Tick(double dt)
    {
        if (!_running)
        {
            bool settled = true;
            for (int i = 0; i < _bars.Length; i++)
            {
                _bars[i] += (0.05 - _bars[i]) * 0.12;
                if (_bars[i] > 0.06) settled = false;
            }
            InvalidateVisual();
            return !settled;
        }

        _phase += dt * 5.4;
        for (int i = 0; i < _bars.Length; i++)
        {
            double shape = 0.42 + 0.58 * Math.Sin(_phase + i * 0.42) * Math.Cos(_phase * 0.55 - i * 0.21);
            double noise = _random.NextDouble() * 0.22;
            _targets[i] = Math.Clamp(0.14 + Math.Abs(shape) * 0.8 + noise, 0.08, 1.0);
            _bars[i] += (_targets[i] - _bars[i]) * 0.24;
        }
        InvalidateVisual();
        return true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 10 || h < 6) return;
        int count = _bars.Length;
        double step = (w - BarWidth) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            double value = Math.Clamp(_bars[i], 0.05, 1);
            double barHeight = Math.Max(2, h * value);
            double x = i * step;
            var rect = new Rect(x, h - barHeight, Math.Min(BarWidth, step * 0.72), barHeight);
            dc.DrawRoundedRectangle(FillBrush, null, rect, rect.Width / 2, rect.Width / 2);
        }
    }
}