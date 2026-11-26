using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI;

namespace Endbar.UI.Widgets;

public enum AnalogStyle
{
    /// <summary>Hands and hour ticks on a bare face.</summary>
    Minimal,
    /// <summary>White face, numerals 12/3/6/9, red second hand.</summary>
    ClassicWhite,
    /// <summary>Dark face, numerals 12/3/6/9, blue minute hand.</summary>
    ClassicDark,
    /// <summary>Small white city face with orange minute hand.</summary>
    WorldLight,
    /// <summary>Small dark city face with orange minute hand.</summary>
    WorldDark
}

/// <summary>Crisp, resolution-independent analog clock face.</summary>
public sealed class AnalogFace : FrameworkElement
{
    public DateTime Time { get; set; } = DateTime.Now;
    public AnalogStyle Style { get; set; } = AnalogStyle.Minimal;
    public bool ShowSeconds { get; set; } = true;

    private static readonly Color Ink = Color.FromRgb(0x1C, 0x1C, 0x1E);
    private static readonly Color Blue = Color.FromRgb(0x0A, 0x84, 0xFF);
    private static readonly Color Orange = Color.FromRgb(0xFF, 0x9F, 0x0A);
    private static readonly Color Red = Color.FromRgb(0xFF, 0x45, 0x3A);
    private static readonly Color Grey = Color.FromRgb(0x8E, 0x8E, 0x93);

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 4) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        double outer = size / 2 - 0.5;
        double r = outer * 0.94;

        bool light = Style is AnalogStyle.ClassicWhite or AnalogStyle.WorldLight;
        bool big = Style is AnalogStyle.ClassicWhite or AnalogStyle.ClassicDark;
        bool lightTheme = false;
        try { lightTheme = Theme.IsLight(SettingsStore.Current.Style); } catch { }
        bool inkLight = light || (Style == AnalogStyle.Minimal && lightTheme);

        switch (Style)
        {
            case AnalogStyle.ClassicWhite:
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xF8)), null, center, outer, outer);
                dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xCC)), 0.7), center, outer, outer);
                break;
            case AnalogStyle.ClassicDark:
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0x08, 0x08, 0x0A)), null, center, outer, outer);
                dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3E)), 0.7), center, outer, outer);
                break;
            case AnalogStyle.WorldLight:
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xF8)), null, center, outer, outer);
                break;
            case AnalogStyle.WorldDark:
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x16)), null, center, outer, outer);
                break;
        }

        DrawTicks(dc, center, r, inkLight, big);

        if (big) DrawNumerals(dc, center, r, light);

        int hour = Time.Hour % 12;
        int minute = Time.Minute;
        int second = Time.Second;
        double hourAngle = (hour + minute / 60.0) * 30.0;
        double minuteAngle = (minute + second / 60.0) * 6.0;
        double secondAngle = second * 6.0;

        Color hourColor, minuteColor, secondColor;
        double hourW, minuteW, secondW;
        switch (Style)
        {
            case AnalogStyle.ClassicWhite:
                hourColor = Ink; minuteColor = Blue; secondColor = Red;
                hourW = outer * 0.10; minuteW = outer * 0.075; secondW = 0.5;
                break;
            case AnalogStyle.ClassicDark:
                hourColor = Colors.White; minuteColor = Blue; secondColor = Grey;
                hourW = outer * 0.10; minuteW = outer * 0.07; secondW = 0.45;
                break;
            case AnalogStyle.Minimal:
                hourColor = inkLight ? Ink : Colors.White; minuteColor = inkLight ? Ink : Colors.White; secondColor = Orange;
                hourW = outer * 0.11; minuteW = outer * 0.085; secondW = 0.65;
                break;
            default:
                hourColor = light ? Ink : Colors.White; minuteColor = Orange; secondColor = Orange;
                hourW = outer * 0.09; minuteW = outer * 0.065; secondW = 0.4;
                break;
        }

        DrawHand(dc, center, hourAngle, r * 0.50, hourW, new SolidColorBrush(hourColor), true);
        DrawHand(dc, center, minuteAngle, r * 0.76, minuteW, new SolidColorBrush(minuteColor), true);
        if (ShowSeconds && Style is AnalogStyle.Minimal or AnalogStyle.ClassicWhite)
            DrawHand(dc, center, secondAngle, r * 0.84, secondW, new SolidColorBrush(secondColor), false);
        else if (ShowSeconds)
            DrawHand(dc, center, secondAngle, r * 0.8, secondW, new SolidColorBrush(secondColor), false);

        var hubColor = Style switch
        {
            AnalogStyle.Minimal => Orange,
            AnalogStyle.ClassicWhite => Ink,
            AnalogStyle.ClassicDark => Colors.White,
            _ => light ? Ink : Orange
        };
        dc.DrawEllipse(new SolidColorBrush(hubColor), null, center, outer * 0.055, outer * 0.055);
    }

    private void DrawTicks(DrawingContext dc, Point c, double r, bool light, bool big)
    {
        bool minimal = Style == AnalogStyle.Minimal;
        bool world = Style is AnalogStyle.WorldLight or AnalogStyle.WorldDark;
        var minorBrush = new SolidColorBrush(light ? Color.FromArgb(0x99, 0x1C, 0x1C, 0x1E) : Color.FromArgb(0xAA, 0xA1, 0xA1, 0xA8));
        var majorBrush = new SolidColorBrush(light ? Ink : Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF));
        var thinBrush = new SolidColorBrush(light ? Color.FromArgb(0x77, 0x1C, 0x1C, 0x1E) : Color.FromArgb(0x7A, 0xFF, 0xFF, 0xFF));

        if (big)
        {
            // 60 fine ticks plus a slim railroad ring, like the classic dial.
            var ringPen = new Pen(new SolidColorBrush(light ? Color.FromArgb(0x66, 0, 0, 0) : Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)), 0.5);
            dc.DrawEllipse(null, ringPen, c, r * 0.995, r * 0.995);
            for (int i = 0; i < 60; i++)
            {
                bool major = i % 5 == 0;
                double angle = (i * 6 - 90) * Math.PI / 180;
                double inner = major ? r * 0.80 : r * 0.88;
                double outerR = r * 0.975;
                var pen = new Pen(major ? majorBrush : thinBrush, major ? 0.75 : 0.42);
                dc.DrawLine(pen,
                    new Point(c.X + Math.Cos(angle) * inner, c.Y + Math.Sin(angle) * inner),
                    new Point(c.X + Math.Cos(angle) * outerR, c.Y + Math.Sin(angle) * outerR));
            }
            return;
        }

        int count = 12;
        for (int i = 0; i < count; i++)
        {
            bool quarter = i % 3 == 0;
            double angle = (i * 30 - 90) * Math.PI / 180;
            double inner = quarter ? r * 0.74 : r * 0.84;
            double outerR = r * (minimal ? 0.95 : 0.94);
            var pen = new Pen(minimal ? (quarter ? majorBrush : minorBrush) : (quarter ? majorBrush : thinBrush),
                quarter ? (minimal ? 1.15 : 0.95) : (minimal ? 0.95 : 0.75));
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;
            dc.DrawLine(pen,
                new Point(c.X + Math.Cos(angle) * inner, c.Y + Math.Sin(angle) * inner),
                new Point(c.X + Math.Cos(angle) * outerR, c.Y + Math.Sin(angle) * outerR));
        }
        _ = world;
    }

    private void DrawNumerals(DrawingContext dc, Point c, double r, bool light)
    {
        var brush = new SolidColorBrush(light ? Ink : Colors.White);
        var typeface = new Typeface(Ui.NumFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        double size = r * 0.34;
        foreach (var (value, angle) in new[] { (12, -90.0), (3, 0.0), (6, 90.0), (9, 180.0) })
        {
            var ft = new FormattedText(value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, typeface, size, brush, 1.0);
            double rad = angle * Math.PI / 180;
            double cx = c.X + Math.Cos(rad) * r * 0.63 - ft.Width / 2;
            double cy = c.Y + Math.Sin(rad) * r * 0.63 - ft.Height / 2;
            dc.DrawText(ft, new Point(cx, cy));
        }
    }

    private static void DrawHand(DrawingContext dc, Point c, double angleDeg, double length, double width, Brush brush, bool rounded)
    {
        double a = (angleDeg - 90) * Math.PI / 180;
        var tip = new Point(c.X + Math.Cos(a) * length, c.Y + Math.Sin(a) * length);
        // slight tail so the hand reads anchored at the hub
        var tail = new Point(c.X - Math.Cos(a) * length * 0.14, c.Y - Math.Sin(a) * length * 0.14);
        var pen = new Pen(brush, Math.Max(0.35, width))
        {
            StartLineCap = rounded ? PenLineCap.Round : PenLineCap.Flat,
            EndLineCap = rounded ? PenLineCap.Round : PenLineCap.Flat
        };
        dc.DrawLine(pen, tail, tip);
    }
}
