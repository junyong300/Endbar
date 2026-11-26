using System.Windows.Media;
using System.Windows.Controls;
using System.Windows;

namespace Endbar.UI.Widgets;

/// <summary>One row of an AI usage tile: label on the left, bar in the middle,
/// reset hint and the right-hand value.</summary>
public sealed class AiRow
{
    public string Label = "";
    /// <summary>"2h 14m", "Fri 16", "most used", "last 5h" - may be empty.</summary>
    public string Reset = "";
    /// <summary>Right hand value: "41%", "31.0M", "$18.42", "182.4K".</summary>
    public string Value = "";
    /// <summary>0..100 bar fill. Negative = no bar.</summary>
    public double Percent = -1;
    /// <summary>Bigger right-hand value (DeepSeek balance line).</summary>
    public bool Emphasis;
    /// <summary>Usage curve through the window (card chart), 0..1.</summary>
    public double[] Shape = Array.Empty<double>();

    public bool HasBar => Percent >= 0;
}

/// <summary>A provider account: brand, plan, billing dates and its limit rows.</summary>
public sealed class AiPlan
{
    public string Provider = "";
    /// <summary>Store key for the brand badge (see <see cref="AiBrands"/>).</summary>
    public string Brand = "";
    public string Plan = "";
    public string LastBilled = "";
    public string NextRenewal = "";
    public List<AiRow> Rows = new();
}

/// <summary>
/// Unavailable values for providers without a verified connected usage reader.
/// </summary>
public sealed class AiUsageStore
{
    private static AiUsageStore? _i;
    public static AiUsageStore I => _i ??= new AiUsageStore();

    private static readonly double[] SessionShape =
        { 0.06, 0.15, 0.27, 0.38, 0.50, 0.60, 0.69, 0.77, 0.84, 0.89, 0.94, 0.97, 0.99, 1.0 };

    private static readonly double[] WeeklyShape =
        { 0.10, 0.16, 0.24, 0.31, 0.39, 0.46, 0.52, 0.58, 0.65, 0.71, 0.78, 0.85, 0.92, 1.0 };

    private static readonly double[] BurstShape =
        { 0.02, 0.09, 0.21, 0.34, 0.30, 0.44, 0.58, 0.71, 0.66, 0.79, 0.88, 0.95, 0.98, 1.0 };

    public AiPlan Claude { get; }
    public AiPlan ChatGpt { get; }
    public AiPlan Gemini { get; }
    public AiPlan Grok { get; }
    public AiPlan DeepSeek { get; }
    public AiPlan Glm { get; }
    public AiPlan OpenCode { get; }
    public AiPlan OpenCodePlan { get; }
    public AiPlan Cursor { get; }

    private static AiPlan Unavailable(string provider, string brand) => new()
    {
        Provider = provider,
        Brand = brand,
        Plan = "Not connected",
        Rows = { new AiRow { Label = "Usage", Value = "-", Percent = -1 } }
    };

    private AiUsageStore()
    {
        Claude = new AiPlan
        {
            Provider = "Claude",
            Brand = "claude",
            Plan = "Not connected",
            Rows = { new AiRow { Label = "Usage", Value = "-", Percent = -1 } }
        };

        ChatGpt = new AiPlan
        {
            Provider = "ChatGPT",
            Brand = "chatgpt",
            Plan = "Not connected",
            Rows = { new AiRow { Label = "Usage", Value = "-", Percent = -1 } }
        };

        Gemini = new AiPlan
        {
            Provider = "Gemini",
            Brand = "gemini",
            Plan = "Not connected",
            LastBilled = "",
            NextRenewal = "",
            Rows = { new AiRow { Label = "Usage", Value = "-", Percent = -1 } }
        };

        Grok = Unavailable("Grok", "grok");
        DeepSeek = Unavailable("DeepSeek", "deepseek");
        Glm = Unavailable("GLM", "glm");

        OpenCode = Unavailable("OpenCode", "opencode");
        OpenCodePlan = Unavailable("OpenCode", "opencode");
        Cursor = Unavailable("Cursor", "cursor");
    }

    /// <summary>Compact limit rows; values are populated by live readers only.</summary>
    public AiRow LimitsClaude { get; } = new() { Label = "Claude", Reset = "", Value = "-", Percent = -1, Shape = SessionShape };

    public AiRow LimitsChatGpt { get; } = new() { Label = "ChatGPT", Reset = "", Value = "-", Percent = -1, Shape = WeeklyShape };

    public AiPlan? PlanFor(string brand) => brand switch
    {
        "claude" => Claude,
        "chatgpt" => ChatGpt,
        "gemini" => Gemini,
        "grok" => Grok,
        "deepseek" => DeepSeek,
        "glm" => Glm,
        "opencode" => OpenCode,
        "cursor" => Cursor,
        _ => null
    };

    /// <summary>Tiles that show a second provider line next to Claude.</summary>
    public AiRow ClaudeLimitRow => AiLive.ClaudeRows().Rows[0];
    public AiRow ChatGptLimitRow => AiLive.ChatGptRows().Rows[0];

    /// <summary>Converts a 0..1 shape into a sparkline series scaled to the row percent.</summary>
    public static double[] Series(AiRow row)
    {
        var shape = row.Shape.Length > 1 ? row.Shape : SessionShape;
        double scale = row.Percent < 0 ? 60 : Math.Clamp(row.Percent, 6, 100);
        var values = new double[shape.Length];
        for (int i = 0; i < shape.Length; i++) values[i] = Math.Round(shape[i] * scale, 1);
        return values;
    }
}

/// <summary>Brand marks for the AI family, drawn as vectors so they scale with the dock.</summary>
public static class AiBrands
{
    public static Color ColorOf(string brand) => brand switch
    {
        "claude" => Color.FromRgb(0xD9, 0x77, 0x57),
        "chatgpt" => Colors.White,
        "gemini" => Colors.White,
        "grok" => Color.FromRgb(0x14, 0x14, 0x16),
        "deepseek" => Color.FromRgb(0x52, 0x6F, 0xFF),
        "glm" => Color.FromRgb(0x1B, 0x1B, 0x1E),
        "opencode" => Color.FromRgb(0x14, 0x14, 0x16),
        "cursor" => Color.FromRgb(0x05, 0x05, 0x06),
        _ => Color.FromRgb(0x33, 0x33, 0x38)
    };

    /// <summary>Same colour with a different alpha (gradient stops).</summary>
    public static Color Alpha(Color c, double alpha) =>
        Color.FromArgb((byte)Math.Clamp(alpha * 255, 0, 255), c.R, c.G, c.B);

    public static bool IsDarkMark(string brand) =>
        brand is "claude" or "deepseek" or "glm" or "cursor" or "grok" or "opencode";

    /// <summary>Rounded square badge with the brand mark inside.</summary>
    public static Border Badge(string brand, double size, double radius = -1)
    {
        if (radius < 0) radius = size * 0.26;
        var mark = new Grid { Width = size, Height = size };
        mark.Children.Add(Mark(brand, size));
        var fill = ColorOf(brand);
        bool dark = fill.R * 0.3 + fill.G * 0.6 + fill.B * 0.1 < 40;
        var badge = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius),
            Background = new SolidColorBrush(fill),
            Child = mark,
            SnapsToDevicePixels = true
        };
        int lum = (int)(fill.R * 0.3 + fill.G * 0.59 + fill.B * 0.11);
        if (dark || lum > 235)
        {
            badge.BorderBrush = Theme.Brush("Lb.Line");
            badge.BorderThickness = new Thickness(Math.Max(0.6, size * 0.03));
        }
        return badge;
    }

    private static FrameworkElement Mark(string brand, double size)
    {
        return brand switch
        {
            "claude" => Starburst(size),
            "chatgpt" => OpenAiKnot(size),
            "gemini" => GeminiSpark(size),
            "grok" => GrokEgg(size),
            "deepseek" => Whale(size),
            "glm" => Letter("Z", size, Colors.White, 0.58, FontWeights.Bold),
            "cursor" => Cube(size),
            "opencode" => Terminal(size),
            _ => Letter("?", size, Colors.White, 0.6, FontWeights.Bold)
        };
    }

    private static TextBlock Letter(string text, double size, Color color, double ratio, FontWeight weight)
    {
        var tb = new TextBlock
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
        return tb;
    }

    /// <summary>Claude's dark twelve-ray starburst.</summary>
    private static FrameworkElement Starburst(double size)
    {
        double c = size / 2;
        double outer = size * 0.42;
        double inner = size * 0.10;
        var ink = new SolidColorBrush(Color.FromRgb(0x22, 0x1B, 0x17));
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6 - Math.PI / 2;
                double len = outer * (i % 3 == 0 ? 1.0 : 0.88);
                ctx.BeginFigure(new Point(c + Math.Cos(a) * inner, c + Math.Sin(a) * inner), false, false);
                ctx.LineTo(new Point(c + Math.Cos(a) * len, c + Math.Sin(a) * len), true, false);
            }
        }
        geo.Freeze();
        var g = new Grid { Width = size, Height = size };
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = geo,
            Stroke = ink,
            StrokeThickness = Math.Max(1.1, size * 0.115),
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Stretch = Stretch.None,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        });
        g.Children.Add(new System.Windows.Shapes.Ellipse
        {
            Width = size * 0.30,
            Height = size * 0.30,
            Fill = ink,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        });
        return g;
    }

    /// <summary>Simplified OpenAI knot: six interlocking arcs.</summary>
    private static FrameworkElement OpenAiKnot(double size)
    {
        double c = size / 2;
        double r = size * 0.255;
        double hexR = size * 0.235;
        var pts = new Point[6];
        for (int i = 0; i < 6; i++)
        {
            double ang = i * Math.PI / 3 - Math.PI / 2;
            pts[i] = new Point(c + Math.Cos(ang) * hexR, c + Math.Sin(ang) * hexR);
        }
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            // interlocking hexagon ring: six chords with rounded joins
            ctx.BeginFigure(pts[0], false, true);
            for (int i = 1; i < 6; i++) ctx.LineTo(pts[i], true, true);
        }
        geo.Freeze();
        return new System.Windows.Shapes.Path
        {
            Data = geo,
            Stroke = new SolidColorBrush(Color.FromRgb(0x0E, 0x0E, 0x10)),
            StrokeThickness = size * 0.095,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Stretch = Stretch.None,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        };
    }

    /// <summary>Gemini's four-point spark with its blue / violet / red gradient.</summary>
    private static FrameworkElement GeminiSpark(double size)
    {
        double c = size / 2;
        double tip = size * 0.44;
        double waist = size * 0.10;
        double diag = size * 0.115;
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(c, c - tip), true, true);
            // north east quadrant, pulled in towards the centre so the sides are concave
            ctx.QuadraticBezierTo(new Point(c + diag, c - diag), new Point(c + tip, c), true, true);
            ctx.QuadraticBezierTo(new Point(c + diag, c + diag), new Point(c, c + tip), true, true);
            ctx.QuadraticBezierTo(new Point(c - diag, c + diag), new Point(c - tip, c), true, true);
            ctx.QuadraticBezierTo(new Point(c - diag, c - diag), new Point(c, c - tip), true, true);
        }
        geo.Freeze();
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x2E, 0x8B, 0xFF), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x8E, 0x75, 0xE8), 0.48));
        brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xE9, 0x42, 0x35), 1));
        return new System.Windows.Shapes.Path
        {
            Data = geo,
            Fill = brush,
            Stretch = Stretch.None,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        };
    }

    /// <summary>Grok's egg: silver egg with two dark slashes.</summary>
    private static FrameworkElement GrokEgg(double size)
    {
        double s = size;
        var canvas = new Canvas { Width = s, Height = s };
        var egg = new System.Windows.Shapes.Ellipse
        {
            Width = s * 0.66,
            Height = s * 0.80,
            Fill = new LinearGradientBrush(Color.FromRgb(0xFA, 0xFB, 0xFD), Color.FromRgb(0xAE, 0xB3, 0xBD), 62)
        };
        Canvas.SetLeft(egg, s * 0.17);
        Canvas.SetTop(egg, s * 0.11);
        canvas.Children.Add(egg);

        var dark = new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0D));
        void Slash(double left, double top, double w, double h, double angle)
        {
            var r = new System.Windows.Shapes.Rectangle
            {
                Width = w,
                Height = h,
                RadiusX = w / 2,
                RadiusY = w / 2,
                Fill = dark,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(angle)
            };
            Canvas.SetLeft(r, left);
            Canvas.SetTop(r, top);
            canvas.Children.Add(r);
        }
        Slash(s * 0.28, s * 0.42, s * 0.10, s * 0.26, -34);
        Slash(s * 0.50, s * 0.30, s * 0.10, s * 0.24, -18);
        return canvas;
    }

    /// <summary>DeepSeek whale silhouette.</summary>
    private static FrameworkElement Whale(double size)
    {
        double s = size;
        var canvas = new Canvas { Width = s, Height = s };
        // body
        var body = new System.Windows.Shapes.Ellipse
        {
            Width = s * 0.62,
            Height = s * 0.46,
            Fill = Brushes.White
        };
        Canvas.SetLeft(body, s * 0.15);
        Canvas.SetTop(body, s * 0.34);
        canvas.Children.Add(body);
        // tail fin
        var fin = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse($"M {s * 0.58} {s * 0.46} C {s * 0.64} {s * 0.26} {s * 0.70} {s * 0.20} {s * 0.84} {s * 0.16} " +
                                   $"C {s * 0.80} {s * 0.32} {s * 0.80} {s * 0.40} {s * 0.78} {s * 0.52} Z"),
            Fill = Brushes.White
        };
        canvas.Children.Add(fin);
        // eye
        var eye = new System.Windows.Shapes.Ellipse
        {
            Width = s * 0.06,
            Height = s * 0.06,
            Fill = new SolidColorBrush(Color.FromRgb(0x52, 0x6F, 0xFF))
        };
        Canvas.SetLeft(eye, s * 0.52);
        Canvas.SetTop(eye, s * 0.44);
        canvas.Children.Add(eye);
        return canvas;
    }

    /// <summary>Cursor's isometric cube.</summary>
    private static FrameworkElement Cube(double size)
    {
        double s = size;
        var g = new Grid { Width = s, Height = s };
        // isometric cube: hexagonal outline with the three visible faces
        var top = new Point(s * 0.50, s * 0.17);
        var left = new Point(s * 0.22, s * 0.33);
        var right = new Point(s * 0.78, s * 0.33);
        var mid = new Point(s * 0.50, s * 0.50);
        var leftBottom = new Point(s * 0.22, s * 0.67);
        var rightBottom = new Point(s * 0.78, s * 0.67);
        var bottom = new Point(s * 0.50, s * 0.83);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(top, false, false);
            ctx.LineTo(left, true, false);
            ctx.LineTo(leftBottom, true, false);
            ctx.LineTo(bottom, true, false);
            ctx.LineTo(rightBottom, true, false);
            ctx.LineTo(right, true, false);
            ctx.LineTo(top, true, false);
            ctx.BeginFigure(mid, false, false);
            ctx.LineTo(bottom, true, false);
            ctx.BeginFigure(mid, false, false);
            ctx.LineTo(left, true, false);
            ctx.BeginFigure(mid, false, false);
            ctx.LineTo(right, true, false);
        }
        geo.Freeze();
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = geo,
            Stroke = Brushes.White,
            StrokeThickness = Math.Max(0.8, size * 0.085),
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Stretch = Stretch.None,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        });
        return g;
    }

    /// <summary>OpenCode's terminal window mark on a tall badge.</summary>
    private static FrameworkElement Terminal(double size)
    {
        var g = new Grid { Width = size, Height = size };
        double w = size * 0.44, h = size * 0.56;
        var body = new Border
        {
            Width = w,
            Height = h,
            CornerRadius = new CornerRadius(size * 0.05),
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(size * 0.035),
            Background = new SolidColorBrush(Color.FromRgb(0x0C, 0x0C, 0x0E)),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            ClipToBounds = true
        };
        var inner = new Grid();
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.38, GridUnitType.Star) });
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.62, GridUnitType.Star) });
        var top = new System.Windows.Shapes.Rectangle { Fill = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x20)) };
        var bottom = new System.Windows.Shapes.Rectangle { Fill = new SolidColorBrush(Color.FromRgb(0xC9, 0xC9, 0xCE)) };
        Grid.SetRow(bottom, 1);
        inner.Children.Add(top);
        inner.Children.Add(bottom);
        body.Child = inner;
        g.Children.Add(body);
        return g;
    }
}
