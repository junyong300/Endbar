using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Endbar.UI.Widgets;

/// <summary>Brand marks for the web-stats tiles, drawn as vectors (no image assets).</summary>
internal static class WebIcons
{
    // ---------------------------------------------------------------- path data
    public const string XData =
        "M18.901 1.153h3.68l-8.04 9.19L24 22.846h-7.406l-5.8-7.584-6.638 7.584H.474l8.6-9.83L0 1.154h7.594l5.243 6.932ZM17.61 20.644h2.039L6.486 3.24H4.298Z";

    public const string TikTokData =
        "M12.525.02c1.31-.02 2.61-.01 3.91-.02.08 1.53.63 3.09 1.75 4.17 1.12 1.11 2.7 1.62 4.24 1.79v4.03c-1.44-.05-2.89-.35-4.2-.97-.57-.26-1.1-.59-1.62-.93-.01 2.92.01 5.84-.02 8.75-.08 1.4-.54 2.79-1.35 3.94-1.31 1.92-3.58 3.17-5.91 3.21-1.43.08-2.86-.31-4.08-1.03-2.02-1.19-3.44-3.37-3.65-5.71-.02-.5-.03-1-.01-1.49.18-1.9 1.12-3.72 2.58-4.96 1.66-1.44 3.98-2.13 6.15-1.72.02 1.48-.04 2.96-.04 4.44-.99-.32-2.15-.23-3.02.37-.63.41-1.11 1.04-1.36 1.75-.21.51-.15 1.07-.14 1.61.24 1.64 1.82 3.02 3.5 2.87 1.12-.01 2.19-.66 2.77-1.61.19-.33.4-.67.41-1.06.1-1.79.06-3.57.07-5.36.01-4.03-.01-8.05.02-12.07z";

    public const string YouTubeData =
        "M23.498 6.186a3.016 3.016 0 0 0-2.122-2.136C19.505 3.545 12 3.545 12 3.545s-7.505 0-9.377.505A3.017 3.017 0 0 0 .502 6.186C0 8.07 0 12 0 12s0 3.93.502 5.814a3.016 3.016 0 0 0 2.122 2.136c1.871.505 9.376.505 9.376.505s7.505 0 9.377-.505a3.015 3.015 0 0 0 2.122-2.136C24 15.93 24 12 24 12s0-3.93-.502-5.814zM9.545 15.568V8.432L15.818 12l-6.273 3.568z";

    public const string GitHubData =
        "M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12";

    public const string SupabaseData =
        "M11.9 1.036c-.015-.986-1.26-1.41-1.874-.637L.764 12.05C-.33 13.427.65 15.455 2.382 15.455h9.579l.011 7.51c.015.985 1.26 1.411 1.874.637l9.262-11.651c1.094-1.377.113-3.405-1.619-3.405h-9.58l-.01-7.51z";

    public const string FlameData =
        "M13.5 0.67s.74 2.65.74 4.8c0 2.06-1.35 3.73-3.41 3.73-2.07 0-3.78-1.67-3.78-3.73l.03-.36C5.21 7.51 4 10.62 4 14c0 4.42 3.58 8 8 8s8-3.58 8-8C20 8.61 17.41 3.8 13.5.67zM11.71 19c-1.78 0-3.22-1.4-3.22-3.14 0-1.62 1.05-2.76 2.81-3.12 1.77-.36 3.6-1.21 4.62-2.58.39 1.29.59 2.65.59 4.04 0 2.65-2.15 4.8-4.8 4.8z";

    // ------------------------------------------------------------------- marks
    /// <summary>Google Search Console: magnifier + three rising bars on a white squircle.</summary>
    public static FrameworkElement SearchConsole(double size = 15.4)
    {
        var c = WebKit.Layer(16, 16);
        var red = new Ellipse { Width = 4.0, Height = 4.0, Fill = WebKit.HexB("#EA4335") };
        WebKit.Put(c, red, 4.6, 6.8);
        var green = new Rectangle { Width = 3.3, Height = 9.8, RadiusX = 1.65, RadiusY = 1.65, Fill = WebKit.HexB("#34A853") };
        WebKit.Put(c, green, 6.3, 4.5);
        var blue = new Rectangle { Width = 5.4, Height = 14.0, RadiusX = 2.7, RadiusY = 2.7, Fill = WebKit.HexB("#4285F4") };
        WebKit.Put(c, blue, 10.2, 0.3);
        var handle = new Line
        {
            X1 = 3.2,
            Y1 = 11.6,
            X2 = 0.8,
            Y2 = 15.2,
            Stroke = WebKit.HexB("#FBBC05"),
            StrokeThickness = 2.3,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        c.Children.Add(handle);
        var yellow = new Ellipse { Width = 5.9, Height = 5.9, Fill = WebKit.HexB("#FBBC05") };
        WebKit.Put(c, yellow, 0.7, 8.5);
        return WebKit.Box(c, size);
    }

    /// <summary>DataFast: orange equaliser bars inside a hairline ring.</summary>
    public static FrameworkElement DataFast(double size = 9.4, Brush? ring = null)
    {
        var bars = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        double[] h = { 2.1, 3.4, 4.6 };
        for (int i = 0; i < h.Length; i++)
        {
            bars.Children.Add(new Rectangle
            {
                Width = 0.95,
                Height = h[i],
                RadiusX = 0.45,
                RadiusY = 0.45,
                Fill = WebKit.HexB("#FF6A20"),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(i == 0 ? 0 : 0.75, 0, 0, 0)
            });
        }
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            BorderBrush = ring ?? WebKit.HexB("#69696A"),
            BorderThickness = new Thickness(0.95),
            Child = new Grid { Children = { new Border { Child = bars, VerticalAlignment = VerticalAlignment.Center } } }
        };
    }

    public static FrameworkElement Plausible(double h = 19.1)
    {
        var c = WebKit.Layer(26, 34);
        var bowl = new Ellipse { Width = 25.8, Height = 23.4, Fill = Brushes.White };
        WebKit.Put(c, bowl, 0.1, 0);
        var lobe = new Rectangle
        {
            Width = 14.8,
            Height = 12.6,
            RadiusX = 6.3,
            RadiusY = 6.3,
            Fill = Brushes.White
        };
        WebKit.Put(c, lobe, 10.9, 11.2);
        var leg = new Path
        {
            Data = Geometry.Parse("M0.4 11.0 H9.2 V23.8 C9.2 28.6 6.4 32.6 1.2 34 H0.4 Z"),
            Fill = Brushes.White,
            Stretch = Stretch.Fill,
            Width = 9.0,
            Height = 23.2
        };
        WebKit.Put(c, leg, 0.2, 10.8);
        var cut = new Rectangle { Width = 1.05, Height = 13.4, Fill = WebKit.HexB("#5750EB") };
        WebKit.Put(c, cut, 10.1, 11.2);
        return WebKit.Box(c, h);
    }

    public static FrameworkElement Dub(double size = 19.1)
    {
        var c = WebKit.Layer(24, 24);
        var ring = new Ellipse
        {
            Width = 18.2,
            Height = 18.2,
            Stroke = Brushes.White,
            StrokeThickness = 4.35,
            Fill = Brushes.Transparent
        };
        WebKit.Put(c, ring, 0.2, 2.6);
        var stem = new Rectangle
        {
            Width = 4.7,
            Height = 21.8,
            RadiusX = 1.8,
            RadiusY = 1.8,
            Fill = Brushes.White
        };
        WebKit.Put(c, stem, 17.5, 1.1);
        var foot = new Rectangle { Width = 7.0, Height = 4.4, Fill = Brushes.White };
        WebKit.Put(c, foot, 13.4, 19.2);
        return WebKit.Box(c, size);
    }

    public static FrameworkElement Resend(double size = 19.0)
    {
        var c = WebKit.Layer(26, 26);
        var mark = new Path
        {
            Data = Geometry.Parse(
                "M0.4 0.4 H18.6 C22.6 0.4 24.7 2.5 24.7 6.4 V9.1 " +
                "C24.7 11.9 22.8 13.6 19.6 13.8 L13.5 13.8 L25.2 26 " +
                "H17.5 L6.9 13.8 L10.6 12.3 L14.5 10.2 L14.5 4.7 H0.4 Z"),
            Fill = Brushes.White,
            Stretch = Stretch.None,
            IsHitTestVisible = false
        };
        c.Children.Add(mark);
        return WebKit.Box(c, size);
    }

    public static FrameworkElement Linear(double size = 19.1)
    {
        var c = WebKit.Layer(24, 24);
        var disc = new Ellipse { Width = 20.6, Height = 20.6, Fill = Brushes.White };
        WebKit.Put(c, disc, 1.7, 1.7);
        var clipped = new Canvas { Width = 24, Height = 24, Clip = new EllipseGeometry(new Point(12, 12), 10.3, 10.3) };
        foreach (double sum in new[] { 12.6, 19.6, 26.6 })
        {
            clipped.Children.Add(new Line
            {
                X1 = -6,
                Y1 = sum + 6,
                X2 = sum / 2.0,
                Y2 = sum / 2.0,
                Stroke = WebKit.HexB("#5D6AD3"),
                StrokeThickness = 1.75
            });
        }
        c.Children.Add(clipped);
        return WebKit.Box(c, size);
    }

    public static FrameworkElement Supabase(double size = 18.8) =>
        WebKit.Glyph(SupabaseData, size, size, WebKit.HexB("#3ECF8E"), FillRule.Nonzero);

    public static FrameworkElement XMark(double size = 18.6) =>
        WebKit.Glyph(XData, size, size, Brushes.White);

    public static FrameworkElement TikTok(double size = 18.8) =>
        WebKit.Glyph(TikTokData, size * 0.92, size, Brushes.White);

    public static FrameworkElement YouTube(double w = 18.9, double h = 13.4) =>
        WebKit.Glyph(YouTubeData, w, h, Brushes.White);

    public static FrameworkElement Instagram(double size = 19.1)
    {
        var c = WebKit.Layer(24, 24);
        var body = new Rectangle
        {
            Width = 21.6,
            Height = 21.6,
            RadiusX = 6.8,
            RadiusY = 6.8,
            Stroke = Brushes.White,
            StrokeThickness = 1.85
        };
        WebKit.Put(c, body, 1.2, 1.2);
        var lens = new Ellipse
        {
            Width = 9.8,
            Height = 9.8,
            Stroke = Brushes.White,
            StrokeThickness = 1.85
        };
        WebKit.Put(c, lens, 7.1, 7.1);
        var flash = new Ellipse { Width = 2.2, Height = 2.2, Fill = Brushes.White };
        WebKit.Put(c, flash, 15.8, 5.4);
        return WebKit.Box(c, size);
    }

    public static FrameworkElement Gmail(double w = 23.6)
    {
        var c = WebKit.Layer(24, 16);
        var body = new Rectangle
        {
            Width = 23.2,
            Height = 15.2,
            RadiusX = 2.6,
            RadiusY = 2.6,
            Fill = WebKit.HexB("#F4F5F7")
        };
        WebKit.Put(c, body, 0.4, 0.4);
        var host = new Canvas
        {
            Width = 24,
            Height = 16,
            Clip = new RectangleGeometry(new Rect(0.4, 0.4, 23.2, 15.2), 2.6, 2.6)
        };
        var crease = new Path
        {
            Data = Geometry.Parse("M0.6 0.6 L12 9.4 L23.4 0.6"),
            Stroke = WebKit.HexB("#C7CED8"),
            StrokeThickness = 1.35,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        var crease2 = new Path
        {
            Data = Geometry.Parse("M1.4 14.9 L12 9.6 L22.6 14.9"),
            Stroke = WebKit.HexB("#EDF0F4"),
            StrokeThickness = 0.9,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        host.Children.Add(crease);
        host.Children.Add(crease2);
        WebKit.Put(c, host, 0, 0);
        return WebKit.Box(c, w);
    }

    /// <summary>Simple-icons GitHub mark: a disc with the cat knocked out.</summary>
    public static FrameworkElement GitHub(double size = 17.6, Brush? fill = null) =>
        WebKit.Glyph(GitHubData, size, size, fill ?? Brushes.White, FillRule.EvenOdd);

    /// <summary>White disc with the cat knocked out (overview tile) / dark badge variant.</summary>
    public static FrameworkElement GitHubBadge(double size = 17.6, Brush? ring = null)
    {
        var grid = new Grid { Width = size, Height = size };
        grid.Children.Add(WebKit.Glyph(GitHubData, size, size, Brushes.White, FillRule.EvenOdd));
        if (ring is not null)
        {
            grid.Children.Add(new Ellipse
            {
                Width = size,
                Height = size,
                Stroke = ring,
                StrokeThickness = 0.7,
                Margin = new Thickness(-0.6)
            });
        }
        return grid;
    }

    /// <summary>Dark disc with the cat knocked out in white (the "7 unread" tile mark).</summary>
    public static FrameworkElement GitHubInverse(double size = 13.7, Brush? ring = null)
    {
        var host = new Grid { Width = size, Height = size };
        host.Children.Add(new Ellipse
        {
            Width = size,
            Height = size,
            Fill = WebKit.HexB("#0B0B0B"),
            Stroke = ring ?? WebKit.W(0.20),
            StrokeThickness = 0.7
        });
        host.Children.Add(new Ellipse
        {
            Width = size * 0.88,
            Height = size * 0.88,
            Fill = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        var cat = new Grid { Width = size * 0.88, Height = size * 0.88 };
        cat.Children.Add(WebKit.Glyph(GitHubData, size * 0.86, size * 0.82, WebKit.HexB("#0B0B0B"), FillRule.EvenOdd));
        host.Children.Add(cat);
        return host;
    }

    public static FrameworkElement Flame(double size = 8)
    {
        var geo = Geometry.Parse(FlameData);
        if (geo is PathGeometry pg && !pg.IsFrozen) pg.FillRule = FillRule.EvenOdd;
        return new Path
        {
            Data = geo,
            Fill = new LinearGradientBrush(
                new GradientStopCollection { new(Color.FromRgb(0xFF, 0xC2, 0x2A), 0), new(Color.FromRgb(0xFF, 0x6A, 0x20), 1) },
                new Point(0.5, 0), new Point(0.5, 1)),
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    // ---------------------------------------------------------- gradient fills
    public static Brush InstagramBrush() => new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0xF9, 0xB2, 0x5A), 0.0),
            new(Color.FromRgb(0xF7, 0x77, 0x2E), 0.22),
            new(Color.FromRgb(0xE1, 0x2F, 0x72), 0.52),
            new(Color.FromRgb(0xB2, 0x3D, 0xB8), 0.76),
            new(Color.FromRgb(0x5F, 0x4F, 0xC4), 1.0)
        },
        new Point(0, 1), new Point(1, 0));

    public static Brush GmailBrush() => new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0x00, 0xC4, 0xFC), 0.0),
            new(Color.FromRgb(0x01, 0xA6, 0xF6), 0.55),
            new(Color.FromRgb(0x0B, 0x6F, 0xEE), 1.0)
        },
        new Point(0.5, 0), new Point(0.5, 1));

    public static Color Hex(string hex) => WebKit.Hex(hex);
}

