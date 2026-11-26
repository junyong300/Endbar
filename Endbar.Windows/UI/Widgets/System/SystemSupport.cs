using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;
using Path = System.Windows.Shapes.Path;
using Shapes = System.Windows.Shapes;

namespace Endbar.UI.Widgets;

/// <summary>Small helpers shared by the system widget family.</summary>
internal static class Sys
{
    public static Brush Br(string key) => Theme.Brush(key);
    public static Color C(string key) => Theme.ColorOf(key);
    public static Brush A(Color c, double alpha) => Ui.A(c, alpha);
    public static Brush AT(string key, double alpha) => Ui.A(Theme.ColorOf(key), alpha);

    public static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

    public static Color Mix(Color a, Color b, double t) => Color.FromArgb(
        (byte)(a.A + (b.A - a.A) * t), (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    public static Path Icon(string data, double size, Brush? stroke = null, double thickness = 1.15, Brush? fill = null, double height = 0)
    {
        var p = new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke ?? Br("Lb.Text"),
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = fill,
            Width = size,
            Height = height > 0 ? height : size,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = false
        };
        return p;
    }

    public static Path IconRot(string data, double size, Brush stroke, double thickness, double angle)
    {
        var p = Icon(data, size, stroke, thickness);
        p.RenderTransformOrigin = new Point(0.5, 0.5);
        p.RenderTransform = new RotateTransform(angle);
        return p;
    }

    public static TextBlock Txt(string text, double size, Brush? brush = null, FontWeight? weight = null, double? lineHeight = null)
    {
        var tb = Ui.Text(text, size, brush, weight, lineHeight);
        tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        return tb;
    }

    public static TextBlock Num(string text, double size, Brush? brush = null, double? lineHeight = null)
    {
        var tb = Txt(text, size, brush ?? Br("Lb.Text"), FontWeights.SemiBold, lineHeight);
        tb.FontFamily = Ui.NumFont;
        return tb;
    }

    /// <summary>Rounded rectangle geometry helper.</summary>
    public static Geometry RoundRect(double x, double y, double w, double h, double r)
    {
        r = Math.Min(r, Math.Min(w, h) / 2);
        var fig = new PathFigure { StartPoint = new Point(x + r, y), IsClosed = true, IsFilled = true };
        fig.Segments.Add(new LineSegment(new Point(x + w - r, y), true));
        fig.Segments.Add(new ArcSegment(new Point(x + w, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(new Point(x + w, y + h - r), true));
        fig.Segments.Add(new ArcSegment(new Point(x + w - r, y + h), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(new Point(x + r, y + h), true));
        fig.Segments.Add(new ArcSegment(new Point(x, y + h - r), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(new Point(x, y + r), true));
        fig.Segments.Add(new ArcSegment(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
        var g = new PathGeometry();
        g.Figures.Add(fig);
        g.Freeze();
        return g;
    }

    /// <summary>Draws a circular arc stroke.</summary>
    public static void Arc(DrawingContext dc, Point c, double r, double startDeg, double sweepDeg, Brush brush, double thickness, bool round = true)
    {
        if (Math.Abs(sweepDeg) < 0.2 || r <= 0) return;
        if (Math.Abs(sweepDeg) >= 359.5) sweepDeg = Math.Sign(sweepDeg) * 359.5;
        double a0 = startDeg * Math.PI / 180, a1 = (startDeg + sweepDeg) * Math.PI / 180;
        var p0 = new Point(c.X + r * Math.Cos(a0), c.Y + r * Math.Sin(a0));
        var p1 = new Point(c.X + r * Math.Cos(a1), c.Y + r * Math.Sin(a1));
        var fig = new PathFigure { StartPoint = p0, IsClosed = false, IsFilled = false };
        fig.Segments.Add(new ArcSegment(p1, new Size(r, r), 0, Math.Abs(sweepDeg) > 180, SweepDirection.Clockwise, true));
        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = round ? PenLineCap.Round : PenLineCap.Flat,
            EndLineCap = round ? PenLineCap.Round : PenLineCap.Flat
        };
        dc.DrawGeometry(null, pen, geo);
    }

    public static void Dot(DrawingContext dc, double cx, double cy, double r, Brush brush) =>
        dc.DrawEllipse(brush, null, new Point(cx, cy), r, r);

    public static void Seg(DrawingContext dc, double x1, double y1, double x2, double y2, Brush brush, double thickness, bool round = true) =>
        dc.DrawLine(new Pen(brush, thickness)
        {
            StartLineCap = round ? PenLineCap.Round : PenLineCap.Flat,
            EndLineCap = round ? PenLineCap.Round : PenLineCap.Flat
        }, new Point(x1, y1), new Point(x2, y2));

    public static TextBlock Cv(Canvas canvas, string text, double size, Brush brush, FontWeight weight,
        double left, double top, double width = -1, TextAlignment align = TextAlignment.Center)
    {
        var tb = Txt(text, size, brush, weight, size * 1.18);
        if (width > 0)
        {
            tb.Width = width;
            tb.TextAlignment = align;
        }
        Canvas.SetLeft(tb, left);
        Canvas.SetTop(tb, top);
        canvas.Children.Add(tb);
        return tb;
    }

    public static Brush GradV(Color top, Color bottom) => new LinearGradientBrush(top, bottom, 90);

    public static Brush Radial(Color inner, double innerAlpha, double outerAlpha, double radius)
    {
        var b = new RadialGradientBrush(
            Color.FromArgb((byte)(innerAlpha * 255), inner.R, inner.G, inner.B),
            Color.FromArgb((byte)(outerAlpha * 255), inner.R, inner.G, inner.B))
        {
            RadiusX = radius,
            RadiusY = radius,
            GradientOrigin = new Point(0.5, 0.5),
            Center = new Point(0.5, 0.5)
        };
        b.Freeze();
        return b;
    }
}

/// <summary>Base for custom-painted system widgets. Repaints cheaply, never throws.</summary>
internal abstract class SysDraw : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        try
        {
            if (ActualWidth <= 0 || ActualHeight <= 0) return;
            Paint(dc, new Size(ActualWidth, ActualHeight));
        }
        catch { }
    }

    protected abstract void Paint(DrawingContext dc, Size size);

    public void Redraw() => InvalidateVisual();
}

/// <summary>Thin progress bar used in tiles and cards.</summary>
internal sealed class MiniBar : FrameworkElement
{
    private double _value;
    private Brush? _fill;
    private Brush? _track;

    public double Value { get => _value; set { _value = Sys.Clamp(value, 0, 100); InvalidateVisual(); } }
    public Brush FillBrush { get => _fill ?? Sys.Br("Lb.Blue"); set { _fill = value; InvalidateVisual(); } }
    public Brush TrackBrush { get => _track ?? Sys.Br("Lb.Track"); set { _track = value; InvalidateVisual(); } }
    public double Radius { get; set; } = 1.6;
    public double MinHeight2 { get; set; } = 0;

    protected override void OnRender(DrawingContext dc)
    {
        try
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double r = Math.Min(Radius, h / 2);
            dc.DrawRoundedRectangle(TrackBrush, null, new Rect(0, 0, w, h), r, r);
            double fw = w * _value / 100.0;
            if (fw > 0.4)
                dc.DrawRoundedRectangle(FillBrush, null, new Rect(0, 0, Math.Max(fw, h), h), r, r);
        }
        catch { }
    }
}

internal static class SysIcons
{
    // All designed in a 12x12 box (stroked, round caps) so they stay light line icons.
    public const string Cpu = "M3.2 1.4 H8.8 A1.6 1.6 0 0 1 10.4 3 V8.6 A1.6 1.6 0 0 1 8.8 10.2 H3.2 A1.6 1.6 0 0 1 1.6 8.6 V3 A1.6 1.6 0 0 1 3.2 1.4 Z M4.6 4.4 H7.4 V7.2 H4.6 Z M3.4 1.4 V0 M6 1.4 V0 M8.6 1.4 V0 M3.4 10.2 V11.6 M6 10.2 V11.6 M8.6 10.2 V11.6 M1.6 3.4 H0 M1.6 6 H0 M1.6 8.6 H0 M10.4 3.4 H12 M10.4 6 H12 M10.4 8.6 H12";
    public const string Ram = "M2 1.8 H10 A1 1 0 0 1 11 2.8 V6.6 H1 V2.8 A1 1 0 0 1 2 1.8 Z";
    public const string RamPins = "M2.1 6.6 V9.1 M3.7 6.6 V8.4 M5.3 6.6 V8.4 M6.9 6.6 V8.4 M8.5 6.6 V8.4 M10.1 6.6 V9.1";
    public const string Wifi = "M1 4.6 A8 8 0 0 1 11 4.6 M3.1 7.1 A5 5 0 0 1 8.9 7.1 M5.1 9.4 A2 2 0 0 1 6.9 9.4 M5.55 11.1 A0.5 0.5 0 0 1 6.45 11.1 A0.5 0.5 0 0 1 5.55 11.1 Z";
    public const string Bluetooth = "M5 1.2 L9.2 4 L2.8 8.2 M5 10.8 L9.2 8 L2.8 3.8 M5 1.2 V10.8";
    public const string Chevron = "M1 1 L5.5 5.5 L1 10";
    public const string ChevronUp = "M1 7.5 L5.5 3 L10 7.5";
    public const string Link = "M2.6 3.3 H7.4 A2.7 2.7 0 0 1 7.4 8.7 H2.6 A2.7 2.7 0 0 1 2.6 3.3 Z M6.6 3.3 H11.4 A2.7 2.7 0 0 1 11.4 8.7 H6.6";
    public const string Plane = "M6.1 0.9 C6.6 0.9 6.9 1.3 6.9 1.8 V4.4 L11.1 6.6 V7.8 L6.8 6.8 V9.4 L8.3 10.5 V11.4 L6.1 10.7 L3.9 11.4 V10.5 L5.4 9.4 V6.8 L1.1 7.8 V6.6 L5.3 4.4 V1.8 C5.3 1.3 5.6 0.9 6.1 0.9 Z";
    public const string Sun = "M6 4 A2 2 0 1 1 6 8 A2 2 0 1 1 6 4 Z M6 0.6 V1.9 M6 10.1 V11.4 M0.6 6 H1.9 M10.1 6 H11.4 M2.2 2.2 L3.1 3.1 M8.9 8.9 L9.8 9.8 M9.8 2.2 L8.9 3.1 M3.1 8.9 L2.2 9.8";
    public const string Moon = "M9.6 7.9 A5.1 5.1 0 1 1 4.3 2.5 A4.2 4.2 0 0 0 9.6 7.9 Z";
    public const string Bell = "M9.7 9.3 C9.7 9.9 9.2 10.3 8.5 10.3 H3.5 C2.8 10.3 2.3 9.9 2.3 9.3 M3.5 8.9 V5.8 C3.5 3.9 4.6 2.6 6 2.6 C7.4 2.6 8.5 3.9 8.5 5.8 V8.9 M4.9 10.5 C4.9 11.2 5.4 11.6 6 11.6 C6.6 11.6 7.1 11.2 7.1 10.5";
    public const string Monitor = "M2 2.6 H10 A1.2 1.2 0 0 1 11.2 3.8 V7.3 A1.2 1.2 0 0 1 10 8.5 H2 A1.2 1.2 0 0 1 0.8 7.3 V3.8 A1.2 1.2 0 0 1 2 2.6 Z M1.4 6.4 H10.6 M6 8.5 V10.3 M3.9 10.5 H8.1";
    public const string Keyboard = "M2 3.2 H10 A1.1 1.1 0 0 1 11.1 4.3 V7.9 A1.1 1.1 0 0 1 10 9 H2 A1.1 1.1 0 0 1 0.9 7.9 V4.3 A1.1 1.1 0 0 1 2 3.2 Z M3.3 5.6 H3.45 M5 5.6 H5.15 M6.7 5.6 H6.85 M8.4 5.6 H8.55 M4.3 7.4 H7.7";
    public const string Bolt = "M7 0.6 L1.9 6.7 H5.2 L4.2 11.6 L9.6 5.2 H6.2 Z";
    public const string Down = "M5 1.2 V8.9 M1.6 5.5 L5 8.9 L8.4 5.5";
    public const string Up = "M5 8.9 V1.2 M1.6 4.5 L5 1.1 L8.4 4.5";
    public const string Mic = "M6 1.4 A1.8 1.8 0 0 1 7.8 3.2 V6 A1.8 1.8 0 0 1 4.2 6 V3.2 A1.8 1.8 0 0 1 6 1.4 Z M2.8 6.2 C2.8 8 4.2 9.4 6 9.4 C7.8 9.4 9.2 8 9.2 6.2 M6 9.4 V11.2 M4.2 11.2 H7.8";
    public const string Camera = "M2.2 3.4 H3.8 L4.6 2.2 H7.4 L8.2 3.4 H9.8 A1.1 1.1 0 0 1 10.9 4.5 V8.6 A1.1 1.1 0 0 1 9.8 9.7 H2.2 A1.1 1.1 0 0 1 1.1 8.6 V4.5 A1.1 1.1 0 0 1 2.2 3.4 Z M6 5.1 A1.8 1.8 0 1 1 6 8.7 A1.8 1.8 0 1 1 6 5.1 Z";
    public const string Leaf = "M10.9 1.4 C6 1.4 2.6 3.5 2.6 6.8 C2.6 8.3 3.6 9.5 5 9.5 C8.2 9.5 10.3 6 10.9 1.4 Z M1.2 11 L5.6 6.6";
    public const string Speaker = "M2 4.4 H4 L7.2 2 V10 L4 7.6 H2 Z M9.2 4.2 C10.1 5.2 10.1 6.8 9.2 7.8";
    public const string Thermometer = "M6 1.6 A1.6 1.6 0 0 1 7.6 3.2 V7.3 A2.6 2.6 0 1 1 4.4 7.3 V3.2 A1.6 1.6 0 0 1 6 1.6 Z M6 5 V7.6";
    public const string Drive = "M2 2.4 H10 A1.2 1.2 0 0 1 11.2 3.6 V8.4 A1.2 1.2 0 0 1 10 9.6 H2 A1.2 1.2 0 0 1 0.8 8.4 V3.6 A1.2 1.2 0 0 1 2 2.4 Z M1 6 H11 M3 7.8 H3.6";
    public const string DotCircle = "M6 2 A4 4 0 1 1 6 10 A4 4 0 1 1 6 2 Z";

    public static Path S(string data, double size, Brush brush, double thickness = 1.15) =>
        Sys.Icon(data, size, brush, thickness);
}

/// <summary>iOS-style switch used inside the system cards.</summary>
internal sealed class ToggleSwitch : Grid
{
    private readonly Border _track;
    private readonly Border _thumb;
    private bool _on;

    public event Action<bool>? Toggled;

    public ToggleSwitch(bool on)
    {
        Width = 38;
        Height = 22;
        Cursor = Cursors.Hand;
        Background = Brushes.Transparent;
        _track = new Border { CornerRadius = new CornerRadius(11) };
        Children.Add(_track);
        _thumb = new Border
        {
            Width = 17,
            Height = 17,
            CornerRadius = new CornerRadius(8.5),
            Background = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        Children.Add(_thumb);
        Set(on);
        MouseLeftButtonUp += (_, _) =>
        {
            Set(!_on);
            try { Toggled?.Invoke(_on); } catch { }
        };
    }

    public bool IsOn => _on;

    public void Set(bool on)
    {
        _on = on;
        _track.Background = on ? Sys.Br("Lb.Accent") : Sys.AT("Lb.Text2", 0.28);
        _thumb.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        _thumb.Margin = on ? new Thickness(0, 0, 2.5, 0) : new Thickness(2.5, 0, 0, 0);
    }
}

/// <summary>A card row: optional leading icon, label, trailing content.</summary>
internal static class CardUi
{
    public static StackPanel Root(double width) => new()
    {
        Width = width - 28,
        Margin = new Thickness(14),
        Orientation = Orientation.Vertical
    };

    public static TextBlock Title(string text) => Sys.Txt(text, 14, Sys.Br("Lb.Text"), FontWeights.SemiBold, 18);

    public static TextBlock Caption(string text) => Sys.Txt(text, 10.5, Sys.Br("Lb.Text3"), FontWeights.SemiBold, 13);

    public static Border Divider()
    {
        var b = new Border { Height = 1, Background = Sys.Br("Lb.Line"), Margin = new Thickness(0, 5, 0, 5) };
        return b;
    }

    public static Grid Row(string glyph, Brush glyphBrush, string label, UIElement trailing, Action? onClick = null)
    {
        var g = new Grid { Height = 42 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(7),
            Background = Sys.AT("Lb.Text", 0.08),
            VerticalAlignment = VerticalAlignment.Center,
            Child = SysIcons.S(glyph, 13, glyphBrush, 1.1)
        };
        g.Children.Add(icon);

        var tb = Sys.Txt(label, 12.5, Sys.Br("Lb.Text"), FontWeights.Medium);
        tb.Margin = new Thickness(10, 0, 8, 0);
        Grid.SetColumn(tb, 1);
        g.Children.Add(tb);

        Grid.SetColumn(trailing, 2);
        g.Children.Add(trailing);

        if (onClick != null)
        {
            g.Cursor = Cursors.Hand;
            g.Background = Brushes.Transparent;
            g.MouseLeftButtonUp += (_, _) => { try { onClick(); } catch { } };
        }
        return g;
    }

    public static Border Card(Action? onClick = null)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = Sys.AT("Lb.Text", 0.05),
            Padding = new Thickness(10, 2, 10, 2)
        };
        if (onClick != null)
        {
            b.Cursor = Cursors.Hand;
            b.MouseLeftButtonUp += (_, _) => { try { onClick(); } catch { } };
        }
        return b;
    }

    public static Border Badge(string text, Color color)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(6),
            Background = Ui.A(color, 0.16),
            Padding = new Thickness(6, 2, 6, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Sys.Txt(text, 10, Ui.A(color, 1), FontWeights.SemiBold)
        };
    }
}

/// <summary>Sample / local state for toggles that have no OS bridge yet.</summary>
public sealed class SysStore
{
    private static SysStore? _i;
    public static SysStore I => _i ??= new SysStore();

    public bool Wifi { get; set; } = true;
    public bool Bluetooth { get; set; } = true;
    public bool Hotspot { get; set; }
    public bool Airplane { get; set; }
    public bool NightLight { get; set; }
    public bool Microphone { get; set; } = true;
    public bool Camera { get; set; } = true;
    public bool DesktopIcons { get; set; } = true;
    public bool EnergySaver { get; set; }
    public string DisplayMode { get; set; } = "main";

    public bool On(string key) => key switch
    {
        "wifi" => Wifi,
        "bluetooth" => Bluetooth,
        "hotspot" => Hotspot,
        "airplane" => Airplane,
        "nightlight" => NightLight,
        "microphone" => Microphone,
        "camera" => Camera,
        "desktop" => DesktopIcons,
        "energy" => EnergySaver,
        _ => false
    };

    public void Set(string key, bool on)
    {
        switch (key)
        {
            case "wifi": Wifi = on; break;
            case "bluetooth": Bluetooth = on; break;
            case "hotspot": Hotspot = on; break;
            case "airplane": Airplane = on; if (on) { Wifi = false; Bluetooth = false; } break;
            case "nightlight": NightLight = on; break;
            case "microphone": Microphone = on; break;
            case "camera": Camera = on; break;
            case "desktop": DesktopIcons = on; break;
            case "energy": EnergySaver = on; break;
        }
    }
}

public sealed class SysBtDevice
{
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public int Battery { get; init; }
    public bool Connected { get; init; }
}

public sealed class SysNotice
{
    public string App { get; init; } = "";
    public string Title { get; init; } = "";
    public string Body { get; init; } = "";
    public string Time { get; init; } = "";
    public Color Color { get; init; }
}

/// <summary>Sample content for the Bluetooth and Notifications cards.</summary>
public static class SysSamples
{
    public static readonly SysBtDevice[] Devices =
    {
        new() { Name = "MX Master 3S", Kind = "Mouse", Battery = 78, Connected = true },
        new() { Name = "AirPods Pro", Kind = "Headphones", Battery = 64, Connected = true },
        new() { Name = "Keychron K3", Kind = "Keyboard", Battery = 92, Connected = false },
        new() { Name = "Xbox Wireless Controller", Kind = "Controller", Battery = 41, Connected = false }
    };

    public static readonly SysNotice[] Notices =
    {
        new() { App = "Messages", Title = "Afzal Khan", Body = "Sounds good, see you at 6.", Time = "2m", Color = Color.FromRgb(0x30, 0xD1, 0x58) },
        new() { App = "Slack", Title = "#product", Body = "Maya: the new dock build is ready to test", Time = "12m", Color = Color.FromRgb(0xBF, 0x5A, 0xF2) },
        new() { App = "Calendar", Title = "Design review", Body = "Starts in 25 minutes · Zoom", Time = "25m", Color = Color.FromRgb(0xFF, 0x45, 0x3A) },
        new() { App = "Stripe", Title = "New payment", Body = "$249.00 from Acme Inc.", Time = "1h", Color = Color.FromRgb(0x5E, 0x5C, 0xE6) }
    };
}
