using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Endbar.UI.Windows;

/// <summary>
/// Tiny hand-painted icon set: everything is drawn from primitives on an 18×18 canvas and
/// scaled with a Viewbox, so no external icon font is required.
/// </summary>
internal static class LbIcons
{
    public static FrameworkElement Category(string categoryId, double size = 16, string key = "Lb.Accent") =>
        Wrap(Kind(CategoryKind(categoryId), Theme.Brush(key)), size);

    public static FrameworkElement Mini(string kind, Brush brush, double size = 14) => Wrap(Kind(kind, brush), size);

    public static FrameworkElement MiniWhite(string kind, double size = 12) => Wrap(Kind(kind, Brushes.White), size);

    public static FrameworkElement MiniDark(string kind, double size = 12) => Wrap(Kind(kind, Brushes.Black), size);

    public static string CategoryKind(string id) => id switch
    {
        "clocks" => "clock",
        "productivity" => "productivity",
        "system" => "system",
        "apps" => "apps",
        "media" => "media",
        "ai" => "ai",
        "analytics" => "analytics",
        "social" => "social",
        "stocks" => "stocks",
        "finance" => "finance",
        "weather" => "weather",
        "online" => "online",
        _ => "all"
    };

    private static FrameworkElement Wrap(Canvas c, double size) =>
        new Viewbox { Width = size, Height = size, Stretch = Stretch.Uniform, Child = c };

    private static Canvas Kind(string kind, Brush stroke)
    {
        var c = new Canvas { Width = 18, Height = 18, Background = Brushes.Transparent };
        switch (kind)
        {
            case "all":
            case "grid":
                Add(c, R(2.6, 2.6, 5.3, 5.3, 1.4), stroke, null);
                Add(c, R(10.1, 2.6, 5.3, 5.3, 1.4), stroke, null);
                Add(c, R(2.6, 10.1, 5.3, 5.3, 1.4), stroke, null);
                Add(c, R(10.1, 10.1, 5.3, 5.3, 1.4), stroke, null);
                break;

            case "clock":
                Add(c, E(2.6, 2.6, 12.8, 12.8), stroke, null);
                Add(c, P("M9,5.4 L9,9.2 L12.1,10.9"), stroke, null);
                break;

            case "productivity":
                Add(c, R(2.6, 2.6, 12.8, 12.8, 2.6), stroke, null);
                Add(c, P("M5.9,9.3 L8.1,11.5 L12.3,6.4"), stroke, null);
                break;

            case "system":
                Add(c, P("M2.8,5.6 L15.2,5.6 M2.8,9.1 L15.2,9.1 M2.8,12.6 L15.2,12.6"), stroke, null);
                Add(c, E(9.3, 3.9, 3.4, 3.4), stroke, B(stroke));
                Add(c, E(4.7, 7.4, 3.4, 3.4), stroke, B(stroke));
                Add(c, E(11.0, 10.9, 3.4, 3.4), stroke, B(stroke));
                break;

            case "apps":
                Add(c, P("M2.4,5.1 L7.1,5.1 L8.9,7.2 L15.6,7.2 L15.6,14.2 L2.4,14.2 Z"), stroke, null);
                break;

            case "media":
                Add(c, P("M3.1,13.0 L3.1,9.6 A5.9,5.9 0 0 1 14.9,9.6 L14.9,13.0"), stroke, null);
                Add(c, R(2.1, 11.6, 3.3, 4.9, 1.6), stroke, B(stroke));
                Add(c, R(12.6, 11.6, 3.3, 4.9, 1.6), stroke, B(stroke));
                break;

            case "ai":
                Add(c, P("M9,1.9 L10.7,7.3 L16.1,9 L10.7,10.7 L9,16.1 L7.3,10.7 L1.9,9 L7.3,7.3 Z"), null, B(stroke));
                break;

            case "analytics":
                Add(c, R(3.2, 10.2, 3.0, 5.0, 0.9), null, B(stroke));
                Add(c, R(7.5, 7.0, 3.0, 8.2, 0.9), null, B(stroke));
                Add(c, R(11.8, 3.8, 3.0, 11.4, 0.9), null, B(stroke));
                break;

            case "social":
                Add(c, P("M2.8,4.0 L15.2,4.0 L15.2,11.5 L8.5,11.5 L5.4,14.6 L5.4,11.5 L2.8,11.5 Z"), stroke, null);
                break;

            case "stocks":
                Add(c, P("M2.4,13.6 L6.5,9.0 L9.4,11.1 L13.3,5.2 L15.6,7.1"), stroke, null);
                break;

            case "finance":
                Add(c, R(2.1, 4.6, 13.8, 8.8, 2.1), stroke, null);
                Add(c, P("M2.1,8.0 L15.9,8.0"), stroke, null);
                Add(c, R(4.4, 10.6, 3.6, 1.4, 0.7), null, B(stroke));
                break;

            case "weather":
                Add(c, E(5.6, 5.6, 6.8, 6.8), stroke, null);
                Add(c, P("M9,1.7 L9,3.2 M9,14.8 L9,16.3 M1.7,9 L3.2,9 M14.8,9 L16.3,9 " +
                         "M3.7,3.7 L4.8,4.8 M13.2,13.2 L14.3,14.3 M14.3,3.7 L13.2,4.8 M4.8,13.2 L3.7,14.3"), stroke, null);
                break;

            case "online":
                Add(c, R(2.2, 4.2, 13.6, 9.6, 2.0), stroke, null);
                Add(c, P("M2.7,5.0 L9,9.5 L15.3,5.0"), stroke, null);
                break;

            // ---------------------------------------------------------- settings row icons
            case "info":
                Add(c, E(2.6, 2.6, 12.8, 12.8), stroke, null);
                Add(c, E(8.2, 5.0, 1.6, 1.6), null, B(stroke));
                Add(c, P("M9,8.2 L9,12.9"), stroke, null);
                break;

            case "power":
                Add(c, P("M9,2.3 L9,8.4"), stroke, null);
                Add(c, P("M5.4,4.4 A5.7,5.7 0 1 0 12.6,4.4"), stroke, null);
                break;

            case "globe":
                Add(c, E(2.6, 2.6, 12.8, 12.8), stroke, null);
                Add(c, E(6.4, 2.6, 5.2, 12.8), stroke, null);
                Add(c, P("M2.7,9 L15.3,9"), stroke, null);
                break;

            case "sync":
                Add(c, P("M4.0,7.0 A5.5,5.5 0 0 1 14.0,6.0"), stroke, null);
                Add(c, P("M14.0,11.0 A5.5,5.5 0 0 1 4.0,12.0"), stroke, null);
                Add(c, P("M13.9,2.9 L14.2,6.2 L10.9,6.5"), stroke, null);
                Add(c, P("M4.1,15.1 L3.8,11.8 L7.1,11.5"), stroke, null);
                break;

            case "palette":
                Add(c, E(2.4, 2.4, 13.2, 13.2), stroke, null);
                Add(c, E(5.6, 6.0, 2.0, 2.0), null, B(stroke));
                Add(c, E(8.7, 4.6, 2.0, 2.0), null, B(stroke));
                Add(c, E(11.4, 7.2, 2.0, 2.0), null, B(stroke));
                Add(c, E(10.6, 10.8, 2.0, 2.0), null, B(stroke));
                break;

            case "droplet":
                Add(c, P("M9,2.2 C9,2.2 13.5,7.7 13.5,10.6 A4.5,4.5 0 0 1 4.5,10.6 C4.5,7.7 9,2.2 9,2.2 Z"), stroke, null);
                break;

            case "text":
                Add(c, P("M3.6,5.0 L14.4,5.0 M9,5.0 L9,13.6 M6.2,13.6 L11.8,13.6"), stroke, null);
                break;

            case "window":
                Add(c, R(2.3, 3.9, 13.4, 10.2, 2.0), stroke, null);
                Add(c, P("M2.3,7.2 L15.7,7.2"), stroke, null);
                Add(c, E(4.4, 5.2, 1.1, 1.1), null, B(stroke));
                Add(c, E(6.3, 5.2, 1.1, 1.1), null, B(stroke));
                break;

            case "size":
                Add(c, P("M3.0,7.0 L3.0,3.0 L7.0,3.0 M11.0,3.0 L15.0,3.0 L15.0,7.0 " +
                         "M15.0,11.0 L15.0,15.0 L11.0,15.0 M7.0,15.0 L3.0,15.0 L3.0,11.0"), stroke, null);
                break;

            case "dock":
                Add(c, R(2.3, 6.4, 13.4, 5.4, 2.7), stroke, null);
                Add(c, E(4.9, 8.1, 2.0, 2.0), null, B(stroke));
                Add(c, E(8.0, 8.1, 2.0, 2.0), null, B(stroke));
                Add(c, E(11.1, 8.1, 2.0, 2.0), null, B(stroke));
                break;

            case "hsplit":
                Add(c, P("M2.6,9.0 L15.4,9.0 M2.6,9.0 L5.6,6.0 M2.6,9.0 L5.6,12.0 " +
                         "M15.4,9.0 L12.4,6.0 M15.4,9.0 L12.4,12.0"), stroke, null);
                break;

            case "padding":
                Add(c, R(2.4, 2.4, 13.2, 13.2, 2.0), stroke, null);
                Add(c, R(6.0, 6.0, 6.0, 6.0, 1.2), stroke, null);
                break;

            case "spacing":
                Add(c, E(3.1, 7.6, 2.8, 2.8), null, B(stroke));
                Add(c, E(7.6, 7.6, 2.8, 2.8), null, B(stroke));
                Add(c, E(12.1, 7.6, 2.8, 2.8), null, B(stroke));
                break;

            case "distance":
                Add(c, P("M9,2.6 L9,15.4 M9,2.6 L6.2,5.4 M9,2.6 L11.8,5.4 " +
                         "M9,15.4 L6.2,12.6 M9,15.4 L11.8,12.6"), stroke, null);
                break;

            case "eye":
                Add(c, P("M2.1,9.0 C4.5,5.4 6.9,3.7 9,3.7 C11.1,3.7 13.5,5.4 15.9,9.0 " +
                         "C13.5,12.6 11.1,14.3 9,14.3 C6.9,14.3 4.5,12.6 2.1,9.0 Z"), stroke, null);
                Add(c, E(6.8, 6.8, 4.4, 4.4), stroke, null);
                break;

            case "lock":
                Add(c, R(4.3, 8.3, 9.4, 7.2, 1.9), stroke, null);
                Add(c, P("M6.6,8.3 L6.6,6.5 A2.4,2.4 0 0 1 11.4,6.5 L11.4,8.3"), stroke, null);
                break;

            case "magnify":
            case "search":
                Add(c, E(2.5, 2.5, 10.0, 10.0), stroke, null);
                Add(c, P("M10.6,10.6 L15.5,15.5"), stroke, null);
                break;

            case "monitor":
                Add(c, R(2.2, 3.4, 13.6, 9.2, 1.7), stroke, null);
                Add(c, P("M7.0,15.4 L11.0,15.4 M9,12.6 L9,15.4"), stroke, null);
                break;

            case "layers":
                Add(c, P("M9,2.3 L15.5,5.8 L9,9.3 L2.5,5.8 Z"), stroke, null);
                Add(c, P("M2.6,9.2 L9,12.7 L15.4,9.2"), stroke, null);
                Add(c, P("M2.6,12.2 L9,15.7 L15.4,12.2"), stroke, null);
                break;

            case "taskbar":
                Add(c, R(2.2, 3.5, 13.6, 11.0, 1.7), stroke, null);
                Add(c, P("M2.2,11.6 L15.8,11.6"), stroke, null);
                Add(c, R(4.2, 12.7, 2.2, 1.2, 0.5), null, B(stroke));
                Add(c, R(7.2, 12.7, 2.2, 1.2, 0.5), null, B(stroke));
                break;

            case "calendar":
                Add(c, R(2.5, 4.0, 13.0, 11.0, 2.0), stroke, null);
                Add(c, P("M2.5,7.6 L15.5,7.6 M6.1,2.5 L6.1,5.2 M11.9,2.5 L11.9,5.2"), stroke, null);
                break;

            case "bolt":
                Add(c, P("M9.9,2.1 L4.4,10.0 L8.3,10.0 L7.3,15.9 L13.6,7.4 L9.6,7.4 Z"), null, B(stroke));
                break;

            case "key":
                Add(c, E(3.0, 6.4, 4.8, 4.8), stroke, null);
                Add(c, P("M7.6,9.3 L15.2,9.3 M12.1,9.3 L12.1,12.1 M14.6,9.3 L14.6,11.4"), stroke, null);
                break;

            // ---------------------------------------------------------- misc glyphs
            case "close":
                Add(c, P("M4.6,4.6 L13.4,13.4 M13.4,4.6 L4.6,13.4"), stroke, null);
                break;

            case "check":
                Add(c, P("M3.6,9.4 L7.3,13.1 L14.4,5.4"), stroke, null);
                break;

            case "plus":
                Add(c, P("M9,4.0 L9,14.0 M4.0,9.0 L14.0,9.0"), stroke, null);
                break;

            case "minus":
                Add(c, P("M4.2,9.0 L13.8,9.0"), stroke, null);
                break;

            case "trash":
                Add(c, P("M3.2,5.4 L14.8,5.4 M6.9,5.4 L6.9,3.2 L11.1,3.2 L11.1,5.4 " +
                         "M4.7,5.4 L5.5,15.2 L12.5,15.2 L13.3,5.4 M7.3,7.9 L7.3,12.9 M10.7,7.9 L10.7,12.9"), stroke, null);
                break;

            case "up":
                Add(c, P("M4.4,11.2 L9,6.4 L13.6,11.2"), stroke, null);
                break;

            case "down":
                Add(c, P("M4.4,6.8 L9,11.6 L13.6,6.8"), stroke, null);
                break;

            case "chevron":
                Add(c, P("M6.4,4.2 L11.3,9.0 L6.4,13.8"), stroke, null);
                break;

            case "grab":
                Add(c, P("M9,2.5 L9,15.5 M2.5,9 L15.5,9"), stroke, null);
                break;

            default:
                Add(c, E(3.0, 3.0, 12.0, 12.0), stroke, null);
                break;
        }
        return c;
    }

    // ------------------------------------------------------------------ primitives

    private static Ellipse E(double x, double y, double w, double h)
    {
        var e = new Ellipse { Width = w, Height = h };
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
        return e;
    }

    private static Rectangle R(double x, double y, double w, double h, double r)
    {
        var e = new Rectangle { Width = w, Height = h, RadiusX = r, RadiusY = r };
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
        return e;
    }

    private static Path P(string data) => new() { Data = Geometry.Parse(data) };

    private static void Add(Canvas c, Shape s, Brush? stroke, Brush? fill)
    {
        s.Stroke = stroke;
        s.Fill = fill;
        s.StrokeThickness = 1.5;
        s.StrokeStartLineCap = PenLineCap.Round;
        s.StrokeEndLineCap = PenLineCap.Round;
        s.StrokeLineJoin = PenLineJoin.Round;
        c.Children.Add(s);
    }

    private static Brush B(Brush brush) => brush;
}
