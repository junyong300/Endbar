using Avalonia.Media;
using Endbar.Core;

namespace Endbar.Mac;

/// <summary>
/// Semantic colours for the macOS dock, mirroring the Windows theme keys so widget
/// code can be ported one-to-one. Reapplied whenever the dock style changes.
/// </summary>
public static class MacTheme
{
    private sealed record Palette(
        Color Text, Color Text2, Color Text3, Color Dock, Color DockBorder, Color Card,
        Color CardSolid, Color Line, Color Track, Color Hover, Color Panel, Color Menu);

    public static Color Accent { get; private set; } = Color.Parse("#0A84FF");
    public static bool IsLight { get; private set; }
    public static bool Glass { get; private set; }

    private static readonly Dictionary<string, IBrush> Brushes = new();

    public static event Action? Changed;

    public static readonly (string Key, Color Color)[] Accents =
    {
        ("Lb.Green", Color.Parse("#30D158")),
        ("Lb.Red", Color.Parse("#FF453A")),
        ("Lb.Orange", Color.Parse("#FF9F0A")),
        ("Lb.Yellow", Color.Parse("#FFD60A")),
        ("Lb.Blue", Color.Parse("#0A84FF")),
        ("Lb.Pink", Color.Parse("#FF375F")),
        ("Lb.Purple", Color.Parse("#BF5AF2")),
        ("Lb.Teal", Color.Parse("#64D2FF")),
        ("Lb.Indigo", Color.Parse("#5E5CE6"))
    };

    public static readonly (string Key, Color Color)[] Brands =
    {
        ("claude", Color.Parse("#D97757")),
        ("chatgpt", Colors.White),
        ("gemini", Colors.White),
        ("opencode", Color.Parse("#141416")),
        ("grok", Color.Parse("#141416")),
        ("deepseek", Color.Parse("#526FFF")),
        ("glm", Color.Parse("#1B1B1E")),
        ("cursor", Color.Parse("#050506"))
    };

    private static Palette PaletteFor(DockStyle style) => style switch
    {
        DockStyle.White => new Palette(
            Color.Parse("#0A0A0A"), Color.Parse("#55555C"), Color.Parse("#86868B"),
            Color.Parse("#F5F5F7"), Color.Parse("#14000000"),
            Colors.White, Colors.White, Color.Parse("#12000000"),
            Color.Parse("#1A000000"), Color.Parse("#0F000000"),
            Colors.White, Color.Parse("#F7FFFFFF")),

        DockStyle.Liquid => new Palette(
            Colors.White, Color.Parse("#B8FFFFFF"), Color.Parse("#8CFFFFFF"),
            Color.Parse("#1AFFFFFF"), Color.Parse("#38FFFFFF"),
            Color.Parse("#17FFFFFF"), Color.Parse("#22FFFFFF"),
            Color.Parse("#29FFFFFF"), Color.Parse("#33FFFFFF"),
            Color.Parse("#29FFFFFF"), Color.Parse("#B81E1E22"),
            Color.Parse("#C71E1E22")),

        DockStyle.Ios => new Palette(
            Colors.White, Color.Parse("#BFFFFFFF"), Color.Parse("#8CFFFFFF"),
            Color.Parse("#6B323236"), Color.Parse("#4DFFFFFF"),
            Color.Parse("#47787880"), Color.Parse("#50787880"),
            Color.Parse("#38FFFFFF"), Color.Parse("#47FFFFFF"),
            Color.Parse("#2EFFFFFF"), Color.Parse("#A82C2C30"),
            Color.Parse("#B82C2C30")),

        DockStyle.Midnight => new Palette(
            Color.Parse("#EEF1F8"), Color.Parse("#9AA3B5"), Color.Parse("#6B7284"),
            Color.Parse("#F210131A"), Color.Parse("#297896FF"),
            Color.Parse("#0DFFFFFF"), Color.Parse("#14FFFFFF"),
            Color.Parse("#217896FF"), Color.Parse("#1FFFFFFF"),
            Color.Parse("#247896FF"), Color.Parse("#151922"),
            Color.Parse("#181C26")),

        DockStyle.Clear => new Palette(
            Colors.White, Color.Parse("#CCFFFFFF"), Color.Parse("#9EFFFFFF"),
            Color.Parse("#0F000000"), Color.Parse("#29FFFFFF"),
            Color.Parse("#14FFFFFF"), Color.Parse("#1AFFFFFF"),
            Color.Parse("#33FFFFFF"), Color.Parse("#38FFFFFF"),
            Color.Parse("#29FFFFFF"), Color.Parse("#B81C1C1E"),
            Color.Parse("#CC1C1C1E")),

        _ => new Palette(
            Color.Parse("#F5F5F7"), Color.Parse("#A1A1A8"), Color.Parse("#6E6E76"),
            Color.Parse("#F00D0D0E"), Color.Parse("#1AFFFFFF"),
            Color.Parse("#0FFFFFFF"), Color.Parse("#161617"),
            Color.Parse("#14FFFFFF"), Color.Parse("#24FFFFFF"),
            Color.Parse("#1AFFFFFF"), Color.Parse("#1C1C1E"),
            Color.Parse("#202022"))
    };

    public static void Apply(DockStyle style, string? accentHex)
    {
        var p = PaletteFor(style);
        Brushes["Lb.Text"] = Fill(p.Text);
        Brushes["Lb.Text2"] = Fill(p.Text2);
        Brushes["Lb.Text3"] = Fill(p.Text3);
        Brushes["Lb.Dock"] = Fill(p.Dock);
        Brushes["Lb.DockBorder"] = Fill(p.DockBorder);
        Brushes["Lb.Card"] = Fill(p.Card);
        Brushes["Lb.CardSolid"] = Fill(p.CardSolid);
        Brushes["Lb.Line"] = Fill(p.Line);
        Brushes["Lb.Track"] = Fill(p.Track);
        Brushes["Lb.Hover"] = Fill(p.Hover);
        Brushes["Lb.Panel"] = Fill(p.Panel);
        Brushes["Lb.Menu"] = Fill(p.Menu);

        Accent = ParseColor(accentHex, Color.Parse("#0A84FF"));
        Brushes["Lb.Accent"] = Fill(Accent);
        foreach (var (key, color) in Accents) Brushes[key] = Fill(color);
        foreach (var (key, color) in Brands) Brushes[key] = Fill(color);

        IsLight = style == DockStyle.White;
        Glass = style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear;
        Changed?.Invoke();
    }

    public static IBrush Brush(string key) =>
        Brushes.TryGetValue(key, out var brush) ? brush : Brushes["Lb.Text"];

    public static Color ColorOf(string key) => Brush(key) is ISolidColorBrush sb ? sb.Color : Colors.White;

    public static IBrush Fill(Color color) => new SolidColorBrush(color);

    public static IBrush Alpha(Color color, double alpha) =>
        new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(alpha * 255, 0, 255), color.R, color.G, color.B));

    public static IBrush Alpha(string key, double alpha) => Alpha(ColorOf(key), alpha);

    public static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try { return Color.Parse(hex.Trim()); }
        catch { return fallback; }
    }

    static MacTheme() => Apply(DockStyle.Black, "#0A84FF");
}
