using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI.Widgets;

/// <summary>Shared bits for the apps &amp; files family.</summary>
internal static class Fil
{
    public static Brush Br(string key) => Theme.Brush(key);
    public static Color C(string key) => Theme.ColorOf(key);
    public static Brush A(Color c, double alpha) => Ui.A(c, alpha);
    public static bool Light => Theme.IsLight(SettingsStore.Current.Style);
    public static Brush Ovl(double alpha) => Ui.A(Light ? Colors.Black : Colors.White, alpha);

    public static TextBlock Txt(string text, double size, Brush? brush = null, FontWeight? weight = null)
    {
        var tb = Ui.Text(text, size, brush, weight);
        tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        return tb;
    }

    public static TextBlock Num(string text, double size, Brush? brush = null)
    {
        var tb = Txt(text, size, brush ?? Br("Lb.Text"), FontWeights.SemiBold);
        tb.FontFamily = Ui.NumFont;
        return tb;
    }

    public static System.Windows.Shapes.Path Icon(string data, double size, Brush? stroke = null, double thickness = 1.2, Brush? fill = null)
    {
        var p = new System.Windows.Shapes.Path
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
            VerticalAlignment = VerticalAlignment.Center
        };
        return p;
    }

    /// <summary>Document glyph, the generic file icon used by every list.</summary>
    public static FrameworkElement Doc(double w, Brush fill, Brush? fold = null)
    {
        double h = w * 1.24;
        var c = new Canvas { Width = 14, Height = 17.4 };
        c.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M2,1 H8.6 L12,4.4 V16.4 H2 Z"),
            Fill = fill
        });
        c.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M8.6,1 V4.4 H12 Z"),
            Fill = fold ?? Ui.A(Colors.Black, 0.26)
        });
        return new Viewbox
        {
            Width = w,
            Height = h,
            Stretch = Stretch.Uniform,
            Child = c,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    public static readonly Dictionary<string, Color> ExtTint = new(StringComparer.OrdinalIgnoreCase)
    {
        ["png"] = Color.FromRgb(0x30, 0xD1, 0x58),
        ["jpg"] = Color.FromRgb(0x30, 0xD1, 0x58),
        ["jpeg"] = Color.FromRgb(0x30, 0xD1, 0x58),
        ["webp"] = Color.FromRgb(0x30, 0xD1, 0x58),
        ["pdf"] = Color.FromRgb(0xFF, 0x45, 0x3A),
        ["fig"] = Color.FromRgb(0xBF, 0x5A, 0xF2),
        ["zip"] = Color.FromRgb(0xFF, 0x9F, 0x0A),
        ["exe"] = Color.FromRgb(0x0A, 0x84, 0xFF),
        ["mp4"] = Color.FromRgb(0xFF, 0x37, 0x5F),
        ["mp3"] = Color.FromRgb(0x30, 0xD1, 0x58),
        ["docx"] = Color.FromRgb(0x0A, 0x84, 0xFF),
        ["xlsx"] = Color.FromRgb(0x30, 0xD1, 0x58),
        ["pptx"] = Color.FromRgb(0xFF, 0x9F, 0x0A),
        ["txt"] = Color.FromRgb(0x8E, 0x8E, 0x93)
    };

    public static Color TintFor(string name)
    {
        var ext = System.IO.Path.GetExtension(name).TrimStart('.').ToLowerInvariant();
        return ExtTint.TryGetValue(ext, out var c) ? c : Color.FromRgb(0x8E, 0x8E, 0x93);
    }

    /// <summary>Several stroke/fill sub-paths kept in one 16x16 space (no per-path stretching).</summary>
    public static FrameworkElement MultiGlyph(double size, Brush stroke, double thickness, params string[] parts)
    {
        var canvas = new Canvas { Width = 16, Height = 16 };
        foreach (var data in parts)
        {
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(data),
                Stroke = stroke,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Fill = null
            });
        }
        return new Viewbox
        {
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            Child = canvas,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    /// <summary>Tiny uppercase label with letter tracking (WPF has no letter-spacing).</summary>
    public static FrameworkElement TrackedLabel(string text, double size, double tracking, Brush brush)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        for (int i = 0; i < text.Length; i++)
        {
            var ch = new TextBlock
            {
                Text = text[i].ToString(),
                FontSize = size,
                FontWeight = FontWeights.SemiBold,
                Foreground = brush,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (i < text.Length - 1) ch.Margin = new Thickness(0, 0, tracking, 0);
            row.Children.Add(ch);
        }
        return row;
    }
}

/// <summary>Start logo + pinned app icons with running dots.</summary>
public sealed class AppsTile : WidgetBase
{
    private const int Slots = 7;
    private readonly List<Grid> _cells = new();
    private readonly List<Ellipse> _dots = new();
    private readonly List<Border> _iconHosts = new();
    private List<StartApp> _apps = new();
    private int _tick;

    public override string Id => "apps";
    public override string Category => "apps";
    public override string DisplayName => "Apps";
    public override double Aspect => 5.43;

    public AppsTile()
    {
        var root = new Grid();
        for (int i = 0; i < Slots; i++)
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // start logo
        var startCell = new Grid();
        var logo = new Border
        {
            Width = 24.5,
            Height = 24.5,
            CornerRadius = new CornerRadius(6.5),
            Background = Fil.Ovl(0.10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = WindowsLogo(14.6),
            Cursor = Cursors.Hand
        };
        logo.MouseLeftButtonUp += (_, e) => { try { AppCommands.OpenStart(); } catch { } e.Handled = true; };
        startCell.Children.Add(logo);
        _cells.Add(startCell);
        root.Children.Add(startCell);

        for (int i = 1; i < Slots; i++)
        {
            var cell = new Grid();
            var host = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = LetterIcon("?", Color.FromRgb(0x8E, 0x8E, 0x93), 24)
            };
            var dot = new Ellipse
            {
                Width = 2.6,
                Height = 2.6,
                Fill = Fil.Br("Lb.Accent"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 3.6),
                Visibility = Visibility.Collapsed
            };
            cell.Children.Add(host);
            cell.Children.Add(dot);
            int index = i;
            host.MouseLeftButtonUp += (_, e) =>
            {
                try
                {
                    var app = index - 1 < _apps.Count ? _apps[index - 1] : null;
                    if (app != null) StartAppLauncher.Launch(app);
                }
                catch { }
                e.Handled = true;
            };
            Grid.SetColumn(cell, i);
            _cells.Add(cell);
            _iconHosts.Add(host);
            _dots.Add(dot);
            root.Children.Add(cell);
        }

        Content = root;
        Reload();
    }

    private static FrameworkElement WindowsLogo(double size)
    {
        var g = new Grid { Width = size, Height = size };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < 4; i++)
        {
            var sq = new Border
            {
                Background = Fil.Br("Lb.Text"),
                CornerRadius = new CornerRadius(size * 0.06),
                Margin = new Thickness(i % 2 == 0 ? 0 : size * 0.055, i < 2 ? 0 : size * 0.055,
                    i % 2 == 0 ? size * 0.055 : 0, i < 2 ? size * 0.055 : 0)
            };
            Grid.SetColumn(sq, i % 2);
            Grid.SetRow(sq, i / 2);
            g.Children.Add(sq);
        }
        return g;
    }

    internal static FrameworkElement LetterIcon(string letter, Color tint, double size)
    {
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.26),
            Background = new LinearGradientBrush(
                Color.FromArgb(255, (byte)Math.Min(255, tint.R + 40), (byte)Math.Min(255, tint.G + 40), (byte)Math.Min(255, tint.B + 40)),
                tint, 90),
            Child = new TextBlock
            {
                Text = string.IsNullOrEmpty(letter) ? "?" : letter[..1].ToUpperInvariant(),
                FontSize = size * 0.46,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    private void Reload()
    {
        try
        {
            var pinned = AppsService.I.Pinned;
            var all = AppsService.I.All;
            var apps = new List<StartApp>();
            foreach (var p in pinned)
                if (!apps.Any(a => string.Equals(a.Path, p.Path, StringComparison.OrdinalIgnoreCase)))
                    apps.Add(p);
            // fill the remaining slots with start-menu apps so the row never looks half empty
            foreach (var a in all)
            {
                if (apps.Count >= Slots - 1) break;
                if (apps.Any(x => string.Equals(x.Path, a.Path, StringComparison.OrdinalIgnoreCase))) continue;
                apps.Add(a);
            }
            _apps = apps.Take(Slots - 1).ToList();
            if (_apps.Count == 0)
            {
                _apps = new List<StartApp>
                {
                    new() { Name = "Brave" }, new() { Name = "X" }, new() { Name = "Files" },
                    new() { Name = "Telegram" }, new() { Name = "Terminal" }, new() { Name = "Code" }
                };
            }
            var palette = new[]
            {
                Color.FromRgb(0xFB, 0x54, 0x1B), Color.FromRgb(0x1D, 0x9B, 0xF0), Color.FromRgb(0xFF, 0xC8, 0x3C),
                Color.FromRgb(0x2A, 0xAB, 0xEE), Color.FromRgb(0x5F, 0x6B, 0x74), Color.FromRgb(0x0A, 0x84, 0xFF)
            };
            for (int i = 0; i < Slots - 1; i++)
            {
                var host = _iconHosts[i];
                if (i < _apps.Count)
                {
                    var app = _apps[i];
                    var icon = app.Icon ?? IconUtil.FromFile(app.Path);
                    host.Child = icon != null
                        ? new Image { Source = icon, Stretch = Stretch.UniformToFill }
                        : LetterIcon(app.Name, palette[i % palette.Length], 24);
                    _dots[i].Visibility = app.Running ? Visibility.Visible : Visibility.Collapsed;
                }
                else
                {
                    host.Child = null;
                    _dots[i].Visibility = Visibility.Collapsed;
                }
            }
        }
        catch { }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _tick++;
            if (_tick % 12 != 0) return;
            AppsService.I.ReloadIcons();
            Reload();
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new AppsCard();
}

/// <summary>Clock + the last couple of files that were opened.</summary>
public sealed class RecentlyOpenedWidget : WidgetBase
{
    private readonly Border _appCircle;
    private readonly FrameworkElement _docHost;
    private readonly Grid _appHost;
    private readonly Grid _docGrid;
    private int _tick;
    private string _lastKey = "";

    public override string Id => "recently-opened";
    public override string Category => "apps";
    public override string DisplayName => "Recently Opened";
    public override double Aspect => 1.75;
    public override double CardWidth => 344;

    public RecentlyOpenedWidget()
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var clock = new Grid { Width = 9.4, Height = 9.4 };
        clock.Children.Add(Fil.MultiGlyph(9.4, Fil.Br("Lb.Text2"), 1.8,
            "M8,3.4 A4.6,4.6 0 0,1 8,12.6 A4.6,4.6 0 0,1 8,3.4",
            "M8,5.2 V8 L10.2,9.5",
            "M2.1,3.4 L4.9,2.7 L5.0,5.5"));
        clock.Margin = new Thickness(0, 0, 8.6, 0);
        clock.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(clock);

        _appHost = new Grid { Width = 17, Height = 17 };
        var circle = new Border
        {
            Width = 17,
            Height = 17,
            CornerRadius = new CornerRadius(8.5),
            Background = Fil.Br("Lb.Blue"),
            Child = Fil.Icon("M3.2,5.6 L12.8,8 L3.2,10.4 Z M3.2,5.6 V10.4", 9, null, 0, Brushes.White)
        };
        _appCircle = circle;
        _appHost.Children.Add(circle);
        _appHost.Margin = new Thickness(0, 0, 8.6, 0);
        row.Children.Add(_appHost);

        _docGrid = new Grid { Width = 14, Height = 17.4 };
        _docHost = Fil.Doc(14, Fil.Br("Lb.Text"), Fil.Ovl(0.22));
        _docGrid.Children.Add(_docHost);
        row.Children.Add(_docGrid);

        Content = row;
        Refresh();
    }

    private void Refresh()
    {
        try
        {
            FilesStore.I.Touch();
            var recent = FilesStore.I.Recent;
            if (recent.Count == 0)
            {
                _appHost.Visibility = Visibility.Collapsed;
                return;
            }
            var row = recent[0];
            var letter = System.IO.Path.GetExtension(row.Name).TrimStart('.').ToUpperInvariant();
            _appHost.Visibility = Visibility.Visible;
            _appHost.Children.Clear();
            _appHost.Children.Add(new Border
            {
                Width = 17,
                Height = 17,
                CornerRadius = new CornerRadius(8.5),
                Background = Fil.Br("Lb.Accent"),
                Child = new TextBlock
                {
                    Text = letter.Length > 0 ? letter[..1] : "F",
                    FontSize = 7.6,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
            _docGrid.Children.Clear();
            _docGrid.Children.Add(Fil.Doc(13.6, Fil.Br("Lb.Text"), Fil.Ovl(0.28)));
        }
        catch { }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _tick++;
            if (_tick % 10 != 0) return;
            Refresh();
        }
        catch { }
    }

    public override FrameworkElement CreateCard() => new RecentFilesCard();
}
