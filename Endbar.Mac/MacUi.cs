using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac;

/// <summary>Tiny helpers so ported widget code stays as compact as the Windows version.</summary>
public static class MacUi
{
    public static readonly FontFamily NumFont = FontFamily.Parse("SF Pro Display, SF Pro Text, Helvetica Neue");
    public static readonly FontFamily TxtFont = FontFamily.Parse("SF Pro Text, Helvetica Neue");

    public static TextBlock Text(string text, double size, IBrush? brush = null, FontWeight? weight = null,
        TextAlignment align = TextAlignment.Left, double? maxWidth = null)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? MacTheme.Brush("Lb.Text"),
            FontWeight = weight ?? FontWeight.Normal,
            TextAlignment = align,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (maxWidth.HasValue) tb.MaxWidth = maxWidth.Value;
        return tb;
    }

    public static TextBlock Num(string text, double size, IBrush? brush = null) =>
        Text(text, size, brush, FontWeight.SemiBold);

    public static TextBlock Number(string text, double size, IBrush? brush = null)
    {
        var tb = Num(text, size, brush);
        tb.FontFamily = NumFont;
        return tb;
    }

    public static Border Round(Control child, double radius, IBrush? fill = null, IBrush? border = null,
        double borderThickness = 0, Thickness? padding = null)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(radius),
            Child = child,
            Background = fill,
            BorderBrush = border,
            BorderThickness = new Thickness(borderThickness)
        };
        if (padding.HasValue) b.Padding = padding.Value;
        return b;
    }

    public static Border Pill(Control child, IBrush fill, double radius = 999, Thickness? padding = null) =>
        Round(child, radius, fill, null, 0, padding ?? new Thickness(5, 1.5, 5, 1.5));

    public static StackPanel Row(double gap = 0, params Control[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = gap, VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in children) sp.Children.Add(c);
        return sp;
    }

    public static StackPanel Col(double gap = 0, params Control[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Vertical, Spacing = gap, VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in children) sp.Children.Add(c);
        return sp;
    }

    public static Grid Grid2(Control a, Control b, double gap = 0)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        g.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        if (a is Control fa) fa.Margin = new Thickness(0, 0, gap, 0);
        Grid.SetColumn(a, 0);
        Grid.SetColumn(b, 1);
        g.Children.Add(a);
        g.Children.Add(b);
        return g;
    }

    public static Border Bar(double width, double height, IBrush fill, double radius) =>
        new() { Width = width, Height = height, Background = fill, CornerRadius = new CornerRadius(radius) };

    public static Ellipse Dot(double size, IBrush fill) => new() { Width = size, Height = size, Fill = fill };

    public static IBrush Accent(double alpha = 1) => MacTheme.Alpha(MacTheme.Accent, alpha);

    public static IBrush FromHex(string hex, double alpha = 1)
    {
        var c = MacTheme.ParseColor(hex, Colors.Gray);
        return MacTheme.Alpha(c, alpha);
    }

    public static IBrush A(Color c, double alpha) => MacTheme.Alpha(c, alpha);

    public static IBrush Grad(Color from, Color to) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(from, 0),
            new GradientStop(to, 1)
        }
    };

    public static void Shadow(Border el, double blur = 10, double y = 2, double opacity = 0.35) =>
        el.BoxShadow = BoxShadows.Parse($"0 {y} {blur} 0 #{((byte)Math.Clamp(opacity * 255, 0, 255)):X2}000000");

    public static void Shadow(Control el, double blur = 10, double y = 2, double opacity = 0.35) =>
        el.Effect = new DropShadowEffect { BlurRadius = blur, OffsetY = y, Opacity = opacity, Color = Colors.Black };

    /// <summary>Rounded translucent surface used by dock slots and cards.</summary>
    public static Border Surface(Control child, double radius, IBrush fill, Thickness? padding = null) =>
        Round(child, radius, fill, null, 0, padding);

    public static Button Flat(string text, Action click, double size = 11.5)
    {
        var b = new Button
        {
            Content = Text(text, size, MacTheme.Brush("Lb.Text"), FontWeight.Medium),
            Padding = new Thickness(10, 5, 10, 5),
            Background = MacTheme.Brush("Lb.Hover"),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };
        b.Click += (_, _) => click();
        return b;
    }
}
