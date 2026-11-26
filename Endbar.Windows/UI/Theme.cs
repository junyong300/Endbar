using System.Windows;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI;

/// <summary>
/// Semantic resources shared by the shell and every widget. Widgets must only use
/// {DynamicResource ...} keys from this list so themes switch live.
/// </summary>
public static class Theme
{
    public static readonly (string Key, Color Base)[] SemanticKeys =
    {
        ("Lb.Text", Color.FromRgb(0xF5, 0xF5, 0xF7)),
        ("Lb.Text2", Color.FromRgb(0xA1, 0xA1, 0xA8)),
        ("Lb.Text3", Color.FromRgb(0x6E, 0x6E, 0x76)),
        ("Lb.Dock", Color.FromRgb(0x0D, 0x0D, 0x0E)),
        ("Lb.DockBorder", Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)),
        ("Lb.Card", Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF)),
        ("Lb.CardSolid", Color.FromRgb(0x16, 0x16, 0x17)),
        ("Lb.Line", Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)),
        ("Lb.Track", Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF)),
        ("Lb.Hover", Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)),
        ("Lb.Panel", Color.FromRgb(0x1C, 0x1C, 0x1E)),
        ("Lb.Menu", Color.FromRgb(0x20, 0x20, 0x22))
    };

    // Widget accent colours (constant everywhere).
    public static readonly (string Key, Color Color)[] Accents =
    {
        ("Lb.Green", Color.FromRgb(0x30, 0xD1, 0x58)),
        ("Lb.Red", Color.FromRgb(0xFF, 0x45, 0x3A)),
        ("Lb.Orange", Color.FromRgb(0xFF, 0x9F, 0x0A)),
        ("Lb.Yellow", Color.FromRgb(0xFF, 0xD6, 0x0A)),
        ("Lb.Blue", Color.FromRgb(0x0A, 0x84, 0xFF)),
        ("Lb.Pink", Color.FromRgb(0xFF, 0x37, 0x5F)),
        ("Lb.Purple", Color.FromRgb(0xBF, 0x5A, 0xF2)),
        ("Lb.Teal", Color.FromRgb(0x64, 0xD2, 0xFF)),
        ("Lb.Indigo", Color.FromRgb(0x5E, 0x5C, 0xE6))
    };

    public static Color Accent { get; private set; } = Color.FromRgb(0x0A, 0x84, 0xFF);

    private sealed record Palette(
        Color Text, Color Text2, Color Text3, Color Dock, Color DockBorder, Color Card,
        Color CardSolid, Color Line, Color Track, Color Hover, Color Panel, Color Menu);

    private static Palette PaletteFor(DockStyle style) => style switch
    {
        DockStyle.White => new Palette(
            Color.FromRgb(0x0A, 0x0A, 0x0A), Color.FromRgb(0x55, 0x55, 0x5C), Color.FromRgb(0x86, 0x86, 0x8B),
            Color.FromArgb(0xF5, 0xF6, 0xF6, 0xF7), Color.FromArgb(0x14, 0x00, 0x00, 0x00),
            Colors.White, Colors.White, Color.FromArgb(0x12, 0x00, 0x00, 0x00),
            Color.FromArgb(0x1A, 0x00, 0x00, 0x00), Color.FromArgb(0x0F, 0x00, 0x00, 0x00),
            Colors.White, Color.FromArgb(0xF7, 0xFF, 0xFF, 0xFF)),

        DockStyle.Liquid => new Palette(
            Colors.White, Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x17, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF), Color.FromArgb(0xB8, 0x1E, 0x1E, 0x22),
            Color.FromArgb(0xC7, 0x1E, 0x1E, 0x22)),

        DockStyle.Ios => new Palette(
            Colors.White, Color.FromArgb(0xBF, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x6B, 0x32, 0x32, 0x36), Color.FromArgb(0x4D, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x47, 0x78, 0x78, 0x80), Color.FromArgb(0x50, 0x78, 0x78, 0x80),
            Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x47, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF), Color.FromArgb(0xA8, 0x2C, 0x2C, 0x30),
            Color.FromArgb(0xB8, 0x2C, 0x2C, 0x30)),

        DockStyle.Midnight => new Palette(
            Color.FromRgb(0xEE, 0xF1, 0xF8), Color.FromRgb(0x9A, 0xA3, 0xB5), Color.FromRgb(0x6B, 0x72, 0x84),
            Color.FromArgb(0xF2, 0x10, 0x13, 0x1A), Color.FromArgb(0x29, 0x78, 0x96, 0xFF),
            Color.FromArgb(0x0D, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x21, 0x78, 0x96, 0xFF), Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x24, 0x78, 0x96, 0xFF), Color.FromRgb(0x15, 0x19, 0x22),
            Color.FromRgb(0x18, 0x1C, 0x26)),

        DockStyle.Clear => new Palette(
            Colors.White, Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x9E, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x0F, 0x00, 0x00, 0x00), Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x29, 0xFF, 0xFF, 0xFF), Color.FromArgb(0xB8, 0x1C, 0x1C, 0x1E),
            Color.FromArgb(0xCC, 0x1C, 0x1C, 0x1E)),

        _ => new Palette(
            Color.FromRgb(0xF5, 0xF5, 0xF7), Color.FromRgb(0xA1, 0xA1, 0xA8), Color.FromRgb(0x6E, 0x6E, 0x76),
            Color.FromArgb(0xF0, 0x0D, 0x0D, 0x0E), Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF), Color.FromRgb(0x16, 0x16, 0x17),
            Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF),
            Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF), Color.FromRgb(0x1C, 0x1C, 0x1E),
            Color.FromRgb(0x20, 0x20, 0x22))
    };

    public static bool IsLight(DockStyle style) => style is DockStyle.White;

    public static void Apply(AppSettings settings)
    {
        var res = Application.Current?.Resources ?? new ResourceDictionary();
        var p = PaletteFor(settings.Style);

        void Set(string key, Color c) => res[key] = new SolidColorBrush(c);

        Set("Lb.Text", p.Text);
        Set("Lb.Text2", p.Text2);
        Set("Lb.Text3", p.Text3);
        Set("Lb.Dock", p.Dock);
        Set("Lb.DockBorder", p.DockBorder);
        Set("Lb.Card", p.Card);
        Set("Lb.CardSolid", p.CardSolid);
        Set("Lb.Line", p.Line);
        Set("Lb.Track", p.Track);
        Set("Lb.Hover", p.Hover);
        Set("Lb.Panel", p.Panel);
        Set("Lb.Menu", p.Menu);

        Accent = ParseColor(settings.Accent, Color.FromRgb(0x0A, 0x84, 0xFF));
        Set("Lb.Accent", Accent);

        foreach (var (key, color) in Accents) Set(key, color);

        res["Lb.GlassStyle"] = settings.Style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear;
        res["Lb.Style"] = settings.Style.ToString();
        res["Lb.IsLight"] = IsLight(settings.Style);
    }

    public static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try
        {
            var c = (Color)ColorConverter.ConvertFromString(hex.Trim());
            return c;
        }
        catch { return fallback; }
    }

    public static Brush Brush(string key) => (Brush)(Application.Current?.TryFindResource(key) ?? Brushes.White);

    public static Color ColorOf(string key) => Brush(key) is SolidColorBrush sb ? sb.Color : Colors.White;

    public static Brush WithOpacity(Brush brush, double opacity)
    {
        if (brush is SolidColorBrush sb)
        {
            var c = sb.Color;
            return new SolidColorBrush(Color.FromArgb((byte)(byte.MaxValue * opacity), c.R, c.G, c.B));
        }
        return brush;
    }
}
