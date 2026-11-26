using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Narrow layouts used when the dock runs up a side edge.</summary>
internal static class Compact
{
    public const double TileWidth = 44;

    public static StackPanel Column(double spacing = 1) => new()
    {
        Spacing = spacing,
        Orientation = Orientation.Vertical,
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center
    };

    public static TextBlock Value(string text, double size = 11) => new()
    {
        Text = text,
        FontSize = size,
        FontFamily = MacUi.NumFont,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Foreground = MacTheme.Brush("Lb.Text")
    };

    public static TextBlock Caption(string text, double size = 7.6) => new()
    {
        Text = text,
        FontSize = size,
        HorizontalAlignment = HorizontalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
        MaxWidth = TileWidth - 6,
        VerticalAlignment = VerticalAlignment.Center,
        Foreground = MacTheme.Brush("Lb.Text3")
    };

    public static Meter Bar(double value, IBrush brush) => new()
    {
        Height = 3,
        Radius = 1.5,
        Value = value,
        FillBrush = brush,
        Width = TileWidth - 14
    };

    public static Border Wrap(Control child) => new()
    {
        Child = child,
        Padding = new Thickness(0, 3, 0, 3)
    };
}
