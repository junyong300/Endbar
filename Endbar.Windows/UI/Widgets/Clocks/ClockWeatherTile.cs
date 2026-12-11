using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI;

namespace Endbar.UI.Widgets;

/// <summary>Clock &amp; Weather: orange time block over a white date / temperature block.</summary>
public sealed class ClockWeatherTile : WidgetBase
{
    private readonly ClockWeatherFace _face;

    public override string Id => "clock-and-weather";
    public override string Category => "clocks";
    public override string DisplayName => "Clock & Weather";
    public override double Aspect => 1.0;
    public override bool Chrome => false;

    public ClockWeatherTile()
    {
        _face = new ClockWeatherFace();
        Content = _face;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _face.Now = rt.Now;
            _face.Hour12 = rt.Settings.Hour12;
            _face.Temp = WeatherStore.I.TempText;
            _face.InvalidateVisual();
        }
        catch { }
    }
}

/// <summary>Paints the orange / black / grey composite tile.</summary>
public sealed class ClockWeatherFace : FrameworkElement
{
    public DateTime Now { get; set; } = DateTime.Now;
    public bool Hour12 { get; set; } = true;
    public string Temp { get; set; } = "22°";

    private static readonly Color Orange = Color.FromRgb(0xFF, 0x2E, 0x01);
    private static readonly Color Grey = Color.FromRgb(0xC7, 0xC6, 0xCB);

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 8 || ActualHeight < 8) return;
        double s = Math.Min(ActualWidth, ActualHeight) / 44.0;
        var orange = new SolidColorBrush(Orange);
        var black = Brushes.Black;

        // orange block: full width, top 24 design px, rounded like the tile
        dc.DrawRoundedRectangle(orange, null, new Rect(0, 0, 44 * s, 21.8 * s), 9.6 * s, 9.6 * s);

        // black block under it, bottom-left rounded
        var blackGeo = new RectangleGeometry(new Rect(0, 21.6 * s, 24 * s, 22.4 * s), 0, 0);
        var clip = new RectangleGeometry(new Rect(0, 21.6 * s, 24 * s, 22.4 * s), 0, 0);
        var figure = new PathFigure();
        _ = blackGeo;
        var rounded = new StreamGeometry();
        using (var ctx = rounded.Open())
        {
            ctx.BeginFigure(new Point(0, 21.6 * s), true, true);
            ctx.LineTo(new Point(24 * s, 21.6 * s), true, false);
            ctx.LineTo(new Point(24 * s, 44 * s), true, false);
            ctx.LineTo(new Point(9.6 * s, 44 * s), true, false);
            ctx.ArcTo(new Point(0, 34.4 * s), new Size(9.6 * s, 9.6 * s), 0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(new Point(0, 21.6 * s), true, false);
        }
        rounded.Freeze();
        dc.DrawGeometry(black, null, rounded);
        _ = clip;
        _ = figure;

        // temperature circle
        var center = new Point(30.6 * s, 33.2 * s);
        dc.DrawEllipse(new SolidColorBrush(Grey), null, center, 9.8 * s, 9.8 * s);

        // time, black on orange
        int hour = Hour12 ? (Now.Hour % 12 == 0 ? 12 : Now.Hour % 12) : Now.Hour;
        string main = hour.ToString(CultureInfo.InvariantCulture) + ":" + Now.Minute.ToString("00", CultureInfo.InvariantCulture);
        var bold = new Typeface(Ui.NumFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var blackInk = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0B));
        var time = new FormattedText(main, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold, 14.2 * s, blackInk, 1.0);
        dc.DrawText(time, new Point(4.4 * s, 10.2 * s - time.Height / 2));

        if (Hour12)
        {
            var pm = new FormattedText(Now.ToString("tt", CultureInfo.InvariantCulture).ToUpperInvariant(),
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(Ui.TxtFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 6.2 * s, blackInk, 1.0);
            dc.DrawText(pm, new Point(4.4 * s + time.Width + 1.4 * s, 14.2 * s - pm.Height));
        }

        // weekday + day number, white on black
        var white = Brushes.White;
        var reg = new Typeface(Ui.TxtFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var rem = new Typeface(Ui.TxtFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var sun = new FormattedText(Now.ToString("ddd", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, rem, 6.2 * s, white, 1.0);
        dc.DrawText(sun, new Point(4.6 * s, 27.4 * s - sun.Height / 2));
        var day = new FormattedText(Now.Day.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, bold, 10.6 * s, white, 1.0);
        dc.DrawText(day, new Point(4.6 * s, 35.2 * s - day.Height / 2));
        _ = reg;

        // temperature inside the circle
        var temp = new FormattedText(Temp, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Ui.NumFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 8.2 * s, blackInk, 1.0);
        dc.DrawText(temp, new Point(center.X - temp.Width / 2, center.Y - temp.Height / 2));
    }
}

/// <summary>Allowed to be a little larger for the 1:1 clocks.</summary>
public static class ClockFaces
{
    public static Brush Text => Theme.Brush("Eb.Text");
    public static DateTime NewYork(DateTime now) => Convert(now, "Eastern Standard Time");
    public static DateTime London(DateTime now) => Convert(now, "GMT Standard Time");
    public static DateTime Tokyo(DateTime now) => Convert(now, "Tokyo Standard Time");

    private static DateTime Convert(DateTime now, string zone)
    {
        try { return TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(zone)); }
        catch { return now; }
    }
}
