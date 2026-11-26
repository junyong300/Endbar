using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Endbar.UI.Widgets;

/// <summary>One payout provider shown by the finance tiles.</summary>
public sealed class RevenueBrand
{
    public string Key = "";
    public string Name = "";
    /// <summary>Net revenue over the last 30 days (plain tile headline).</summary>
    public double Net30;
    /// <summary>Net revenue over the 14 charted days (chart tile headline).</summary>
    public double Net14;
    /// <summary>Change against the previous window, in percent.</summary>
    public double Delta;
    /// <summary>This month's share, used by the total revenue card.</summary>
    public double Month;
    /// <summary>Relative daily shape of the 14 day window.</summary>
    public double[] Shape = Array.Empty<double>();

    private double[]? _series;

    /// <summary>Daily net revenue for the 14 day window, scaled to <see cref="Net14"/>.</summary>
    public double[] Series
    {
        get
        {
            if (_series != null) return _series;
            var shape = Shape.Length > 1 ? Shape : new[] { 1.0, 1.0 };
            double sum = 0;
            foreach (var v in shape) sum += v;
            var series = new double[shape.Length];
            for (int i = 0; i < shape.Length; i++)
                series[i] = Math.Round(Net14 * shape[i] / Math.Max(0.0001, sum), 2);
            _series = series;
            return series;
        }
    }

    public double Today => Series.Length > 0 ? Series[^1] : 0;
    public double Week => Series.Length >= 7 ? Series.Skip(Series.Length - 7).Sum() : Series.Sum();
}

/// <summary>
/// Sample revenue data for the finance tiles - a seeded 14 day window per provider plus
/// the month's goal so the total revenue ring stays consistent with the store list.
/// </summary>
public sealed class RevenueStore
{
    private static RevenueStore? _i;
    public static RevenueStore I => _i ??= new RevenueStore();

    public const double DefaultGoal = 15000;

    public double Goal { get; set; } = DefaultGoal;
    public string MonthLabel { get; set; } = "Oct";
    public double MonthProgress { get; set; } = 63;

    public List<RevenueBrand> Brands { get; } = new();

    private RevenueStore()
    {
        Brands.Add(new RevenueBrand
        {
            Key = "dodo", Name = "Dodo Payments", Net30 = 3630, Net14 = 1101, Delta = 19, Month = 1218,
            Shape = new[] { 0.85, 0.95, 0.90, 0.82, 1.00, 0.95, 0.88, 0.90, 0.95, 1.02, 0.98, 1.15, 1.08, 1.20 }
        });
        Brands.Add(new RevenueBrand
        {
            Key = "lemon-squeezy", Name = "Lemon Squeezy", Net30 = 2970, Net14 = 812, Delta = 27, Month = 588,
            Shape = new[] { 0.85, 0.90, 0.88, 0.92, 0.90, 0.95, 0.98, 0.92, 1.05, 1.00, 1.08, 1.05, 1.10, 1.02 }
        });
        Brands.Add(new RevenueBrand
        {
            Key = "paddle", Name = "Paddle", Net30 = 8807, Net14 = 2272, Delta = 12, Month = 512,
            Shape = new[] { 0.85, 0.95, 0.90, 1.00, 0.92, 0.95, 0.88, 0.95, 0.92, 1.05, 1.08, 1.00, 0.85, 1.12 }
        });
        Brands.Add(new RevenueBrand
        {
            Key = "gumroad", Name = "Gumroad", Net30 = 1613, Net14 = 453, Delta = 36, Month = 257,
            Shape = new[] { 0.80, 0.90, 0.95, 0.90, 0.85, 0.95, 1.05, 0.92, 1.00, 0.95, 1.02, 1.10, 0.95, 1.25 }
        });
    }

    public RevenueBrand? Find(string key) => Brands.FirstOrDefault(b => b.Key == key);

    /// <summary>Month to date revenue = sum of the per store list (keeps the card honest).</summary>
    public double MonthRevenue => Brands.Sum(b => b.Month);

    /// <summary>Goal completion as a percentage, 0..100.</summary>
    public double GoalPercent => Goal <= 0 ? 0 : Math.Clamp(MonthRevenue / Goal * 100.0, 0, 100);

    public double Remaining => Math.Max(0, Goal - MonthRevenue);

    public IEnumerable<RevenueBrand> BySize => Brands.OrderByDescending(b => b.Month);
}

/// <summary>
/// Filled revenue line chart. Same look as the reference tiles: a smooth bright line in the
/// upper third of the box with a soft fade underneath and a dot on the newest point.
/// </summary>
public sealed class RevenueSpark : FrameworkElement
{
    private IList<double>? _values;
    private Brush _stroke = Brushes.LimeGreen;
    private Brush? _fill;
    private double _thickness = 1.6;
    private double _amplitude = 0.42;
    private bool _showDot = true;
    private Geometry? _line;
    private Geometry? _area;
    private Point _last;

    public IList<double>? Values { get => _values; set { _values = value; Rebuild(); } }
    public Brush Stroke { get => _stroke; set { _stroke = value; InvalidateVisual(); } }
    public Brush? Fill { get => _fill; set { _fill = value; InvalidateVisual(); } }
    public double Thickness { get => _thickness; set { _thickness = value; Rebuild(); } }
    /// <summary>How much of the height the curve itself may use (0..1) - rest is fade area.</summary>
    public double Amplitude { get => _amplitude; set { _amplitude = Math.Clamp(value, 0.05, 1); Rebuild(); } }
    public bool ShowDot { get => _showDot; set { _showDot = value; InvalidateVisual(); } }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Rebuild();
    }

    private void Rebuild()
    {
        _line = null;
        _area = null;
        var values = _values;
        double h = ActualHeight, w = ActualWidth;
        if (values is null || values.Count < 2 || w <= 1 || h <= 1)
        {
            InvalidateVisual();
            return;
        }
        double min = values.Min(), max = values.Max();
        if (max - min < 0.000001) { max = min + 1; min -= 0.5; }
        double pad = Math.Max(Thickness, 0.5);
        double band = Math.Max(1, (h - pad * 2) * Math.Clamp(Amplitude, 0.05, 1));
        double top = pad + ((h - pad * 2) - band) / 2;
        double usableW = Math.Max(1, w - pad * 2);
        var pts = new List<Point>(values.Count);
        for (int i = 0; i < values.Count; i++)
        {
            double x = pad + usableW * i / (values.Count - 1);
            double y = top + band - (values[i] - min) / (max - min) * band;
            pts.Add(new Point(x, y));
        }

        var fig = new PathFigure { StartPoint = pts[0], IsFilled = false, IsClosed = false };
        for (int i = 1; i < pts.Count; i++)
        {
            var prev = pts[i - 1];
            var cur = pts[i];
            double cx = (prev.X + cur.X) / 2;
            fig.Segments.Add(new BezierSegment(new Point(cx, prev.Y), new Point(cx, cur.Y), cur, true));
        }
        var line = new PathGeometry();
        line.Figures.Add(fig);
        _line = line;
        _last = pts[^1];

        var areaFig = new PathFigure { StartPoint = new Point(pts[0].X, h), IsFilled = true, IsClosed = true };
        areaFig.Segments.Add(new LineSegment(pts[0], false));
        foreach (var seg in fig.Segments) areaFig.Segments.Add(seg.Clone());
        areaFig.Segments.Add(new LineSegment(new Point(pts[^1].X, h), false));
        var area = new PathGeometry();
        area.Figures.Add(areaFig);
        _area = area;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_line is null) return;
        if (Fill is not null && _area is not null) dc.DrawGeometry(Fill, null, _area);
        var pen = new Pen(Stroke, Thickness)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        dc.DrawGeometry(null, pen, _line);
        if (ShowDot) dc.DrawEllipse(Stroke, null, _last, Thickness * 1.55, Thickness * 1.55);
    }
}

/// <summary>Brand marks and colours for the finance tiles.</summary>
public static class FinanceBrands
{
    public static Color ColorOf(string key) => key switch
    {
        "dodo" => Color.FromRgb(0xC6, 0xF2, 0x3C),
        "dodo-payments" => Color.FromRgb(0xC6, 0xF2, 0x3C),
        "lemon-squeezy" => Color.FromRgb(0x5B, 0x4B, 0xE6),
        "paddle" => Color.FromRgb(0xFD, 0xDD, 0x35),
        "gumroad" => Color.FromRgb(0x0C, 0x0C, 0x0E),
        "total-revenue" => Color.FromRgb(0xFF, 0x8A, 0x3D),
        _ => Color.FromRgb(0x3A, 0x3A, 0x40)
    };

    /// <summary>Same colour with a different alpha (gradient stops).</summary>
    public static Color Alpha(Color c, double alpha) =>
        Color.FromArgb((byte)Math.Clamp(alpha * 255, 0, 255), c.R, c.G, c.B);

    /// <summary>Circular brand badge with the brand mark (or its initial) inside.</summary>
    public static Border Badge(string key, double size)
    {
        var mark = new Grid { Width = size, Height = size };
        mark.Children.Add(Mark(key, size));
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = new SolidColorBrush(ColorOf(key)),
            Child = mark,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static FrameworkElement Mark(string key, double size)
    {
        switch (key)
        {
            case "dodo":
            case "dodo-payments":
                return DodoMark(size);
            case "lemon-squeezy":
                return LemonMark(size);
            case "paddle":
                return PaddleMark(size);
            case "gumroad":
                return GumroadMark(size);
            case "total-revenue":
                return Letter("$", size, Colors.White, 0.62, FontWeights.Bold);
            default:
                return Letter(key.Length > 0 ? key[..1].ToUpperInvariant() : "?", size, Colors.White, 0.6, FontWeights.Bold);
        }
    }

    private static TextBlock Letter(string text, double size, Color color, double ratio, FontWeight weight) => new()
    {
        Text = text,
        FontSize = size * ratio,
        FontWeight = weight,
        Foreground = new SolidColorBrush(color),
        FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"),
        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
        VerticalAlignment = System.Windows.VerticalAlignment.Center,
        TextAlignment = TextAlignment.Center
    };

    /// <summary>Dodo's bird head on lime.</summary>
    private static FrameworkElement DodoMark(double size)
    {
        double s = size;
        var canvas = new Canvas { Width = s, Height = s };
        // head and beak as one black silhouette
        var bird = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(
                $"M {s * 0.42} {s * 0.22} " +
                $"C {s * 0.62} {s * 0.22} {s * 0.70} {s * 0.34} {s * 0.70} {s * 0.46} " +
                $"C {s * 0.70} {s * 0.52} {s * 0.68} {s * 0.56} {s * 0.64} {s * 0.58} " +
                $"L {s * 0.88} {s * 0.60} L {s * 0.64} {s * 0.70} " +
                $"C {s * 0.56} {s * 0.80} {s * 0.40} {s * 0.82} {s * 0.30} {s * 0.72} " +
                $"C {s * 0.18} {s * 0.62} {s * 0.20} {s * 0.34} {s * 0.36} {s * 0.26} Z"),
            Fill = Brushes.Black
        };
        canvas.Children.Add(bird);
        var eye = new System.Windows.Shapes.Ellipse
        {
            Width = s * 0.12,
            Height = s * 0.12,
            Fill = new SolidColorBrush(Color.FromRgb(0xC6, 0xF2, 0x3C))
        };
        Canvas.SetLeft(eye, s * 0.38);
        Canvas.SetTop(eye, s * 0.38);
        canvas.Children.Add(eye);
        return canvas;
    }

    /// <summary>Lemon Squeezy's fan of yellow wedges.</summary>
    private static FrameworkElement LemonMark(double size)
    {
        double s = size;
        var canvas = new Canvas { Width = s, Height = s };
        var yellow = new SolidColorBrush(Color.FromRgb(0xFF, 0xC2, 0x33));
        double cx = s * 0.30, cy = s * 0.62;
        for (int i = 0; i < 3; i++)
        {
            double a = -1.15 + i * 0.62;
            double len = s * 0.34;
            double halfW = 0.20;
            var p0 = new Point(cx + Math.Cos(a - halfW) * s * 0.10, cy + Math.Sin(a - halfW) * s * 0.10);
            var p1 = new Point(cx + Math.Cos(a - halfW) * len, cy + Math.Sin(a - halfW) * len);
            var p2 = new Point(cx + Math.Cos(a + halfW) * len, cy + Math.Sin(a + halfW) * len);
            var p3 = new Point(cx + Math.Cos(a + halfW) * s * 0.10, cy + Math.Sin(a + halfW) * s * 0.10);
            var fig = new PathFigure { StartPoint = p0, IsFilled = true, IsClosed = true };
            fig.Segments.Add(new LineSegment(p1, true));
            fig.Segments.Add(new ArcSegment(p2, new Size(len * 0.45, len * 0.45), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(p3, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            canvas.Children.Add(new System.Windows.Shapes.Path { Data = geo, Fill = yellow });
        }
        canvas.Children.Add(new System.Windows.Shapes.Ellipse
        {
            Width = s * 0.16,
            Height = s * 0.16,
            Fill = yellow
        });
        Canvas.SetLeft(canvas.Children[canvas.Children.Count - 1], cx - s * 0.08);
        Canvas.SetTop(canvas.Children[canvas.Children.Count - 1], cy - s * 0.08);
        return canvas;
    }

    /// <summary>Paddle's P with its sparkle.</summary>
    private static FrameworkElement PaddleMark(double size)
    {
        double s = size;
        var g = new Grid { Width = s, Height = s };
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse($"M {s * 0.44} {s * 0.26} L {s * 0.52} {s * 0.26} A {s * 0.13} {s * 0.13} 0 0 1 {s * 0.52} {s * 0.52} L {s * 0.44} {s * 0.52} L {s * 0.44} {s * 0.72} L {s * 0.36} {s * 0.72} L {s * 0.36} {s * 0.26} Z"),
            Fill = Brushes.Black,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        });
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse($"M {s * 0.50} {s * 0.30} L {s * 0.535} {s * 0.395} L {s * 0.62} {s * 0.43} L {s * 0.535} {s * 0.465} L {s * 0.50} {s * 0.56} L {s * 0.465} {s * 0.465} L {s * 0.38} {s * 0.43} L {s * 0.465} {s * 0.395} Z"),
            Fill = Brushes.Black,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            VerticalAlignment = System.Windows.VerticalAlignment.Top
        });
        return g;
    }

    /// <summary>Gumroad's pink G badge with its pink ring.</summary>
    private static FrameworkElement GumroadMark(double size)
    {
        double s = size;
        var g = new Grid { Width = s, Height = s };
        g.Children.Add(new System.Windows.Shapes.Ellipse
        {
            Width = s * 0.74,
            Height = s * 0.74,
            Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0x90, 0xE8)),
            StrokeThickness = Math.Max(0.7, s * 0.075),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        });
        g.Children.Add(Letter("G", s, Color.FromRgb(0xFF, 0x90, 0xE8), 0.46, FontWeights.Bold));
        return g;
    }
}
