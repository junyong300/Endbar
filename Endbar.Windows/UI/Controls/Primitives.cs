using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Endbar.UI.Controls;

/// <summary>Circular progress ring. Content is centred inside.</summary>
public class Ring : ContentControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(Ring), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty RingBrushProperty = DependencyProperty.Register(
        nameof(RingBrush), typeof(Brush), typeof(Ring), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
        nameof(TrackBrush), typeof(Brush), typeof(Ring), new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(Ring), new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StartAngleProperty = DependencyProperty.Register(
        nameof(StartAngle), typeof(double), typeof(Ring), new FrameworkPropertyMetadata(-90.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CapProperty = DependencyProperty.Register(
        nameof(Cap), typeof(PenLineCap), typeof(Ring), new FrameworkPropertyMetadata(PenLineCap.Round, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public Brush RingBrush { get => (Brush)GetValue(RingBrushProperty); set => SetValue(RingBrushProperty, value); }
    public Brush TrackBrush { get => (Brush)GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public double StartAngle { get => (double)GetValue(StartAngleProperty); set => SetValue(StartAngleProperty, value); }
    public PenLineCap Cap { get => (PenLineCap)GetValue(CapProperty); set => SetValue(CapProperty, value); }

    public Ring()
    {
        HorizontalContentAlignment = HorizontalAlignment.Center;
        VerticalContentAlignment = VerticalAlignment.Center;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        double t = Thickness;
        double r = (size - t) / 2;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);

        if (TrackBrush is not null && TrackBrush.Opacity > 0.001)
            dc.DrawEllipse(null, new Pen(TrackBrush, t), center, r, r);

        double pct = Math.Clamp(Value / 100.0, 0, 1);
        if (pct > 0.0001)
        {
            double sweep = pct * 360;
            var geo = ArcGeometry(center, r, StartAngle, sweep);
            var pen = new Pen(RingBrush, t) { StartLineCap = Cap, EndLineCap = Cap };
            dc.DrawGeometry(null, pen, geo);
        }
        base.OnRender(dc);
    }

    public static Geometry ArcGeometry(Point center, double radius, double startDeg, double sweepDeg)
    {
        if (Math.Abs(sweepDeg) >= 359.99) sweepDeg = 359.99;
        double a0 = startDeg * Math.PI / 180;
        double a1 = (startDeg + sweepDeg) * Math.PI / 180;
        var p0 = new Point(center.X + radius * Math.Cos(a0), center.Y + radius * Math.Sin(a0));
        var p1 = new Point(center.X + radius * Math.Cos(a1), center.Y + radius * Math.Sin(a1));
        var fig = new PathFigure { StartPoint = p0, IsClosed = false, IsFilled = false };
        fig.Segments.Add(new ArcSegment(p1, new Size(radius, radius), 0, sweepDeg > 180,
            SweepDirection.Clockwise, true));
        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        geo.Freeze();
        return geo;
    }
}

/// <summary>Filled line chart used by the revenue / visitors / network tiles.</summary>
public class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IList<double>), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((Sparkline)d).Rebuild()));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Sparkline), new FrameworkPropertyMetadata(Brushes.LimeGreen, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(Sparkline), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(Sparkline), new FrameworkPropertyMetadata(1.6, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SmoothProperty = DependencyProperty.Register(
        nameof(Smooth), typeof(bool), typeof(Sparkline), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((Sparkline)d).Rebuild()));

    public static readonly DependencyProperty ShowDotProperty = DependencyProperty.Register(
        nameof(ShowDot), typeof(bool), typeof(Sparkline), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((Sparkline)d).Rebuild()));

    public static readonly DependencyProperty BaselineProperty = DependencyProperty.Register(
        nameof(Baseline), typeof(double), typeof(Sparkline), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((Sparkline)d).Rebuild()));

    public IList<double>? Values { get => (IList<double>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public bool Smooth { get => (bool)GetValue(SmoothProperty); set => SetValue(SmoothProperty, value); }
    public bool ShowDot { get => (bool)GetValue(ShowDotProperty); set => SetValue(ShowDotProperty, value); }
    public double Baseline { get => (double)GetValue(BaselineProperty); set => SetValue(BaselineProperty, value); }

    private Geometry? _line;
    private Geometry? _area;
    private Point _last;

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Rebuild();
        InvalidateVisual();
    }

    private void Rebuild()
    {
        var values = Values;
        if (values is null || values.Count < 2 || ActualWidth <= 1 || ActualHeight <= 1)
        {
            _line = null; _area = null; InvalidateVisual(); return;
        }
        double min = values.Min(), max = values.Max();
        if (max - min < 0.000001) { max = min + 1; min -= 0.5; }
        double pad = Thickness;
        double w = ActualWidth - pad * 2;
        double h = ActualHeight - pad * 2;
        var pts = new List<Point>();
        for (int i = 0; i < values.Count; i++)
        {
            double x = pad + w * i / (values.Count - 1);
            double y = pad + h - (values[i] - min) / (max - min) * h;
            pts.Add(new Point(x, y));
        }
        var fig = new PathFigure { StartPoint = pts[0], IsFilled = false, IsClosed = false };
        if (Smooth && pts.Count > 2)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                var prev = pts[i - 1];
                var cur = pts[i];
                double cx = (prev.X + cur.X) / 2;
                fig.Segments.Add(new BezierSegment(new Point(cx, prev.Y), new Point(cx, cur.Y), cur, true));
            }
        }
        else
        {
            for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
        }
        var line = new PathGeometry();
        line.Figures.Add(fig);
        _line = line;
        _last = pts[^1];

        var areaFig = new PathFigure { StartPoint = new Point(pts[0].X, ActualHeight), IsFilled = true, IsClosed = true };
        areaFig.Segments.Add(new LineSegment(pts[0], false));
        foreach (var seg in fig.Segments) areaFig.Segments.Add(seg.Clone());
        areaFig.Segments.Add(new LineSegment(new Point(pts[^1].X, ActualHeight), false));
        var area = new PathGeometry();
        area.Figures.Add(areaFig);
        _area = area;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_line is null) return;
        if (Fill is not null && _area is not null) dc.DrawGeometry(Fill, null, _area);
        var pen = new Pen(Stroke, Thickness) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawGeometry(null, pen, _line);
        if (ShowDot)
        {
            dc.DrawEllipse(Stroke, null, _last, Thickness * 1.7, Thickness * 1.7);
        }
    }
}

/// <summary>Dot grid used by month / day / year progress and battery dots.</summary>
public class DotMatrix : FrameworkElement
{
    public static readonly DependencyProperty CountProperty = DependencyProperty.Register(nameof(Count), typeof(int), typeof(DotMatrix),
        new FrameworkPropertyMetadata(24, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FilledProperty = DependencyProperty.Register(nameof(Filled), typeof(int), typeof(DotMatrix),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(int), typeof(DotMatrix),
        new FrameworkPropertyMetadata(7, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DotSizeProperty = DependencyProperty.Register(nameof(DotSize), typeof(double), typeof(DotMatrix),
        new FrameworkPropertyMetadata(5.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(nameof(Gap), typeof(double), typeof(DotMatrix),
        new FrameworkPropertyMetadata(3.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FilledBrushProperty = DependencyProperty.Register(nameof(FilledBrush), typeof(Brush), typeof(DotMatrix),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty EmptyBrushProperty = DependencyProperty.Register(nameof(EmptyBrush), typeof(Brush), typeof(DotMatrix),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)), FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FlowProperty = DependencyProperty.Register(nameof(Flow), typeof(Orientation), typeof(DotMatrix),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsRender));

    public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }
    public int Filled { get => (int)GetValue(FilledProperty); set => SetValue(FilledProperty, value); }
    public int Columns { get => (int)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public double DotSize { get => (double)GetValue(DotSizeProperty); set => SetValue(DotSizeProperty, value); }
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
    public Brush FilledBrush { get => (Brush)GetValue(FilledBrushProperty); set => SetValue(FilledBrushProperty, value); }
    public Brush EmptyBrush { get => (Brush)GetValue(EmptyBrushProperty); set => SetValue(EmptyBrushProperty, value); }
    public Orientation Flow { get => (Orientation)GetValue(FlowProperty); set => SetValue(FlowProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        int count = Math.Max(0, Count);
        if (count == 0) return;
        double d = DotSize, g = Gap;
        int cols = Flow == Orientation.Horizontal ? Math.Max(1, Columns) : (count + (int)Math.Ceiling(count / (double)Math.Max(1, (int)Math.Ceiling(count / (double)Math.Max(1, Columns)))) - 1) / Math.Max(1, (int)Math.Ceiling(count / (double)Math.Max(1, Columns)));
        if (Flow == Orientation.Vertical)
        {
            int rows = (int)Math.Ceiling(count / (double)Math.Max(1, Columns));
            cols = Columns;
            int useRows = rows;
            double totalH = useRows * d + (useRows - 1) * g;
            double totalW = cols * d + (cols - 1) * g;
            double ox = (ActualWidth - totalW) / 2;
            double oy = (ActualHeight - totalH) / 2;
            for (int i = 0; i < count; i++)
            {
                int c = i % cols, r = i / cols;
                var brush = i < Filled ? FilledBrush : EmptyBrush;
                dc.DrawEllipse(brush, null, new Point(ox + c * (d + g) + d / 2, oy + r * (d + g) + d / 2), d / 2, d / 2);
            }
            return;
        }
        cols = Math.Max(1, Columns);
        int rowsCount = (int)Math.Ceiling(count / (double)cols);
        double tw = cols * d + (cols - 1) * g;
        double th = rowsCount * d + (rowsCount - 1) * g;
        double startX = (ActualWidth - tw) / 2;
        double startY = (ActualHeight - th) / 2;
        for (int i = 0; i < count; i++)
        {
            int c = i % cols, r = i / cols;
            var brush = i < Filled ? FilledBrush : EmptyBrush;
            dc.DrawEllipse(brush, null, new Point(startX + c * (d + g) + d / 2, startY + r * (d + g) + d / 2), d / 2, d / 2);
        }
    }
}

/// <summary>Small bar chart for screen time hours etc.</summary>
public class BarChart : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(nameof(Values), typeof(IList<double>), typeof(BarChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(BarChart),
        new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty MutedBrushProperty = DependencyProperty.Register(nameof(MutedBrush), typeof(Brush), typeof(BarChart),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(nameof(Gap), typeof(double), typeof(BarChart),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(nameof(Radius), typeof(double), typeof(BarChart),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty MinBarProperty = DependencyProperty.Register(nameof(MinBar), typeof(double), typeof(BarChart),
        new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public IList<double>? Values { get => (IList<double>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public Brush Brush { get => (Brush)GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
    public Brush MutedBrush { get => (Brush)GetValue(MutedBrushProperty); set => SetValue(MutedBrushProperty, value); }
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
    public double Radius { get => (double)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }
    public double MinBar { get => (double)GetValue(MinBarProperty); set => SetValue(MinBarProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        var v = Values;
        if (v is null || v.Count == 0) return;
        double max = Math.Max(1, v.Max());
        double w = (ActualWidth - Gap * (v.Count - 1)) / v.Count;
        for (int i = 0; i < v.Count; i++)
        {
            double h = Math.Max(MinBar, v[i] / max * ActualHeight);
            double x = i * (w + Gap);
            var rect = new Rect(x, ActualHeight - h, Math.Max(1, w), h);
            dc.DrawRoundedRectangle(v[i] <= 0 ? MutedBrush : Brush, null, rect, Radius, Radius);
        }
    }
}

/// <summary>Seven-segment display (segment clock, flip clock).</summary>
public class SegmentDigits : FrameworkElement
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(SegmentDigits),
        new FrameworkPropertyMetadata("00:00", FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(SegmentDigits),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty OffBrushProperty = DependencyProperty.Register(nameof(OffBrush), typeof(Brush), typeof(SegmentDigits),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(22, 255, 255, 255)), FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ThinProperty = DependencyProperty.Register(nameof(Thin), typeof(double), typeof(SegmentDigits),
        new FrameworkPropertyMetadata(0.16, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(SegmentDigits),
        new FrameworkPropertyMetadata(0.16, FrameworkPropertyMetadataOptions.AffectsRender));

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public Brush Brush { get => (Brush)GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
    public Brush OffBrush { get => (Brush)GetValue(OffBrushProperty); set => SetValue(OffBrushProperty, value); }
    public double Thin { get => (double)GetValue(ThinProperty); set => SetValue(ThinProperty, value); }
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    // segment map: a b c d e f g
    private static readonly Dictionary<char, string> Map = new()
    {
        ['0'] = "abcdef", ['1'] = "bc", ['2'] = "abged", ['3'] = "abgcd", ['4'] = "fgbc",
        ['5'] = "afgcd", ['6'] = "afgedc", ['7'] = "abc", ['8'] = "abcdefg", ['9'] = "abcdfg",
        ['-'] = "g", [' '] = ""
    };

    protected override void OnRender(DrawingContext dc)
    {
        var text = Text ?? "";
        int digits = 0; foreach (var c in text) if (Map.ContainsKey(c)) digits++;
        if (digits == 0) return;
        double charW = ActualHeight * 0.55;
        double totalW = 0;
        foreach (var c in text) totalW += Map.ContainsKey(c) ? charW + Spacing * ActualHeight : charW * 0.4;
        double x = (ActualWidth - totalW) / 2;
        double t = Thin * ActualHeight;
        foreach (var c in text)
        {
            if (!Map.ContainsKey(c)) { x += charW * 0.4; continue; }
            var on = Map[c];
            DrawDigit(dc, x, 0, charW, ActualHeight, t, on);
            x += charW + Spacing * ActualHeight;
        }
    }

    private void DrawDigit(DrawingContext dc, double x, double y, double w, double h, double t, string on)
    {
        double hw = h / 2;
        void H(string seg, double cx, double cy, double len)
        {
            var brush = on.Contains(seg) ? Brush : OffBrush;
            var p = new Point(cx, cy);
            var rect = new Rect(p.X - len / 2, p.Y - t / 2, len, t);
            dc.DrawRoundedRectangle(brush, null, rect, t / 2, t / 2);
        }
        void V(string seg, double cx, double cy, double len)
        {
            var brush = on.Contains(seg) ? Brush : OffBrush;
            var rect = new Rect(cx - t / 2, cy - len / 2, t, len);
            dc.DrawRoundedRectangle(brush, null, rect, t / 2, t / 2);
        }
        double segLen = w * 0.78;
        H("a", x + w / 2, y + t * 0.5, segLen);
        H("g", x + w / 2, y + h / 2, segLen);
        H("d", x + w / 2, y + h - t * 0.5, segLen);
        V("f", x + t * 0.5, y + h * 0.27, hw * 0.8);
        V("b", x + w - t * 0.5, y + h * 0.27, hw * 0.8);
        V("e", x + t * 0.5, y + h * 0.73, hw * 0.8);
        V("c", x + w - t * 0.5, y + h * 0.73, hw * 0.8);
    }
}

/// <summary>Scrolling text for titles that do not fit.</summary>
public class Marquee : ContentControl
{
    private TranslateTransform _transform = new();
    private Storyboard? _story;

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        RenderTransform = _transform;
        Start();
    }

    private void Start()
    {
        _story?.Stop();
        _transform = new TranslateTransform();
        RenderTransform = _transform;
        if (Content is not FrameworkElement fe) return;
        fe.Measure(new Size(double.PositiveInfinity, ActualHeight));
        double overflow = fe.DesiredSize.Width - ActualWidth;
        if (overflow <= 4) return;
        var anim = new DoubleAnimation(0, -overflow, TimeSpan.FromMilliseconds(overflow * 40))
        {
            BeginTime = TimeSpan.FromSeconds(1.2),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        _transform.BeginAnimation(TranslateTransform.XProperty, anim);
    }
}

public static class Fmt
{
    public static string Money(double value, bool compact = false)
    {
        if (compact && Math.Abs(value) >= 1000)
        {
            if (Math.Abs(value) >= 1_000_000) return "$" + (value / 1_000_000).ToString("0.#", CultureInfo.InvariantCulture) + "m";
            return "$" + (value / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k";
        }
        return "$" + value.ToString("#,##0.##", CultureInfo.InvariantCulture);
    }

    public static string Number(double v)
    {
        if (Math.Abs(v) >= 1_000_000) return (v / 1_000_000).ToString("0.#", CultureInfo.InvariantCulture) + "m";
        if (Math.Abs(v) >= 10_000) return (v / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k";
        return v.ToString("#,##0", CultureInfo.InvariantCulture);
    }

    public static string Bytes(double bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        int i = 0;
        while (bytes >= 1024 && i < units.Length - 1) { bytes /= 1024; i++; }
        return (i >= 3 ? bytes.ToString("0.#", CultureInfo.InvariantCulture) : bytes.ToString("0", CultureInfo.InvariantCulture)) + " " + units[i];
    }

    public static string Speed(double bytesPerSecond)
    {
        string[] units = { "B/s", "KB/s", "MB/s", "GB/s" };
        int i = 0;
        while (bytesPerSecond >= 1024 && i < units.Length - 1) { bytesPerSecond /= 1024; i++; }
        return (bytesPerSecond >= 100 ? bytesPerSecond.ToString("0", CultureInfo.InvariantCulture)
            : bytesPerSecond.ToString("0.#", CultureInfo.InvariantCulture)) + " " + units[i];
    }

    public static string Duration(TimeSpan t)
    {
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m";
        if (t.TotalMinutes >= 1) return $"{(int)t.TotalMinutes}m";
        return $"{(int)t.TotalSeconds}s";
    }

    public static string Clock(DateTime now, bool hour12, bool seconds)
    {
        var s = hour12 ? now.ToString(seconds ? "h:mm:ss" : "h:mm", System.Globalization.CultureInfo.InvariantCulture) : now.ToString(seconds ? "HH:mm:ss" : "HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        return s;
    }

    public static string AmPm(DateTime now) => now.ToString("tt", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();

    public static string Relative(DateTime target, DateTime now)
    {
        var d = target - now;
        string prefix = d.TotalSeconds < 0 ? "ago" : "in";
        var abs = d.Duration();
        string span;
        if (abs.TotalMinutes < 1) span = "now";
        else if (abs.TotalMinutes < 60) span = $"{(int)abs.TotalMinutes}m";
        else if (abs.TotalHours < 24) span = $"{(int)abs.TotalHours}h {abs.Minutes:00}m";
        else span = $"{(int)abs.TotalDays}d";
        return span == "now" ? "now" : $"{prefix} {span}";
    }
}


