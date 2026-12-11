using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Windows;

/// <summary>
/// Shared look helpers for the floating panels (widget picker + settings).
/// Everything binds through the semantic Theme resources, so a style change retints the
/// panels as soon as they are rebuilt.
/// </summary>
internal static class Eb
{
    public const double FontSize = 13;
    public const string Txt = "Eb.Text";
    public const string Txt2 = "Eb.Text2";
    public const string Txt3 = "Eb.Text3";
    public const string LineKey = "Eb.Line";
    public const string CardKey = "Eb.Card";
    public const string HoverKey = "Eb.Hover";
    public const string TrackKey = "Eb.Track";
    public const string AccentKey = "Eb.Accent";

    public static Brush B(string key) => Theme.Brush(key);
    public static Color C(string key) => Theme.ColorOf(key);
    public static Brush AccentBrush => Theme.Brush(AccentKey);
    public static Color AccentColor => Theme.Accent;
    public static bool Light => Theme.IsLight(SettingsStore.Current.Style);
    public static Brush Alpha(Color c, double a) => Ui.A(c, a);
    public static Brush Hex(string hex, double a = 1) => Ui.FromHex(hex, a);
    public static Color HexColor(string hex) => Theme.ParseColor(hex, Color.FromRgb(0x0A, 0x84, 0xFF));

    // ---------------------------------------------------------------- text

    public static TextBlock Text(string text, double size = FontSize, string key = Txt,
        FontWeight? weight = null, TextAlignment align = TextAlignment.Left)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight ?? FontWeights.Normal,
            TextAlignment = align,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, key);
        return t;
    }

    public static TextBlock Caption(string text, double size = 11.5, string key = Txt2)
    {
        var t = Text(text, size, key);
        t.TextWrapping = TextWrapping.Wrap;
        t.LineHeight = Math.Round(size * 1.4, 1);
        t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        t.VerticalAlignment = VerticalAlignment.Top;
        return t;
    }

    public static void Fore(TextBlock t, string key) => t.SetResourceReference(TextBlock.ForegroundProperty, key);
    public static void Bg(Border b, string key) => b.SetResourceReference(Border.BackgroundProperty, key);
    public static void Stroke(Border b, string key) => b.SetResourceReference(Border.BorderBrushProperty, key);

    // ---------------------------------------------------------------- layout

    public static StackPanel V(double gap = 0, params UIElement[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Vertical };
        foreach (var c in children)
        {
            if (c is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 0, gap);
            sp.Children.Add(c);
        }
        if (sp.Children.Count > 0 && sp.Children[^1] is FrameworkElement last) last.Margin = new Thickness(0);
        return sp;
    }

    public static StackPanel H(double gap = 0, params UIElement[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in children)
        {
            if (c is FrameworkElement fe) fe.Margin = new Thickness(0, 0, gap, 0);
            sp.Children.Add(c);
        }
        if (sp.Children.Count > 0 && sp.Children[^1] is FrameworkElement last) last.Margin = new Thickness(0);
        return sp;
    }

    public static Grid Fill(UIElement child)
    {
        var g = new Grid();
        g.Children.Add(child);
        return g;
    }

    /// <summary>Rounded card that hosts a group of rows.</summary>
    public static Border Card(UIElement child, double radius = 10, Thickness? padding = null)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(radius),
            Child = child,
            BorderThickness = new Thickness(0)
        };
        if (padding.HasValue) b.Padding = padding.Value;
        Bg(b, CardKey);
        return b;
    }

    public static Border Separator(double leftInset = 12)
    {
        var b = new Border { Height = 1, Margin = new Thickness(leftInset, 0, 0, 0), Background = B(LineKey) };
        return b;
    }

    public static Border Pill(string text, double size = 11, string key = Txt2)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(6, 1, 6, 1),
            Child = Text(text, size, key)
        };
        Bg(b, HoverKey);
        return b;
    }

    /// <summary>Soft rounded hover square used for the little icon buttons.</summary>
    public static Border IconButton(FrameworkElement icon, Action click, double size = 24)
    {
        var b = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Child = new Grid { Children = { Centered(icon) } }
        };
        b.MouseEnter += (_, _) => b.SetResourceReference(Border.BackgroundProperty, HoverKey);
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        b.MouseLeftButtonDown += (_, e) => e.Handled = true;
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; click(); };
        return b;
    }

    public static Border CloseButton(Action close, double size = 26)
    {
        var b = IconButton(EbIcons.Mini("close", Theme.Brush(Txt2), 11), close, size);
        b.MouseEnter += (_, _) => b.SetResourceReference(Border.BackgroundProperty, TrackKey);
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        return b;
    }

    public static UIElement Centered(UIElement child)
    {
        if (child is FrameworkElement fe)
        {
            fe.HorizontalAlignment = HorizontalAlignment.Center;
            fe.VerticalAlignment = VerticalAlignment.Center;
        }
        return child;
    }

    /// <summary>Primary (accent) button.</summary>
    public static Border AccentButton(string text, Action click)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(13, 5, 13, 5),
            Background = AccentBrush,
            Cursor = Cursors.Hand,
            Child = Text(text, 12.5, Txt, FontWeights.SemiBold)
        };
        ((TextBlock)b.Child).Foreground = Brushes.White;
        b.MouseEnter += (_, _) => b.Opacity = 0.88;
        b.MouseLeave += (_, _) => b.Opacity = 1;
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; click(); };
        return b;
    }

    /// <summary>Secondary (card) button.</summary>
    public static Border Button(string text, Action click)
    {
        var t = Text(text, 12.5, Txt, FontWeights.Medium);
        var b = new Border
        {
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(12, 5, 12, 5),
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Child = t
        };
        Bg(b, CardKey);
        Stroke(b, LineKey);
        b.MouseEnter += (_, _) => b.SetResourceReference(Border.BackgroundProperty, HoverKey);
        b.MouseLeave += (_, _) => b.SetResourceReference(Border.BackgroundProperty, CardKey);
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; click(); };
        return b;
    }

    public static TextBlock Link(string text, Action click, double size = 12.5)
    {
        var t = Text(text, size, AccentKey);
        t.Cursor = Cursors.Hand;
        t.MouseLeftButtonUp += (_, e) => { e.Handled = true; click(); };
        t.MouseEnter += (_, _) => t.TextDecorations = TextDecorations.Underline;
        t.MouseLeave += (_, _) => t.TextDecorations = null;
        return t;
    }

    // ---------------------------------------------------------------- pages

    public static StackPanel PageHeader(string title, string subtitle)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        sp.Children.Add(Text(title, 20, Txt, FontWeights.SemiBold));
        if (!string.IsNullOrEmpty(subtitle))
        {
            var c = Caption(subtitle, 12, Txt2);
            c.Margin = new Thickness(0, 3, 0, 0);
            sp.Children.Add(c);
        }
        return sp;
    }

    public static StackPanel Section(string title, params UIElement[] blocks)
    {
        var sp = new StackPanel();
        var head = Text(title, 11.5, Txt2, FontWeights.SemiBold);
        head.Margin = new Thickness(12, 0, 12, 6);
        sp.Children.Add(head);
        foreach (var b in blocks)
        {
            if (b is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 0, 14);
            sp.Children.Add(b);
        }
        return sp;
    }

    public static Grid Row(string label, UIElement? control, string? note = null, double minHeight = 40)
    {
        var g = new Grid { MinHeight = minHeight };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 6, 8, 6) };
        left.Children.Add(Text(label, 13, Txt));
        if (note != null)
        {
            var n = Caption(note, 11.5, Txt2);
            n.Margin = new Thickness(0, 2, 0, 0);
            left.Children.Add(n);
        }
        g.Children.Add(left);

        if (control != null)
        {
            if (control is FrameworkElement fe)
            {
                fe.VerticalAlignment = VerticalAlignment.Center;
                fe.Margin = new Thickness(0, 6, 12, 6);
                Grid.SetColumn(fe, 1);
            }
            g.Children.Add(control);
        }
        return g;
    }

    /// <summary>Apple-style grouped list: one rounded card, hairline separators.</summary>
    public static Border Group(params UIElement[] rows)
    {
        var sp = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            sp.Children.Add(rows[i]);
            if (i < rows.Length - 1) sp.Children.Add(Separator());
        }
        return Card(sp, 10);
    }

    public static Border Group(IEnumerable<UIElement> rows) => Group(rows.ToArray());

    // ---------------------------------------------------------------- misc

    public static void Clip(FrameworkElement el, double radius)
    {
        el.SizeChanged += (_, e) =>
        {
            if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
                el.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), radius, radius);
        };
    }
}

/// <summary>iOS-style switch drawn from primitives (green when on).</summary>
internal sealed class EbToggle : Grid
{
    private readonly Border _track;
    private readonly Ellipse _thumb;
    private readonly TranslateTransform _move = new(0, 0);
    private readonly double _w;
    private readonly double _h;
    private bool _on;

    public event Action<bool>? Changed;

    public EbToggle(double width = 38, double height = 21)
    {
        _w = width;
        _h = height;
        Width = width;
        Height = height;
        Cursor = Cursors.Hand;
        Background = Brushes.Transparent;
        Focusable = false;

        _track = new Border { Width = width, Height = height, CornerRadius = new CornerRadius(height / 2) };
        _thumb = new Ellipse
        {
            Width = height - 5,
            Height = height - 5,
            Fill = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(2.5),
            RenderTransform = _move
        };
        _thumb.Effect = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Opacity = 0.28, Color = Colors.Black };
        Children.Add(_track);
        Children.Add(_thumb);

        MouseLeftButtonDown += (_, e) => { e.Handled = true; };
        MouseLeftButtonUp += (_, e) => { e.Handled = true; Flip(); };
        ApplyState(false);
    }

    public bool IsOn => _on;

    public void Set(bool on, bool notify = false)
    {
        bool changed = on != _on;
        ApplyState(on);
        if (notify && changed) Changed?.Invoke(_on);
    }

    private void Flip()
    {
        ApplyState(!_on);
        Changed?.Invoke(_on);
    }

    private void ApplyState(bool on)
    {
        _on = on;
        _track.Background = on ? B("Eb.Green") : B("Eb.Track");
        double target = on ? _w - _h : 0;
        var anim = new DoubleAnimation(target, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        _move.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    private static Brush B(string key) => Theme.Brush(key);
}

/// <summary>Custom iOS-like slider (no default WPF chrome).</summary>
internal sealed class EbSlider : Grid
{
    private readonly Border _fill;
    private readonly Ellipse _thumb;
    private readonly double _min;
    private readonly double _max;
    private double _value;
    private bool _drag;

    public double Step { get; set; } = 1;
    public event Action<double>? Changed;

    public EbSlider(double min, double max, double value, double width = 210)
    {
        _min = min;
        _max = max;
        Width = width;
        Height = 22;
        Background = Brushes.Transparent;
        Focusable = false;
        Cursor = Cursors.Hand;

        var track = new Border { Height = 4, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center };
        Eb.Bg(track, "Eb.Track");

        _fill = new Border
        {
            Height = 4,
            CornerRadius = new CornerRadius(2),
            Background = Eb.AccentBrush,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        _thumb = new Ellipse
        {
            Width = 16,
            Height = 16,
            Fill = Brushes.White,
            Stroke = Eb.Alpha(Colors.Black, 0.10),
            StrokeThickness = 0.6,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        _thumb.Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.35, Color = Colors.Black };

        Children.Add(track);
        Children.Add(_fill);
        Children.Add(_thumb);

        _value = Math.Clamp(value, min, max);
        SizeChanged += (_, _) => UpdateVisual();
        MouseLeftButtonDown += (_, e) => { _drag = true; CaptureMouse(); SetFromX(e.GetPosition(this).X); e.Handled = true; };
        MouseMove += (_, e) => { if (_drag) SetFromX(e.GetPosition(this).X); };
        MouseLeftButtonUp += (_, e) => { if (_drag) { _drag = false; ReleaseMouseCapture(); e.Handled = true; } };
        LostMouseCapture += (_, _) => _drag = false;
        MouseWheel += (_, e) => { if (!_drag) { SetValue(_value + Math.Sign(e.Delta) * Step); e.Handled = true; } };
        UpdateVisual();
    }

    public double Value => _value;

    private void SetFromX(double x)
    {
        double usable = Math.Max(1, ActualWidth - 16);
        double t = Math.Clamp((x - 8) / usable, 0, 1);
        SetValue(_min + t * (_max - _min));
    }

    private void SetValue(double v)
    {
        v = Math.Round(Math.Clamp(v, _min, _max) / Step) * Step;
        if (Math.Abs(v - _value) < 1e-9) return;
        _value = v;
        UpdateVisual();
        Changed?.Invoke(v);
    }

    private void UpdateVisual()
    {
        if (ActualWidth <= 0) return;
        double t = (_value - _min) / Math.Max(1e-9, _max - _min);
        double pos = 8 + t * (ActualWidth - 16);
        _fill.Width = Math.Max(0, pos);
        _thumb.Margin = new Thickness(pos - 8, 0, 0, 0);
    }
}

/// <summary>Segmented control (S/M/L, bottom/top, 12/24h …).</summary>
internal sealed class EbSegmented : Border
{
    private readonly List<Border> _segs = new();
    private readonly List<TextBlock> _labels = new();
    private readonly List<Brush> _normal = new();
    private int _index;

    public event Action<int>? Changed;

    public EbSegmented(IReadOnlyList<string> options, int selected, double fontSize = 12)
    {
        CornerRadius = new CornerRadius(8);
        Padding = new Thickness(2);
        Background = Eb.B(Eb.TrackKey);
        BorderThickness = new Thickness(0);
        VerticalAlignment = VerticalAlignment.Center;

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        Child = row;

        _index = Math.Clamp(selected, 0, Math.Max(0, options.Count - 1));
        for (int i = 0; i < options.Count; i++)
        {
            int idx = i;
            bool sel = i == _index;
            var label = Eb.Text(options[i], fontSize, sel ? Eb.Txt : Eb.Txt2,
                sel ? FontWeights.SemiBold : FontWeights.Normal, TextAlignment.Center);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var seg = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(11, 3, 11, 3),
                Child = label,
                Cursor = Cursors.Hand,
                Background = sel ? Eb.B("Eb.CardSolid") : Brushes.Transparent
            };
            seg.MouseEnter += (_, _) => { if (idx != _index) seg.SetResourceReference(Border.BackgroundProperty, Eb.HoverKey); };
            seg.MouseLeave += (_, _) => { if (idx != _index) seg.Background = Brushes.Transparent; };
            seg.MouseLeftButtonUp += (_, e) => { e.Handled = true; Select(idx, true); };
            row.Children.Add(seg);
            _segs.Add(seg);
            _labels.Add(label);
        }
    }

    public int SelectedIndex => _index;

    public void Select(int i, bool notify)
    {
        if (i < 0 || i >= _segs.Count) return;
        _index = i;
        for (int j = 0; j < _segs.Count; j++)
        {
            bool sel = j == i;
            _segs[j].Background = sel ? Eb.B("Eb.CardSolid") : Brushes.Transparent;
            _labels[j].Foreground = sel ? Eb.B(Eb.Txt) : Eb.B(Eb.Txt2);
            _labels[j].FontWeight = sel ? FontWeights.SemiBold : FontWeights.Normal;
        }
        if (notify) Changed?.Invoke(i);
    }
}

/// <summary>Rounded text field with a placeholder, no default WPF chrome.</summary>
internal sealed class EbTextField : Border
{
    private readonly TextBox _box;
    private readonly TextBlock _placeholder;

    public event Action<string>? Changed;
    public event Action? Committed;

    public EbTextField(string text, string placeholder, double width = double.NaN, bool mono = false, double height = 30)
    {
        Height = height;
        Width = width;
        CornerRadius = new CornerRadius(7);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(8, 0, 8, 0);
        Eb.Bg(this, Eb.CardKey);
        Eb.Stroke(this, Eb.LineKey);

        _box = new TextBox
        {
            Text = text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            FontSize = 12.5,
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            FocusVisualStyle = null,
            TextWrapping = TextWrapping.NoWrap,
            AcceptsReturn = false,
            FontFamily = mono
                ? new FontFamily("Cascadia Mono, Consolas, Segoe UI")
                : new FontFamily("Segoe UI Variable Text, Segoe UI")
        };
        _box.SetResourceReference(TextBox.ForegroundProperty, Eb.Txt);
        _box.SetResourceReference(TextBoxBase.CaretBrushProperty, Eb.AccentKey);

        _placeholder = Eb.Text(placeholder, 12.5, Eb.Txt3);
        _placeholder.VerticalAlignment = VerticalAlignment.Center;
        _placeholder.Margin = new Thickness(1, 0, 0, 0);
        _placeholder.IsHitTestVisible = false;
        _placeholder.Visibility = string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;

        var g = new Grid();
        g.Children.Add(_box);
        g.Children.Add(_placeholder);
        Child = g;

        _box.TextChanged += (_, _) =>
        {
            _placeholder.Visibility = string.IsNullOrEmpty(_box.Text) ? Visibility.Visible : Visibility.Collapsed;
            Changed?.Invoke(_box.Text);
        };
        _box.GotFocus += (_, _) => BorderBrush = Eb.AccentBrush;
        _box.LostFocus += (_, _) => { Eb.Stroke(this, Eb.LineKey); Committed?.Invoke(); };
    }

    public string Text
    {
        get => _box.Text;
        set => _box.Text = value;
    }

    public TextBox Box => _box;
}
