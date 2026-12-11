using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace Endbar.UI.Island;

/// <summary>Vector glyphs used by the island chrome and tabs. Kept local so the island never
/// depends on the dock's icon set (and stays crisp at any DPI).</summary>
public static class IslandGlyphs
{
    public const string Home =
        "M3.2 9.6 L10 3.4 L16.8 9.6 M5 8.6 V16.2 H15 V8.6 M8.4 16.2 V11.6 H11.6 V16.2";
    public const string Sparkle =
        "M10 2.6 C10.7 6.2 12.4 8 16 8.7 C12.4 9.4 10.7 11.2 10 14.8 C9.3 11.2 7.6 9.4 4 8.7 C7.6 8 9.3 6.2 10 2.6 Z " +
        "M15.2 12.6 C15.5 14 16.1 14.6 17.4 15 C16.1 15.3 15.5 15.9 15.2 17.3 C14.9 15.9 14.3 15.3 13 15 C14.3 14.6 14.9 14 15.2 12.6 Z";
    public const string Music =
        "M7.4 14.2 V5.6 L16 3.8 V12.4 M7.4 14.2 A2.4 2.4 0 1 1 2.6 14.2 A2.4 2.4 0 1 1 7.4 14.2 Z " +
        "M16 12.4 A2.4 2.4 0 1 1 11.2 12.4 A2.4 2.4 0 1 1 16 12.4 Z";
    public const string Timer =
        "M10 4.2 A6.2 6.2 0 1 1 3.8 10.4 A6.2 6.2 0 1 1 10 4.2 Z M10 6.8 V10.6 L12.8 12.4 M7.6 1.8 H12.4";
    public const string Clipboard =
        "M7 4.4 H5.4 A1 1 0 0 0 4.4 5.4 V15.8 A1 1 0 0 0 5.4 16.8 H14.6 A1 1 0 0 0 15.6 15.8 V5.4 A1 1 0 0 0 14.6 4.4 H13 " +
        "M7 4.4 V3.4 A0.9 0.9 0 0 1 7.9 2.5 H12.1 A0.9 0.9 0 0 1 13 3.4 V4.4 Z";
    public const string Note =
        "M5.2 3.6 H14.8 V16.4 H5.2 Z M7.6 7.2 H12.4 M7.6 10.2 H12.4 M7.6 13.2 H10.4";
    public const string Calendar =
        "M4.2 5.4 H15.8 V16.4 H4.2 Z M4.2 8.6 H15.8 M7.2 3.4 V6.2 M12.8 3.4 V6.2 M7.4 11.6 H9.4 M11 11.6 H13";
    public const string Folder =
        "M3.2 6.2 A1 1 0 0 1 4.2 5.2 H7.6 L9.2 7 H15.8 A1 1 0 0 1 16.8 8 V14.6 A1 1 0 0 1 15.8 15.6 H4.2 A1 1 0 0 1 3.2 14.6 Z";
    public const string Gauge =
        "M3.4 14.6 A7.4 7.4 0 1 1 16.6 14.6 M10 10.4 L13.4 7.2 M3.4 14.6 H16.6";
    public const string Grid =
        "M4 4 H8.6 V8.6 H4 Z M11.4 4 H16 V8.6 H11.4 Z M4 11.4 H8.6 V16 H4 Z M11.4 11.4 H16 V16 H11.4 Z";
    public const string Play = "M6.4 4.2 L15.4 10 L6.4 15.8 Z";
    public const string Pause = "M6.2 4 V16 M13.8 4 V16";
    public const string Next = "M5.2 4.4 L12.6 10 L5.2 15.6 Z M14.8 4.4 V15.6";
    public const string Prev = "M14.8 4.4 L7.4 10 L14.8 15.6 Z M5.2 4.4 V15.6";
    public const string Volume =
        "M4 8.2 H6.6 L10.4 4.8 V15.2 L6.6 11.8 H4 Z M12.8 7.4 A3.6 3.6 0 0 1 12.8 12.6 M14.8 5.2 A6.2 6.2 0 0 1 14.8 14.8";
    public const string Brightness =
        "M10 6.6 A3.4 3.4 0 1 1 10 13.4 A3.4 3.4 0 1 1 10 6.6 Z M10 1.8 V3.4 M10 16.6 V18.2 M1.8 10 H3.4 M16.6 10 H18.2 " +
        "M4.2 4.2 L5.3 5.3 M14.7 14.7 L15.8 15.8 M15.8 4.2 L14.7 5.3 M5.3 14.7 L4.2 15.8";
    public const string Bolt = "M11.6 2.4 L5.2 11.2 H9.4 L8.4 17.6 L14.8 8.8 H10.6 Z";
    public const string Search =
        "M9.2 3.8 A5.4 5.4 0 1 1 3.8 9.2 A5.4 5.4 0 1 1 9.2 3.8 Z M13.2 13.2 L17 17";
    public const string Stack = "M4 6.6 L10 3.4 L16 6.6 L10 9.8 Z M4 10.6 L10 13.8 L16 10.6 M4 14 L10 17.2 L16 14";
    public const string Settings = "M3.4 6.6 H16.6 M3.4 13.4 H16.6 M7 4.4 A2.1 2.1 0 1 1 7 8.6 A2.1 2.1 0 1 1 7 4.4 Z M13 11.4 A2.1 2.1 0 1 1 13 15.6 A2.1 2.1 0 1 1 13 11.4 Z";
    public const string Close = "M5 5 L15 15 M15 5 L5 15";
    public const string Chevron = "M6.4 8.2 L10 11.8 L13.6 8.2";
    public const string Pin = "M10 3.4 L16.6 10 M12.4 5.8 L7.2 11 L4 14.2 M9 10.4 L6.6 13";
    public const string Window =
        "M3.4 4.6 H16.6 V15.4 H3.4 Z M3.4 7.2 H16.6 M6.2 10.4 H9.8 M6.2 12.8 H12.4";
    public const string Sun = "M10 6.4 A3.6 3.6 0 1 1 10 13.6 A3.6 3.6 0 1 1 10 6.4 Z";
    public const string Battery =
        "M2.6 6.4 H14.4 A1 1 0 0 1 15.4 7.4 V12.6 A1 1 0 0 1 14.4 13.6 H2.6 A1 1 0 0 1 1.6 12.6 V7.4 A1 1 0 0 1 2.6 6.4 Z M16.6 8.6 V11.4";
    public const string Cpu =
        "M5.6 5.6 H14.4 V14.4 H5.6 Z M8.2 8.2 H11.8 V11.8 H8.2 Z M2.8 8 H5.6 M14.4 8 H17.2 M2.8 12 H5.6 M14.4 12 H17.2 " +
        "M8 2.8 V5.6 M12 2.8 V5.6 M8 14.4 V17.2 M12 14.4 V17.2";
    public const string Ram =
        "M3.6 6.4 H16.4 V13.6 H3.6 Z M6 9 H6.2 M8.4 9 H8.6 M10.8 9 H11 M13.2 9 H13.4 M6.6 13.6 V16 M13.4 13.6 V16";
    public const string Check = "M5 10.4 L8.4 13.8 L15.2 6.6";
    public const string Send = "M3.4 10 L16.6 4 L11.6 16.4 L9.4 11.4 Z";

    public static Path Icon(string data, double size, Brush? stroke = null, double thickness = 1.35, Brush? fill = null)
    {
        var path = new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke,
            StrokeThickness = stroke != null ? thickness : 0,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = fill,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = false
        };
        return path;
    }

    public static Path Filled(string data, double size, Brush fill) => Icon(data, size, null, 0, fill);

    /// <summary>Two vertical bars, like a tiny live-level indicator.</summary>
    public static FrameworkElement LiveDot(double size, Brush brush)
    {
        var g = new Grid { Width = size, Height = size };
        var left = new System.Windows.Shapes.Rectangle
        {
            Width = Math.Max(1.6, size * 0.18),
            Height = size * 0.52,
            RadiusX = 1.2,
            RadiusY = 1.2,
            Fill = brush,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = 0.55
        };
        var right = new System.Windows.Shapes.Rectangle
        {
            Width = Math.Max(1.6, size * 0.18),
            Height = size * 0.86,
            RadiusX = 1.2,
            RadiusY = 1.2,
            Fill = brush,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        g.Children.Add(left);
        g.Children.Add(right);
        return g;
    }
}
