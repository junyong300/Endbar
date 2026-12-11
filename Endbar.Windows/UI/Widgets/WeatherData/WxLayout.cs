using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

public enum WxAlign { Left, Center, Right }

/// <summary>
/// Absolute text placement for the tiles. The reference renders were measured as
/// "cap-top" positions (top of the capital letters), which is what these helpers take:
/// the TextBlock offset is derived from real font metrics so nothing has to be nudged.
/// </summary>
public static class WxText
{
    private const double CapHeight = 0.70; // Segoe UI cap height in em
    /// <summary>The reference renders were measured on glyph ink, so the cap-top nudge keeps ink aligned.</summary>
    private const double CapBias = -0.75;
    /// <summary>WPF snaps glyph origins to device pixels; this centres the residual.</summary>
    private const double InkX = -0.5;

    private static FormattedText Format(string text, double size, FontWeight weight, FontFamily family) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal),
            size, Brushes.White, 1.0);

    /// <summary>Left/right edge of the painted ink relative to the text origin (0 = advances are not ink).</summary>
    private static (double Left, double Right) Ink(FormattedText ft)
    {
        try
        {
            var geo = ft.BuildGeometry(new Point(0, 0));
            if (geo != null && !geo.IsEmpty())
            {
                var b = geo.Bounds;
                return (b.Left, b.Right);
            }
        }
        catch { }
        return (0, ft.WidthIncludingTrailingWhitespace);
    }

    public static double Measure(string text, double size, FontWeight weight, FontFamily? family = null)
    {
        try
        {
            var ft = Format(text, size, weight, family ?? Ui.TxtFont);
            var (l, r) = Ink(ft);
            return r - l;
        }
        catch { return text.Length * size * 0.55; }
    }

    private static double OriginX(FormattedText ft, double anchor, WxAlign align)
    {
        var (left, right) = Ink(ft);
        return align switch
        {
            WxAlign.Center => anchor - (left + right) / 2 + InkX,
            WxAlign.Right => anchor - right + InkX,
            _ => anchor - left + InkX
        };
    }

    /// <summary>Adds a text run whose capital letters start at <paramref name="capTop"/> and whose ink is placed at <paramref name="anchor"/>.</summary>
    public static TextBlock Add(Canvas canvas, string text, double size, double anchor, double capTop,
        Brush? brush = null, FontWeight? weight = null, WxAlign align = WxAlign.Left, FontFamily? family = null)
    {
        var w = weight ?? FontWeights.Normal;
        var f = family ?? Ui.TxtFont;
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = w,
            FontFamily = f,
            Foreground = brush ?? Theme.Brush("Eb.Text"),
            TextTrimming = TextTrimming.None
        };
        double x = anchor, capOffset = size * 0.30;
        try
        {
            var ft = Format(text, size, w, f);
            x = OriginX(ft, anchor, align);
            capOffset = ft.Baseline - size * CapHeight;
        }
        catch { }
        Canvas.SetLeft(tb, x);
        Canvas.SetTop(tb, capTop - capOffset + CapBias);
        canvas.Children.Add(tb);
        return tb;
    }

    /// <summary>Re-places a run after its text changed.</summary>
    public static void Move(TextBlock tb, Canvas canvas, double anchor, WxAlign align)
    {
        double x = anchor;
        try { x = OriginX(Format(tb.Text ?? "", tb.FontSize, tb.FontWeight, tb.FontFamily), anchor, align); }
        catch { }
        Canvas.SetLeft(tb, x);
    }
}

/// <summary>WMO weather code → glyph, condition label, day/night.</summary>
public static class WxUi
{
    public static WxKind KindFor(int code, bool night)
    {
        if (night)
            return code switch
            {
                >= 3 and <= 48 => WxKind.Cloud,
                >= 51 and <= 82 => WxKind.Rain,
                >= 85 and <= 86 => WxKind.Snow,
                >= 95 => WxKind.Thunder,
                _ => WxKind.Moon
            };
        return code switch
        {
            0 or 1 => WxKind.Sun,
            2 => WxKind.SunCloud,
            3 or 45 or 48 => WxKind.Cloud,
            >= 51 and <= 67 => WxKind.Rain,
            >= 71 and <= 77 => WxKind.Snow,
            >= 80 and <= 82 => WxKind.Rain,
            85 or 86 => WxKind.Snow,
            >= 95 => WxKind.Thunder,
            _ => WxKind.Sun
        };
    }

    public static bool NightAt(DateTime time, DateTime sunrise, DateTime sunset) =>
        time < sunrise || time >= sunset;

    public static bool NightNow(WeatherService w) => w.IsLive ? !w.IsDay : !w.IsDayNow;

    /// <summary>Sun / moon glyph for a forecast hour.</summary>
    public static WxKind KindAt(WeatherService w, WxHour hour)
    {
        bool night = false;
        try
        {
            var day = w.Days.FirstOrDefault(d => d.Date == hour.Time.Date) ?? w.Days[0];
            night = NightAt(hour.Time, day.Sunrise, day.Sunset);
        }
        catch { }
        return KindFor(hour.Code, night);
    }

    public static Brush Green => Theme.Brush("Eb.Green");
    public static Brush Red => Theme.Brush("Eb.Red");
    public static Brush Text => Theme.Brush("Eb.Text");
    public static Brush Text2 => Theme.Brush("Eb.Text2");
    public static Brush Text3 => Theme.Brush("Eb.Text3");

    public static Brush Change(double pct) => pct < 0 ? Red : Green;

    public static string Pct(double pct) => (pct >= 0 ? "+" : "") + pct.ToString("0.00", CultureInfo.InvariantCulture) + "%";
}

/// <summary>Solid marks used by the weather / markets tiles (change arrows, bitcoin logo).</summary>
public enum WxMarkKind { TriangleUp, TriangleDown, Bitcoin }

public sealed class WxMark : FrameworkElement
{
    public WxMarkKind Kind { get; set; }
    public Brush Paint { get; set; } = Brushes.White;
    public bool Filled { get; set; } = true;

    public WxMark(WxMarkKind kind, double width, double height, Brush? paint = null)
    {
        Kind = kind;
        Width = width;
        Height = height;
        if (paint != null) Paint = paint;
    }

    public void SetKind(WxMarkKind kind)
    {
        if (Kind == kind) return;
        Kind = kind;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0.2 || ActualHeight <= 0.2) return;
        var box = new Rect(0, 0, ActualWidth, ActualHeight);
        switch (Kind)
        {
            case WxMarkKind.TriangleUp: WxPaint.Triangle(dc, box, Paint, true); break;
            case WxMarkKind.TriangleDown: WxPaint.Triangle(dc, box, Paint, false); break;
            case WxMarkKind.Bitcoin: WxPaint.Bitcoin(dc, box, Paint); break;
        }
    }
}

/// <summary>
/// Builds card panels defensively: the registry probes every widget's CreateCard() while it
/// builds the dock, so a data glitch must never escape from here.
/// </summary>
public static class WxCard
{
    public static FrameworkElement? Safe(Func<FrameworkElement?> build)
    {
        try { return build(); }
        catch { return null; }
    }
}

/// <summary>Shared scaffolding for the weather tiles: a 44 px-tall absolute canvas.</summary>
public abstract class WxTileBase : WidgetBase
{
    protected readonly Canvas Board = new();

    public override string Category => "weather";
    public override Color? Tint => Color.FromRgb(0xFF, 0xD6, 0x0A);

    protected WxTileBase()
    {
        ClipToBounds = true;
        Content = Board;
    }

    protected static void Place(Canvas c, FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        c.Children.Add(element);
    }

    protected static void PlaceCentered(Canvas c, FrameworkElement element, double centerX, double y)
    {
        Canvas.SetLeft(element, centerX - element.Width / 2);
        Canvas.SetTop(element, y);
        c.Children.Add(element);
    }
}

/// <summary>Shared scaffolding for the markets tiles.</summary>
public abstract class MarketTileBase : WidgetBase
{
    protected readonly Canvas Board = new();

    public override string Category => "stocks";
    public override Color? Tint => Color.FromRgb(0x30, 0xD1, 0x58);

    protected MarketTileBase()
    {
        ClipToBounds = true;
        Content = Board;
    }

    protected static void Place(Canvas c, FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        c.Children.Add(element);
    }
}
