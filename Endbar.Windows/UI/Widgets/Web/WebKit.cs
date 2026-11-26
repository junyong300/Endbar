using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>
/// Shared metrics + helpers for the web-stats families (analytics / developer / social / online).
/// Everything is authored at the reference tile size: Height = 44, Width = Aspect * 44.
/// </summary>
internal static class WebKit
{
    // ---- tile metrics measured off the reference renders --------------------
    public const double TileH = 44;
    public const double PadX = 6.3;      // card padding left/right
    public const double PadY = 5.4;      // card padding top/bottom
    public const double IconSize = 33;   // brand squircle
    public const double IconRadius = 7.8;
    public const double IconGap = 7.0;   // brand squircle -> text column
    public const double ValueSize = 15.5;
    public const double SubSize = 6.6;
    public const double DeltaSize = 7.0;
    public const double SparkW = 33.5;
    public const double SparkH = 14.8;

    public static Brush B(string key) => Theme.Brush(key);
    public static Color Col(string key) => Theme.ColorOf(key);
    public static Brush W(double a) => Ui.A(Colors.White, a);
    public static Color Hex(string hex) => Theme.ParseColor(hex, Colors.Gray);
    public static Brush HexB(string hex, double a = 1) => Ui.FromHex(hex, a);

    // ---------------------------------------------------------------- text bits
    public static TextBlock T(string text, double size, Brush? brush = null, FontWeight? weight = null,
        TextAlignment align = TextAlignment.Left)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? B("Lb.Text"),
            FontWeight = weight ?? FontWeights.Normal,
            TextAlignment = align,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true
        };
    }

    public static TextBlock Num(string text, double size, Brush? brush = null) =>
        T(text, size, brush, FontWeights.SemiBold);

    public static TextBlock Label(string text, double size = SubSize, Brush? brush = null) =>
        T(text, size, brush ?? B("Lb.Text2"), FontWeights.Medium);

    // ------------------------------------------------------------------ glyphs
    public static Path Glyph(string data, double w, double h, Brush fill, FillRule rule = FillRule.EvenOdd)
    {
        var geo = Geometry.Parse(data);
        if (geo is PathGeometry pg && !pg.IsFrozen) pg.FillRule = rule;
        return new Path
        {
            Data = geo,
            Fill = fill,
            Width = w,
            Height = h,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
    }

    public static FrameworkElement Tri(bool up, double w, double h, Brush fill) => new Polygon
    {
        Points = up
            ? new PointCollection { new(0, h), new(w / 2, 0), new(w, h) }
            : new PointCollection { new(0, 0), new(w / 2, h), new(w, 0) },
        Fill = fill,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };

    /// <summary>"▲ 19%" in the reference green, drawn inline.</summary>
    public static FrameworkElement Delta(string pct, bool up = true, double size = DeltaSize, Brush? brush = null)
    {
        var b = brush ?? B("Lb.Green");
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
        var tri = Tri(up, Math.Round(size * 0.70, 2), Math.Round(size * 0.58, 2), b);
        tri.Margin = new Thickness(0, 0, Math.Round(size * 0.30, 2), 0.1);
        row.Children.Add(tri);
        row.Children.Add(T(pct, size, b, FontWeights.SemiBold));
        return row;
    }

    // ------------------------------------------------------------ brand tiles
    public static Border Brand(Brush fill, FrameworkElement? mark, double size = IconSize, double radius = IconRadius,
        Brush? border = null, double borderThickness = 0)
    {
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius),
            Background = fill,
            BorderBrush = border,
            BorderThickness = new Thickness(borderThickness),
            Child = mark,
            SnapsToDevicePixels = true,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    /// <summary>Scales a mark authored in its own coordinate space into a square box.</summary>
    public static FrameworkElement Box(FrameworkElement child, double size) => new Viewbox
    {
        Width = size,
        Height = size,
        Child = child,
        Stretch = Stretch.Uniform,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Canvas Layer(double w, double h) => new() { Width = w, Height = h, IsHitTestVisible = false };

    public static void Put(Canvas c, UIElement el, double x, double y)
    {
        Canvas.SetLeft(el, x);
        Canvas.SetTop(el, y);
        c.Children.Add(el);
    }

    public static void Center(Canvas c, UIElement el, double cx, double cy, double w, double h) =>
        Put(c, el, cx - w / 2, cy - h / 2);

    // ---------------------------------------------------------------- charts
    public static Sparkline Spark(IList<double> values, Brush stroke, Brush? fill = null,
        double w = SparkW, double h = SparkH, bool smooth = false, bool dot = false, double thickness = 1.4)
    {
        return new Sparkline
        {
            Width = w,
            Height = h,
            Values = values,
            Stroke = stroke,
            Fill = fill,
            Smooth = smooth,
            ShowDot = dot,
            Thickness = thickness,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
    }

    public static Brush Area(Brush stroke, double topAlpha, double bottomAlpha = 0)
    {
        if (stroke is not SolidColorBrush sb) return stroke;
        var c = sb.Color;
        return new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromArgb((byte)Math.Clamp(topAlpha * 255, 0, 255), c.R, c.G, c.B), 0),
                new(Color.FromArgb((byte)Math.Clamp(bottomAlpha * 255, 0, 255), c.R, c.G, c.B), 1)
            },
            new Point(0.5, 0), new Point(0.5, 1));
    }

    public static Brush Grad(Color from, Color to, double angleX = 0.5, double angleY = 0, double angleX2 = 0.5, double angleY2 = 1)
    {
        return new LinearGradientBrush(
            new GradientStopCollection { new(from, 0), new(to, 1) },
            new Point(angleX, angleY), new Point(angleX2, angleY2));
    }

    public static LinearGradientBrush Grad(Color from, Color mid, Color to, double x1, double y1, double x2, double y2)
    {
        return new LinearGradientBrush(
            new GradientStopCollection
            {
                new(from, 0),
                new(mid, 0.45),
                new(to, 1)
            },
            new Point(x1, y1), new Point(x2, y2));
    }

    // ------------------------------------------------------------- card bits
    public static Border CardRoot(UIElement child, double width) => new()
    {
        Width = width,
        Padding = new Thickness(14),
        Child = child,
        UseLayoutRounding = true,
        SnapsToDevicePixels = true
    };

    public static TextBlock CardTitle(string text) => T(text, 15, B("Lb.Text"), FontWeights.SemiBold);

    public static TextBlock SectionLabel(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontSize = 9,
        FontWeight = FontWeights.SemiBold,
        Foreground = B("Lb.Text3"),
        Margin = new Thickness(0, 0, 0, 7),
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Border Line(double top = 11, double bottom = 11) =>
        new() { Height = 1, Background = B("Lb.Line"), Margin = new Thickness(0, top, 0, bottom) };

    public static Border Pill(string text, Brush? fill = null, Brush? fg = null, double size = 10.5)
    {
        var tb = T(text, size, fg ?? B("Lb.Text2"), FontWeights.Medium, TextAlignment.Center);
        return new Border
        {
            CornerRadius = new CornerRadius(999),
            Background = fill ?? W(0.07),
            Padding = new Thickness(8, 3, 8, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = tb
        };
    }

    /// <summary>Header: title on the left, whatever on the right.</summary>
    public static Grid Header(string title, FrameworkElement? right = null)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (right != null) g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var t = CardTitle(title);
        Grid.SetColumn(t, 0);
        g.Children.Add(t);
        if (right != null)
        {
            Grid.SetColumn(right, 1);
            g.Children.Add(right);
        }
        return g;
    }

    /// <summary>Label left / value right row used by the overview-style cards.</summary>
    public static Grid KV(string label, string value, double size = 12.5, double? valueSize = null, Brush? valueBrush = null)
    {
        var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var l = T(label, size, B("Lb.Text2"), FontWeights.Medium);
        var v = Num(value, valueSize ?? size, valueBrush ?? B("Lb.Text"));
        Grid.SetColumn(l, 0);
        Grid.SetColumn(v, 1);
        g.Children.Add(l);
        g.Children.Add(v);
        return g;
    }

    public static Grid Row3(FrameworkElement lead, string title, string sub, string right, string? rightSub = null,
        double height = 32, Color? dot = null)
    {
        var g = new Grid { Height = height };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var host = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        host.Children.Add(lead);
        Grid.SetColumn(host, 0);
        g.Children.Add(host);

        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        if (dot is { } dc)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var d = new Ellipse { Width = 5.5, Height = 5.5, Fill = new SolidColorBrush(dc), Margin = new Thickness(0, 0, 6, 0) };
            row.Children.Add(d);
            row.Children.Add(T(title, 12.2, B("Lb.Text"), FontWeights.Medium));
            mid.Children.Add(row);
        }
        else mid.Children.Add(T(title, 12.2, B("Lb.Text"), FontWeights.Medium));
        if (!string.IsNullOrEmpty(sub))
        {
            var s = T(sub, 10, B("Lb.Text3"));
            s.Margin = new Thickness(0, 1, 0, 0);
            mid.Children.Add(s);
        }
        Grid.SetColumn(mid, 1);
        g.Children.Add(mid);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        var r = T(right, 11.5, B("Lb.Text2"), FontWeights.Medium, TextAlignment.Right);
        r.HorizontalAlignment = HorizontalAlignment.Right;
        col.Children.Add(r);
        if (rightSub != null)
        {
            var r2 = T(rightSub, 9.5, B("Lb.Text3"), null, TextAlignment.Right);
            r2.HorizontalAlignment = HorizontalAlignment.Right;
            r2.Margin = new Thickness(0, 1, 0, 0);
            col.Children.Add(r2);
        }
        Grid.SetColumn(col, 2);
        g.Children.Add(col);
        return g;
    }

    /// <summary>Small coloured rounded square used as an app / repo / mail glyph.</summary>
    public static Border IconSquare(Color color, string glyph, double size = 22, double glyphScale = 0.5)
    {
        var tb = T(glyph, size * glyphScale, Brushes.White, FontWeights.Bold, TextAlignment.Center);
        tb.HorizontalAlignment = HorizontalAlignment.Center;
        tb.VerticalAlignment = VerticalAlignment.Center;
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.28),
            Background = new SolidColorBrush(color),
            Child = tb
        };
    }

    public static Ellipse Dot(double d, Brush fill) => new() { Width = d, Height = d, Fill = fill };

    public static void OnCardTick(FrameworkElement card, Action update)
    {
        void Handler() { try { update(); } catch { } }
        card.Loaded += (_, _) => { AppRuntime.I.Tick += Handler; Handler(); };
        card.Unloaded += (_, _) => AppRuntime.I.Tick -= Handler;
    }

    public static void StopBubble(FrameworkElement el) =>
        el.MouseLeftButtonUp += (_, e) => e.Handled = true;

    public static double S(double v) => v;

    // -------------------------------------------------------------- tile rows
    /// <summary>Brand tile / text column / optional right-hand chart row, inset like the reference.</summary>
    public static Grid StatRow(FrameworkElement lead, FrameworkElement text, FrameworkElement? right = null)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (right is not null) g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        lead.VerticalAlignment = VerticalAlignment.Center;
        lead.Margin = new Thickness(PadX, 0, 0, 0);
        Grid.SetColumn(lead, 0);
        g.Children.Add(lead);

        text.Margin = new Thickness(IconGap, 0, right is null ? PadX : 6, 0);
        text.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(text, 1);
        g.Children.Add(text);

        if (right is not null)
        {
            right.Margin = new Thickness(0, 0, 7.2, 0);
            right.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(right, 2);
            g.Children.Add(right);
        }
        return g;
    }

    /// <summary>Value over a muted second line (the shape used by most of these tiles).</summary>
    public static StackPanel Lines(FrameworkElement value, FrameworkElement second, double lift = 0)
    {
        if (value is TextBlock tb)
        {
            tb.LineHeight = Math.Round(tb.FontSize * 1.13, 2);
            tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            tb.VerticalAlignment = VerticalAlignment.Top;
        }
        var sp = new StackPanel
        {
            Orientation = Orientation.Vertical,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, -lift, 0, 0)
        };
        sp.Children.Add(value);
        second.Margin = new Thickness(0, 1.6, 0, 0);
        sp.Children.Add(second);
        return sp;
    }

    /// <summary>Big value with an inline delta on the same baseline.</summary>
    public static Grid ValueRow(TextBlock value, FrameworkElement? right = null, double gap = 5.0)
    {
        value.LineHeight = Math.Round(value.FontSize * 1.13, 2);
        value.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        value.VerticalAlignment = VerticalAlignment.Bottom;
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        if (right is not null) g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(value, 0);
        g.Children.Add(value);
        if (right is not null)
        {
            right.VerticalAlignment = VerticalAlignment.Bottom;
            right.Margin = new Thickness(gap, 0, 0, 1.9);
            Grid.SetColumn(right, 1);
            g.Children.Add(right);
        }
        return g;
    }

    public static StackPanel Inline(params UIElement[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in children) sp.Children.Add(c);
        return sp;
    }

    public static TextBlock Gap(TextBlock tb, double left)
    {
        tb.Margin = new Thickness(left, 0, 0, 0);
        return tb;
    }

    public static FrameworkElement DeltaGap(FrameworkElement el, double left)
    {
        el.Margin = new Thickness(left, 0, 0, 0);
        return el;
    }

    /// <summary>Filled line chart with a faint secondary line and date labels (card charts).</summary>
    public static FrameworkElement Chart(IList<double> values, Color color, double height = 84,
        IList<double>? secondary = null, Color? secondaryColor = null, bool area = true,
        string? leftLabel = null, string? midLabel = null, string? rightLabel = null, bool smooth = true)
    {
        var host = new Grid();
        host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        if (leftLabel is not null || midLabel is not null || rightLabel is not null)
            host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var plot = new Grid { Height = height };
        if (secondary is not null)
            plot.Children.Add(new Sparkline
            {
                Values = secondary,
                Stroke = new SolidColorBrush(secondaryColor ?? Color.FromArgb(0x80, color.R, color.G, color.B)),
                Thickness = 1.3,
                Smooth = smooth,
                Margin = new Thickness(2, 6, 2, 6)
            });
        var main = new SolidColorBrush(color);
        plot.Children.Add(new Sparkline
        {
            Values = values,
            Stroke = main,
            Fill = area ? Area(main, 0.28, 0.02) : null,
            Thickness = 1.8,
            Smooth = smooth,
            ShowDot = true,
            Margin = new Thickness(2, 6, 2, 6)
        });
        Grid.SetRow(plot, 0);
        host.Children.Add(plot);

        if (leftLabel is not null || midLabel is not null || rightLabel is not null)
        {
            var labels = new Grid { Margin = new Thickness(2, 6, 2, 0) };
            labels.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            labels.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            labels.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var l = T(leftLabel ?? "", 9.5, B("Lb.Text3"));
            var m = T(midLabel ?? "", 9.5, B("Lb.Text3"), null, TextAlignment.Center);
            var r = T(rightLabel ?? "", 9.5, B("Lb.Text3"), null, TextAlignment.Right);
            r.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(l, 0);
            Grid.SetColumn(m, 1);
            Grid.SetColumn(r, 2);
            labels.Children.Add(l);
            labels.Children.Add(m);
            labels.Children.Add(r);
            Grid.SetRow(labels, 1);
            host.Children.Add(labels);
        }
        return host;
    }

    /// <summary>Multi-level cell grid (GitHub contributions, LeetCode activity).</summary>
    internal sealed class LevelGrid : FrameworkElement
    {
        public int Columns { get; set; } = 13;
        public int Rows { get; set; } = 3;
        public double Cell { get; set; } = 6.3;
        public double Gap { get; set; } = 1.7;
        public double GapX { get; set; } = -1;
        public double GapY { get; set; } = -1;
        public double Radius { get; set; } = 1.6;
        public bool Dots { get; set; }
        public IList<int> Levels { get; set; } = Array.Empty<int>();
        public Brush[] Palette { get; set; } = Array.Empty<Brush>();

        protected override void OnRender(DrawingContext dc)
        {
            try
            {
                var levels = Levels;
                if (levels is null || levels.Count == 0 || Palette.Length < 2) return;
                double gx = GapX >= 0 ? GapX : Gap;
                double gy = GapY >= 0 ? GapY : Gap;
                for (int i = 0; i < levels.Count; i++)
                {
                    int col = i % Columns, row = i / Columns;
                    if (row >= Rows) break;
                    int lv = Math.Clamp(levels[i], 0, Palette.Length - 1);
                    double x = col * (Cell + gx), y = row * (Cell + gy);
                    if (Dots)
                        dc.DrawEllipse(Palette[lv], null, new Point(x + Cell / 2, y + Cell / 2), Cell / 2, Cell / 2);
                    else
                        dc.DrawRoundedRectangle(Palette[lv], null, new Rect(x, y, Cell, Cell), Radius, Radius);
                }
            }
            catch { }
        }
    }
}

