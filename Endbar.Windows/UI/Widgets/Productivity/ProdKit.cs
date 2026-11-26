using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Tiny helpers shared by the productivity tiles and their cards.</summary>
internal static class ProdKit
{
    public static Brush B(string key) => Theme.Brush(key);
    public static Color C(string key) => Theme.ColorOf(key);
    public static Brush White(double a) => Ui.A(Colors.White, a);

    // ------------------------------------------------------------------- glyphs
    public const string PlayData = "M0 0 L9 5 L0 10 Z";
    public const string PauseData = "M0 0 H3.1 V10 H0 Z M6.3 0 H9.4 V10 H6.3 Z";
    public const string SkipData = "M0 0 L7.2 5 L0 10 Z M8 0 H9.8 V10 H8 Z";
    public const string ResetData = "M5 0 A5 5 0 1 0 10 5 H8.4 A3.4 3.4 0 1 1 5 1.6 V3.4 L7.6 0.9 Z";
    public const string PencilData = "M0 11.4 L3.4 10.4 L11.8 2 L9.8 0 L1.4 8.4 Z";
    public const string CheckData = "M1 5.4 L3.8 8.2 L9.4 1.6 L8.2 0.4 L3.8 5.8 L2.2 4.2 Z";
    public const string PlusData = "M4.4 0 H6 V4.4 H10.4 V6 H6 V10.4 H4.4 V6 H0 V4.4 H4.4 Z";

    public static FrameworkElement Shape(string data, double w, double h, Brush fill) => new Path
    {
        Data = Geometry.Parse(data),
        Fill = fill,
        Width = w,
        Height = h,
        Stretch = Stretch.Uniform,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };

    public static FrameworkElement Play(double size, Brush fill) => Shape(PlayData, size, size, fill);
    public static FrameworkElement Pause(double size, Brush fill) => Shape(PauseData, size, size * 0.92, fill);
    public static FrameworkElement Skip(double size, Brush fill) => Shape(SkipData, size, size, fill);

    /// <summary>Round button with a centred glyph (play / pause / skip).</summary>
    public static Border RoundButton(double diameter, Brush fill, FrameworkElement glyph, Brush? border = null, double borderThickness = 0)
    {
        var g = new Grid();
        g.Children.Add(glyph);
        return new Border
        {
            Width = diameter,
            Height = diameter,
            CornerRadius = new CornerRadius(diameter / 2),
            Background = fill,
            BorderBrush = border,
            BorderThickness = new Thickness(borderThickness),
            Child = g,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true
        };
    }

    public static Ellipse Dot(double d, Brush fill) => new() { Width = d, Height = d, Fill = fill };

    /// <summary>Small sun glyph with rays (the font's ☀ renders as a plain ring).</summary>
    public static FrameworkElement Sun(double size, Color color)
    {
        var brush = new SolidColorBrush(color);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                double x1 = 10 + Math.Cos(a) * 6.4, y1 = 10 + Math.Sin(a) * 6.4;
                double x2 = 10 + Math.Cos(a) * 9.4, y2 = 10 + Math.Sin(a) * 9.4;
                ctx.BeginFigure(new Point(x1, y1), false, false);
                ctx.LineTo(new Point(x2, y2), true, false);
            }
        }
        geo.Freeze();
        var g = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(new System.Windows.Shapes.Path
        {
            Data = geo,
            Stroke = brush,
            StrokeThickness = 1.7,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Stretch = Stretch.Uniform,
            Width = size,
            Height = size
        });
        g.Children.Add(new System.Windows.Shapes.Ellipse
        {
            Width = size * 0.52,
            Height = size * 0.52,
            Fill = brush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        return g;
    }

    /// <summary>Round icon button whose glyph / fill can be swapped on every tick.</summary>
    public sealed class IconButton : Border
    {
        private readonly Grid _host = new();
        public IconButton(double diameter, Brush fill, FrameworkElement glyph, Brush? border = null, double borderThickness = 0)
        {
            Width = diameter;
            Height = diameter;
            CornerRadius = new CornerRadius(diameter / 2);
            Background = fill;
            BorderBrush = border;
            BorderThickness = new Thickness(borderThickness);
            Child = _host;
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            SnapsToDevicePixels = true;
            Glyph(glyph);
        }

        public void Glyph(FrameworkElement glyph)
        {
            _host.Children.Clear();
            _host.Children.Add(glyph);
        }
    }

    /// <summary>Click handler that also stops the click bubbling up to the dock tile.</summary>
    public static void Tap(FrameworkElement el, Action act, bool hover = true)
    {
        el.Cursor = Cursors.Hand;
        el.MouseLeftButtonUp += (_, e) => { e.Handled = true; try { act(); } catch { } };
        if (hover)
        {
            el.MouseEnter += (_, _) => el.Opacity = 0.8;
            el.MouseLeave += (_, _) => el.Opacity = 1;
        }
    }

    public static void StopBubble(FrameworkElement el) =>
        el.MouseLeftButtonUp += (_, e) => e.Handled = true;

    // ---------------------------------------------------------------- text bits
    public static TextBlock T(string text, double size, Brush? brush = null, FontWeight? weight = null,
        TextAlignment align = TextAlignment.Left) => new()
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? B("Lb.Text"),
            FontWeight = weight ?? FontWeights.Normal,
            TextAlignment = align,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true
        };

    public static TextBlock Num(string text, double size, Brush? brush = null) =>
        T(text, size, brush, FontWeights.SemiBold);

    public static TextBlock Label(string text, double size = 6.4, double alpha = 1) =>
        T(text, size, alpha >= 1 ? B("Lb.Text2") : White(alpha), FontWeights.Medium);

    // -------------------------------------------------------------- card helpers
    /// <summary>The root of a card: 14 px padding, no background (the host paints it).</summary>
    public static Border CardRoot(UIElement child, double width) => new()
    {
        Width = width,
        Padding = new Thickness(14),
        Child = child,
        UseLayoutRounding = true
    };

    public static TextBlock CardTitle(string text) => T(text, 15, B("Lb.Text"), FontWeights.SemiBold);

    public static TextBlock SectionLabel(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontSize = 9.5,
        FontWeight = FontWeights.SemiBold,
        Foreground = B("Lb.Text3"),
        Margin = new Thickness(0, 0, 0, 6),
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Border Line() => new() { Height = 1, Background = B("Lb.Line"), Margin = new Thickness(0, 10, 0, 10) };

    /// <summary>Small rounded segmented control (Day / Week, tabs…).</summary>
    public sealed class Segmented : Border
    {
        private readonly string[] _items;
        private readonly TextBlock[] _labels;
        private readonly Border[] _hosts;
        private int _selected;
        public event Action<int>? Selected;

        public Segmented(string[] items, int selected = 0, double height = 26)
        {
            _items = items;
            _selected = selected;
            CornerRadius = new CornerRadius(8);
            Background = White(0.06);
            Padding = new Thickness(2);
            Height = height;
            HorizontalAlignment = HorizontalAlignment.Left;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            _labels = new TextBlock[items.Length];
            _hosts = new Border[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                int idx = i;
                var tb = T(items[i], 11.5, B("Lb.Text2"), FontWeights.Medium, TextAlignment.Center);
                tb.HorizontalAlignment = HorizontalAlignment.Center;
                tb.VerticalAlignment = VerticalAlignment.Center;
                var host = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(11, 0, 11, 0),
                    Child = tb,
                    Cursor = Cursors.Hand
                };
                host.MouseLeftButtonUp += (_, e) => { e.Handled = true; Select(idx); };
                _labels[i] = tb;
                _hosts[i] = host;
                row.Children.Add(host);
            }
            Child = row;
            Paint();
        }

        public int SelectedIndex => _selected;

        public void Select(int index)
        {
            if (index < 0 || index >= _items.Length) return;
            _selected = index;
            Paint();
            try { Selected?.Invoke(index); } catch { }
        }

        private void Paint()
        {
            for (int i = 0; i < _hosts.Length; i++)
            {
                bool on = i == _selected;
                _hosts[i].Background = on ? White(0.14) : Brushes.Transparent;
                _labels[i].Foreground = on ? B("Lb.Text") : B("Lb.Text2");
                _labels[i].FontWeight = on ? FontWeights.SemiBold : FontWeights.Medium;
            }
        }
    }

    /// <summary>A small pill button (used in cards).</summary>
    public static Border PillButton(string text, Action act, bool accent = false)
    {
        var tb = T(text, 11.5, accent ? Brushes.White : B("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        tb.HorizontalAlignment = HorizontalAlignment.Center;
        var b = new Border
        {
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(10, 5, 10, 5),
            Background = accent ? B("Lb.Accent") : White(0.09),
            Child = tb,
            VerticalAlignment = VerticalAlignment.Center
        };
        Tap(b, act, hover: true);
        return b;
    }

    /// <summary>Row in a card list: leading icon square, title, optional right value.</summary>
    public static Grid ListRow(FrameworkElement lead, string title, string sub, string right, string? rightSub = null,
        double height = 34, Color? dot = null)
    {
        var g = new Grid { Height = height };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (right.Length > 0 || rightSub != null)
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leadHost = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        leadHost.Children.Add(lead);
        Grid.SetColumn(leadHost, 0);
        g.Children.Add(leadHost);

        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        if (dot is { } dc)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var d = Dot(6, new SolidColorBrush(dc));
            d.Margin = new Thickness(0, 0, 6, 0);
            row.Children.Add(d);
            row.Children.Add(T(title, 12.5, B("Lb.Text"), FontWeights.Medium));
            mid.Children.Add(row);
        }
        else mid.Children.Add(T(title, 12.5, B("Lb.Text"), FontWeights.Medium));
        if (!string.IsNullOrEmpty(sub))
        {
            var s = T(sub, 10.5, B("Lb.Text3"));
            s.Margin = new Thickness(0, 1, 0, 0);
            mid.Children.Add(s);
        }
        Grid.SetColumn(mid, 1);
        g.Children.Add(mid);

        if (right.Length > 0 || rightSub != null)
        {
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            var r = T(right, 12, B("Lb.Text2"), FontWeights.Medium, TextAlignment.Right);
            r.HorizontalAlignment = HorizontalAlignment.Right;
            col.Children.Add(r);
            if (rightSub != null)
            {
                var r2 = T(rightSub, 10, B("Lb.Text3"), null, TextAlignment.Right);
                r2.HorizontalAlignment = HorizontalAlignment.Right;
                r2.Margin = new Thickness(0, 1, 0, 0);
                col.Children.Add(r2);
            }
            Grid.SetColumn(col, 2);
            g.Children.Add(col);
        }
        return g;
    }

    /// <summary>Rounded colour square used as an app icon placeholder.</summary>
    public static Border AppIcon(Color color, string glyph, double size = 22)
    {
        var host = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.28),
            Background = new SolidColorBrush(color),
            Child = T(glyph, size * 0.5, Brushes.White, FontWeights.Bold, TextAlignment.Center)
        };
        ((TextBlock)host.Child).HorizontalAlignment = HorizontalAlignment.Center;
        ((TextBlock)host.Child).VerticalAlignment = VerticalAlignment.Center;
        return host;
    }

    /// <summary>Pulls AppRuntime ticks for a card while it is open; detaches itself on unload.</summary>
    public static void OnCardTick(FrameworkElement card, Action<AppRuntime> update)
    {
        void Handler() { try { update(AppRuntime.I); } catch { } }
        card.Loaded += (_, _) => AppRuntime.I.Tick += Handler;
        card.Unloaded += (_, _) => AppRuntime.I.Tick -= Handler;
        card.Loaded += (_, _) => Handler();
    }

    /// <summary>Rubik-ish accent palette used for app / calendar icons.</summary>
    public static readonly Color[] Accents =
    {
        Color.FromRgb(0xFF, 0x6B, 0x35), Color.FromRgb(0x0A, 0x84, 0xFF), Color.FromRgb(0x30, 0xD1, 0x58),
        Color.FromRgb(0xFF, 0xD6, 0x0A), Color.FromRgb(0xBF, 0x5A, 0xF2), Color.FromRgb(0x64, 0xD2, 0xFF),
        Color.FromRgb(0xFF, 0x37, 0x5F), Color.FromRgb(0x5E, 0x5C, 0xE6)
    };

    public static Color ColorFor(string key)
    {
        int h = 0;
        foreach (var ch in key) h = unchecked(h * 31 + ch);
        return Accents[Math.Abs(h) % Accents.Length];
    }

    /// <summary>"Label  [-] value [+]" row used by the pomodoro / timer cards.</summary>
    public sealed class Stepper : Grid
    {
        private readonly int _min, _max, _step;
        private readonly TextBlock _value;
        private int _v;
        public event Action<int>? ValueChanged;

        public int Value => _v;

        public Stepper(string label, int value, int min, int max, int step = 1, string suffix = "")
        {
            _min = min; _max = max; _step = step; _v = Math.Clamp(value, min, max);
            Height = 30;
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = T(label, 12, B("Lb.Text2"));
            name.VerticalAlignment = VerticalAlignment.Center;
            Children.Add(name);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(StepButton("−", () => Nudge(-_step)));
            var valHost = new Border
            {
                MinWidth = 44,
                Height = 26,
                CornerRadius = new CornerRadius(6),
                Background = White(0.05),
                Margin = new Thickness(5, 0, 5, 0),
                Child = _value = T(FmtValue(suffix), 12, B("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center)
            };
            _value.HorizontalAlignment = HorizontalAlignment.Center;
            right.Children.Add(valHost);
            right.Children.Add(StepButton("+", () => Nudge(_step)));
            Grid.SetColumn(right, 1);
            Children.Add(right);
        }

        private string FmtValue(string suffix)
        {
            _suffix = suffix;
            return suffix.Length > 0 ? _v + " " + suffix : _v.ToString();
        }

        private string _suffix = "";

        private Border StepButton(string glyph, Action act)
        {
            var b = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(6),
                Background = White(0.09),
                Child = T(glyph, 13, B("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center)
            };
            ((TextBlock)b.Child).HorizontalAlignment = HorizontalAlignment.Center;
            Tap(b, act);
            return b;
        }

        private void Nudge(int delta)
        {
            _v = Math.Clamp(_v + delta, _min, _max);
            _value.Text = _suffix.Length > 0 ? _v + " " + _suffix : _v.ToString();
            try { ValueChanged?.Invoke(_v); } catch { }
        }

        public void Set(int v)
        {
            _v = Math.Clamp(v, _min, _max);
            _value.Text = _suffix.Length > 0 ? _v + " " + _suffix : _v.ToString();
        }
    }
}
