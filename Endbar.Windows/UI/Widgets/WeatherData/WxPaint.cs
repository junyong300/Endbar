using System.Windows;
using System.Windows.Media;

namespace Endbar.UI.Widgets;

/// <summary>Which weather shape a <see cref="WxIcon"/> paints.</summary>
public enum WxKind { Sun, Moon, SunCloud, Cloud, Rain, Snow, Thunder, Wind, Droplet, SunriseIcon, SunsetIcon, SunOutline }

/// <summary>
/// Tiny vector weather glyphs. Everything is drawn from geometry so it stays crisp at the
/// 44 px design height (and at the 10-21 px the tiles actually use), in every theme colour.
/// </summary>
public static class WxPaint
{
    // ---- palette (product colours, not theme dependent) ----
    public static readonly Color SunLight = Color.FromRgb(0xFF, 0xE1, 0x6B);
    public static readonly Color SunMid = Color.FromRgb(0xFF, 0xC8, 0x1E);
    public static readonly Color SunDeep = Color.FromRgb(0xFF, 0xAE, 0x00);
    public static readonly Color MoonLight = Color.FromRgb(0xFF, 0xEC, 0xA8);
    public static readonly Color MoonDeep = Color.FromRgb(0xEF, 0xC2, 0x4D);
    public static readonly Color MoonPale = Color.FromRgb(0xF9, 0xE7, 0xA2);
    public static readonly Color WindBlue = Color.FromRgb(0x4F, 0xC3, 0xF7);
    public static readonly Color DropBlue = Color.FromRgb(0x3E, 0xA8, 0xF5);
    public static readonly Color HlOrange = Color.FromRgb(0xFF, 0xA7, 0x26);
    public static readonly Color RainBlue = Color.FromRgb(0x4F, 0xC3, 0xF7);

    private static Brush SunSphere()
    {
        var b = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.34, 0.30),
            Center = new Point(0.42, 0.40),
            RadiusX = 0.78,
            RadiusY = 0.78
        };
        b.GradientStops.Add(new GradientStop(SunLight, 0));
        b.GradientStops.Add(new GradientStop(SunMid, 0.62));
        b.GradientStops.Add(new GradientStop(SunDeep, 1));
        b.Freeze();
        return b;
    }

    private static Brush MoonSphere()
    {
        var b = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.34, 0.30),
            Center = new Point(0.44, 0.40),
            RadiusX = 0.80,
            RadiusY = 0.80
        };
        b.GradientStops.Add(new GradientStop(MoonLight, 0));
        b.GradientStops.Add(new GradientStop(MoonPale, 0.55));
        b.GradientStops.Add(new GradientStop(MoonDeep, 1));
        b.Freeze();
        return b;
    }

    private static Brush DropBrush()
    {
        var b = new LinearGradientBrush(DropBlue, Color.FromRgb(0x2E, 0x9B, 0xEA), 90);
        b.Freeze();
        return b;
    }

    private static Brush CloudBrush()
    {
        var b = new LinearGradientBrush(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xD8, 0xE2, 0xEE), 90);
        b.Freeze();
        return b;
    }

    // ---- shapes -------------------------------------------------------------

    /// <summary>Filled sun sphere with 8 rounded rays.</summary>
    public static void Sun(DrawingContext dc, Rect box, Brush? rayBrush = null, bool rays = true)
    {
        double s = Math.Min(box.Width, box.Height);
        var c = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
        if (rays)
        {
            var pen = new Pen(rayBrush ?? new SolidColorBrush(SunMid), 0.075 * s)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                // ink reaches 0.30..0.50 of the box once the round caps are added
                double r0 = (i % 2 == 0 ? 0.337 : 0.347) * s;
                double r1 = (i % 2 == 0 ? 0.463 : 0.443) * s;
                dc.DrawLine(pen,
                    new Point(c.X + r0 * Math.Cos(a), c.Y + r0 * Math.Sin(a)),
                    new Point(c.X + r1 * Math.Cos(a), c.Y + r1 * Math.Sin(a)));
            }
        }
        double rc = 0.238 * s;
        dc.DrawEllipse(SunSphere(), null, c, rc, rc);
    }

    /// <summary>Crescent moon with a little star, pale gold.</summary>
    public static void Moon(DrawingContext dc, Rect box, bool pale = false)
    {
        double s = Math.Min(box.Width, box.Height);
        var c = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
        double rm = 0.48 * s;
        var disc = new EllipseGeometry(c, rm, rm);
        var bite = new EllipseGeometry(new Point(c.X + 0.62 * rm, c.Y - 0.60 * rm), 0.94 * rm, 0.94 * rm);
        var crescent = new CombinedGeometry(GeometryCombineMode.Exclude, disc, bite);
        crescent.Freeze();
        dc.DrawGeometry(pale ? new SolidColorBrush(MoonPale) : MoonSphere(), null, crescent);
        double dr = 0.085 * s;
        dc.DrawEllipse(new SolidColorBrush(pale ? MoonPale : MoonLight), null,
            new Point(c.X + 0.80 * rm, c.Y - 0.84 * rm), dr, dr);
    }

    /// <summary>Cloud silhouette (flat bottom) inside <paramref name="box"/>.</summary>
    public static Geometry CloudGeometry(Rect box)
    {
        double w = box.Width, h = box.Height;
        var g = new GeometryGroup { FillRule = FillRule.Nonzero };
        g.Children.Add(new RectangleGeometry(new Rect(box.X + 0.035 * w, box.Y + 0.46 * h, 0.93 * w, 0.54 * h), 0.24 * h, 0.24 * h));
        g.Children.Add(new EllipseGeometry(new Point(box.X + 0.28 * w, box.Y + 0.50 * h), 0.255 * w, 0.31 * h));
        g.Children.Add(new EllipseGeometry(new Point(box.X + 0.51 * w, box.Y + 0.33 * h), 0.275 * w, 0.33 * h));
        g.Children.Add(new EllipseGeometry(new Point(box.X + 0.75 * w, box.Y + 0.52 * h), 0.225 * w, 0.27 * h));
        g.Freeze();
        return g;
    }

    public static void Cloud(DrawingContext dc, Rect box) => dc.DrawGeometry(CloudBrush(), null, CloudGeometry(box));

    /// <summary>Sun behind, cloud in front: "partly cloudy".</summary>
    public static void SunCloud(DrawingContext dc, Rect box)
    {
        double s = Math.Min(box.Width, box.Height);
        var sunBox = new Rect(box.X + 0.40 * s, box.Y - 0.02 * s, 0.62 * s, 0.62 * s);
        Sun(dc, sunBox);
        Cloud(dc, new Rect(box.X + 0.02 * s, box.Y + 0.36 * s, 0.98 * s, 0.64 * s));
    }

    public static void Rain(DrawingContext dc, Rect box)
    {
        double s = Math.Min(box.Width, box.Height);
        Cloud(dc, new Rect(box.X, box.Y, box.Width, 0.72 * s));
        var pen = new Pen(new SolidColorBrush(RainBlue), 0.085 * s)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        for (int i = 0; i < 3; i++)
        {
            double x = box.X + (0.30 + i * 0.20) * box.Width;
            dc.DrawLine(pen, new Point(x, box.Y + 0.80 * s), new Point(x - 0.05 * s, box.Y + 0.97 * s));
        }
    }

    public static void Snow(DrawingContext dc, Rect box)
    {
        double s = Math.Min(box.Width, box.Height);
        Cloud(dc, new Rect(box.X, box.Y, box.Width, 0.72 * s));
        var brush = new SolidColorBrush(WindBlue);
        for (int i = 0; i < 3; i++)
        {
            double x = box.X + (0.30 + i * 0.20) * box.Width;
            dc.DrawEllipse(brush, null, new Point(x, box.Y + 0.89 * s), 0.055 * s, 0.055 * s);
        }
    }

    public static void Thunder(DrawingContext dc, Rect box)
    {
        double s = Math.Min(box.Width, box.Height);
        Cloud(dc, new Rect(box.X, box.Y, box.Width, 0.72 * s));
        var bolt = new StreamGeometry();
        using (var g = bolt.Open())
        {
            g.BeginFigure(new Point(box.X + 0.54 * box.Width, box.Y + 0.68 * s), true, true);
            g.LineTo(new Point(box.X + 0.40 * box.Width, box.Y + 0.86 * s), true, false);
            g.LineTo(new Point(box.X + 0.50 * box.Width, box.Y + 0.86 * s), true, false);
            g.LineTo(new Point(box.X + 0.45 * box.Width, box.Y + 1.00 * s), true, false);
            g.LineTo(new Point(box.X + 0.63 * box.Width, box.Y + 0.80 * s), true, false);
            g.LineTo(new Point(box.X + 0.53 * box.Width, box.Y + 0.80 * s), true, false);
        }
        bolt.Freeze();
        dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x1E)), null, bolt);
    }

    /// <summary>Thin outlined sun (the small grey glyph in the 7-days header).</summary>
    public static void SunOutline(DrawingContext dc, Rect box, Brush brush)
    {
        double s = Math.Min(box.Width, box.Height);
        var c = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
        double t = 0.082 * s;
        var pen = new Pen(brush, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawEllipse(null, pen, c, 0.245 * s, 0.245 * s);
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4;
            double r0 = 0.36 * s, r1 = 0.455 * s;
            dc.DrawLine(pen,
                new Point(c.X + r0 * Math.Cos(a), c.Y + r0 * Math.Sin(a)),
                new Point(c.X + r1 * Math.Cos(a), c.Y + r1 * Math.Sin(a)));
        }
    }

    /// <summary>Wind: three rounded lines with curled ends.</summary>
    public static void Wind(DrawingContext dc, Rect box, Brush? brush = null)
    {
        double w = box.Width, h = box.Height;
        double t = 0.125 * h;
        var pen = new Pen(brush ?? new SolidColorBrush(WindBlue), t)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        double r = 0.19 * h;
        // top line: straight, then a hook curling up and back
        LineWithHook(dc, pen, new Point(box.X + 0.02 * w, box.Y + 0.38 * h), box.X + 0.62 * w, box.Y + 0.38 * h, r);
        // middle line: longer, hook up
        LineWithHook(dc, pen, new Point(box.X + 0.02 * w, box.Y + 0.62 * h), box.X + 0.80 * w, box.Y + 0.62 * h, r);
        // bottom line: short, hook up
        LineWithHook(dc, pen, new Point(box.X + 0.12 * w, box.Y + 0.86 * h), box.X + 0.56 * w, box.Y + 0.86 * h, r);
    }

    private static void LineWithHook(DrawingContext dc, Pen pen, Point from, double endX, double y, double r)
    {
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(from, false, false);
            g.LineTo(new Point(endX, y), true, false);
            // hook curling up and back over the line end
            g.ArcTo(new Point(endX - 0.12 * r, y - 2 * r), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, true);
        }
        geo.Freeze();
        dc.DrawGeometry(null, pen, geo);
    }

    /// <summary>Filled water droplet.</summary>
    public static void Droplet(DrawingContext dc, Rect box)
    {
        double w = box.Width, h = box.Height;
        var fig = new PathFigure { StartPoint = new Point(box.X + 0.50 * w, box.Y + 0.02 * h), IsClosed = true, IsFilled = true };
        fig.Segments.Add(new BezierSegment(
            new Point(box.X + 0.63 * w, box.Y + 0.22 * h),
            new Point(box.X + 0.90 * w, box.Y + 0.44 * h),
            new Point(box.X + 0.90 * w, box.Y + 0.63 * h), true));
        fig.Segments.Add(new ArcSegment(new Point(box.X + 0.10 * w, box.Y + 0.63 * h),
            new Size(0.40 * w, 0.37 * h), 0, true, SweepDirection.Clockwise, true));
        fig.Segments.Add(new BezierSegment(
            new Point(box.X + 0.10 * w, box.Y + 0.44 * h),
            new Point(box.X + 0.37 * w, box.Y + 0.22 * h),
            new Point(box.X + 0.50 * w, box.Y + 0.02 * h), true));
        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        geo.Freeze();
        dc.DrawGeometry(DropBrush(), null, geo);
    }

    /// <summary>Sun on the horizon with an arrow: sunrise (up) or sunset (down).</summary>
    public static void Horizon(DrawingContext dc, Rect box, bool rise)
    {
        double w = box.Width, h = box.Height;
        double t = 0.105 * w;
        var brush = new SolidColorBrush(HlOrange);
        var pen = new Pen(brush, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        // horizon line
        dc.DrawLine(pen, new Point(box.X + 0.04 * w, box.Y + 0.84 * h), new Point(box.X + 0.96 * w, box.Y + 0.84 * h));
        // dome sitting on the horizon
        var dome = new StreamGeometry();
        using (var g = dome.Open())
        {
            g.BeginFigure(new Point(box.X + 0.17 * w, box.Y + 0.84 * h), false, false);
            g.ArcTo(new Point(box.X + 0.83 * w, box.Y + 0.84 * h), new Size(0.33 * w, 0.33 * h), 0, false, SweepDirection.Clockwise, true, true);
        }
        dome.Freeze();
        dc.DrawGeometry(null, pen, dome);
        // arrow through the middle
        double midX = box.X + 0.50 * w;
        var head = new StreamGeometry();
        if (rise)
        {
            dc.DrawLine(pen, new Point(midX, box.Y + 0.62 * h), new Point(midX, box.Y + 0.26 * h));
            using (var g = head.Open())
            {
                g.BeginFigure(new Point(midX - 0.11 * w, box.Y + 0.40 * h), true, true);
                g.LineTo(new Point(midX, box.Y + 0.18 * h), true, false);
                g.LineTo(new Point(midX + 0.11 * w, box.Y + 0.40 * h), true, false);
            }
        }
        else
        {
            dc.DrawLine(pen, new Point(midX, box.Y + 0.52 * h), new Point(midX, box.Y + 0.83 * h));
            using (var g = head.Open())
            {
                g.BeginFigure(new Point(midX - 0.11 * w, box.Y + 0.70 * h), true, true);
                g.LineTo(new Point(midX, box.Y + 0.93 * h), true, false);
                g.LineTo(new Point(midX + 0.11 * w, box.Y + 0.70 * h), true, false);
            }
        }
        head.Freeze();
        dc.DrawGeometry(brush, null, head);
    }

    /// <summary>The bitcoin mark: a B whose stem runs above and below the bowl.</summary>
    public static void Bitcoin(DrawingContext dc, Rect box, Brush brush)
    {
        double w = box.Width, h = box.Height;
        var ft = new System.Windows.Media.FormattedText("B", System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            h * 0.90, brush, 1.0);
        double bw = ft.WidthIncludingTrailingWhitespace;
        double bx = box.X + (w - bw) / 2;
        double barW = Math.Max(0.9, bw * 0.17);
        // two thin strokes continue the stem above and below the bowl
        dc.DrawRectangle(brush, null, new Rect(bx + bw * 0.055, box.Y + h * 0.01, barW, h * 0.17));
        dc.DrawRectangle(brush, null, new Rect(bx + bw * 0.055, box.Y + h * 0.82, barW, h * 0.17));
        dc.DrawText(ft, new Point(bx, box.Y + (h - ft.Height) / 2 + h * 0.03));
    }

    /// <summary>Solid up/down triangle (market change arrows).</summary>
    public static void Triangle(DrawingContext dc, Rect box, Brush brush, bool up)
    {
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            if (up)
            {
                g.BeginFigure(new Point(box.X, box.Y + box.Height), true, true);
                g.LineTo(new Point(box.X + box.Width / 2, box.Y), true, false);
                g.LineTo(new Point(box.X + box.Width, box.Y + box.Height), true, false);
            }
            else
            {
                g.BeginFigure(new Point(box.X, box.Y), true, true);
                g.LineTo(new Point(box.X + box.Width / 2, box.Y + box.Height), true, false);
                g.LineTo(new Point(box.X + box.Width, box.Y), true, false);
            }
        }
        geo.Freeze();
        dc.DrawGeometry(brush, null, geo);
    }
}

/// <summary>Paints one weather glyph at the size it is given.</summary>
public sealed class WxIcon : FrameworkElement
{
    public WxKind Kind { get; set; }
    public Brush? Tint { get; set; }
    public bool PaleMoon { get; set; }

    public WxIcon(WxKind kind, double size)
    {
        Kind = kind;
        Width = size;
        Height = size;
        SnapsToDevicePixels = false;
    }

    public void Set(WxKind kind)
    {
        if (Kind == kind) return;
        Kind = kind;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0.5 || h <= 0.5) return;
        var box = new Rect(0, 0, w, h);
        switch (Kind)
        {
            case WxKind.Sun: WxPaint.Sun(dc, box); break;
            case WxKind.Moon: WxPaint.Moon(dc, box, PaleMoon); break;
            case WxKind.SunCloud: WxPaint.SunCloud(dc, box); break;
            case WxKind.Cloud: WxPaint.Cloud(dc, box); break;
            case WxKind.Rain: WxPaint.Rain(dc, box); break;
            case WxKind.Snow: WxPaint.Snow(dc, box); break;
            case WxKind.Thunder: WxPaint.Thunder(dc, box); break;
            case WxKind.Wind: WxPaint.Wind(dc, box, Tint); break;
            case WxKind.Droplet: WxPaint.Droplet(dc, box); break;
            case WxKind.SunriseIcon: WxPaint.Horizon(dc, box, true); break;
            case WxKind.SunsetIcon: WxPaint.Horizon(dc, box, false); break;
            case WxKind.SunOutline: WxPaint.SunOutline(dc, box, Tint ?? new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0x9E))); break;
        }
    }
}

/// <summary>
/// Sunrise → sunset day arc: the travelled part glows, the rest stays dim, the sun dot marks
/// "now". Used by the sunrise-and-sunset tile.
/// </summary>
public sealed class WxSunArc : FrameworkElement
{
    private double _progress = 0.5;
    public double Progress
    {
        get => _progress;
        set
        {
            double v = Math.Clamp(value, 0, 1);
            if (Math.Abs(v - _progress) < 0.0005) return;
            _progress = v;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 4 || h <= 3) return;

        Point At(double t)
        {
            double x = w * (0.012 + 0.976 * t);
            double y = h * (0.90 - 0.83 * Math.Sin(Math.PI * t));
            return new Point(x, y);
        }

        Geometry Path(double t0, double t1)
        {
            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                var p0 = At(t0);
                g.BeginFigure(p0, false, false);
                int steps = 24;
                for (int i = 1; i <= steps; i++)
                    g.LineTo(At(t0 + (t1 - t0) * i / steps), true, true);
            }
            geo.Freeze();
            return geo;
        }

        // dim remainder of the day
        var dim = new Pen(new SolidColorBrush(Color.FromArgb(0x9E, 0x55, 0x55, 0x58)), 0.19 * h)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        dc.DrawGeometry(null, dim, Path(0, 1));

        // bright travelled part
        var bright = new LinearGradientBrush(
            Color.FromRgb(0xFF, 0x9F, 0x2E), Color.FromRgb(0xFF, 0xDA, 0x8A), new Point(0, 0.6), new Point(1, 0));
        var pen = new Pen(bright, 0.21 * h)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        if (_progress > 0.002) dc.DrawGeometry(null, pen, Path(0, _progress));

        // sun dot with glow
        var p = At(_progress);
        double r = 0.245 * h;
        var glow = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0xB4, 0xFF, 0xDE, 0x3D), 0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xDE, 0x3D), 1));
        bool daylight = _progress > 0.001 && _progress < 0.999;
        if (!daylight)
        {
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x8C, 0xFF, 0xC8, 0x4D)), null, p, r * 0.82, r * 0.82);
            return;
        }
        dc.DrawEllipse(glow, null, p, r * 2.3, r * 1.9);
        dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xFF, 0xDE, 0x3D)), null, p, r, r);
    }
}

/// <summary>Glossy sun-behind-cloud artwork for the weather-status tile (clipped by the card).</summary>
public sealed class WxStatusArt : FrameworkElement
{
    public bool ShowCloud { get; set; } = true;
    public WxKind BaseKind { get; set; } = WxKind.SunCloud;

    private Point SunCenter => new(ActualWidth * 0.945, ActualHeight * 0.445);
    private double SunRadius => ActualHeight * 0.173;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 4 || h <= 4) return;
        var c = SunCenter;
        double r = SunRadius;

        // soft blue halo behind the sun
        var halo = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(0x66, 0x8F, 0xC4, 0xF2), 0));
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0x8F, 0xC4, 0xF2), 1));
        dc.DrawEllipse(halo, null, c, r * 2.5, r * 2.5);

        bool overcast = BaseKind is WxKind.Cloud or WxKind.Rain or WxKind.Snow or WxKind.Thunder;
        bool night = BaseKind == WxKind.Moon;
        if (night)
        {
            WxPaint.Moon(dc, new Rect(c.X - r * 1.55, c.Y - r * 1.55, r * 3.1, r * 3.1));
        }
        else if (!overcast)
        {
            // rays
            var rayPen = new Pen(new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x1E)), r * 0.30)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                double r0 = r * 1.22, r1 = r * 1.95;
                dc.DrawLine(rayPen,
                    new Point(c.X + r0 * Math.Cos(a), c.Y + r0 * Math.Sin(a)),
                    new Point(c.X + r1 * Math.Cos(a), c.Y + r1 * Math.Sin(a)));
            }
            var sun = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.34, 0.30),
                Center = new Point(0.42, 0.40),
                RadiusX = 0.80,
                RadiusY = 0.80
            };
            sun.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xEE, 0x8A), 0));
            sun.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xD1, 0x36), 0.45));
            sun.GradientStops.Add(new GradientStop(Color.FromRgb(0xF7, 0xA9, 0x1A), 1));
            dc.DrawEllipse(sun, null, c, r, r);
        }
        else
        {
            // overcast: a bright disc behind the front cloud
            var disc = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.36, 0.32),
                Center = new Point(0.44, 0.42),
                RadiusX = 0.8,
                RadiusY = 0.8
            };
            disc.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xEE, 0x9C), 0));
            disc.GradientStops.Add(new GradientStop(Color.FromRgb(0xE8, 0xEE, 0xF5), 1));
            dc.DrawEllipse(disc, null, c, r * 1.35, r * 1.35);
        }

        if (ShowCloud && !night)
        {
            // front cloud: white top, cool grey bottom, sitting on the card edge
            var box = new Rect(w * 0.755, h * 0.45, w * 0.245, h * 0.56);
            var geo = WxPaint.CloudGeometry(box);
            var fill = new LinearGradientBrush(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xCF, 0xDE, 0xEC), 90);
            var outline = new Pen(new SolidColorBrush(Color.FromRgb(0xF2, 0xF7, 0xFC)), Math.Max(0.7, h * 0.022));
            dc.DrawGeometry(fill, outline, geo);
        }
    }
}

