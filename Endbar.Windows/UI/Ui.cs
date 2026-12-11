using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.Core.Native;
using Endbar.Core;

namespace Endbar.UI;

/// <summary>Tiny helpers so widget code stays compact.</summary>
public static class Ui
{
    public static TextBlock Text(string text, double size, Brush? brush = null, FontWeight? weight = null,
        double? lineHeight = null, TextAlignment align = TextAlignment.Left, double? maxWidth = null)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = brush ?? Theme.Brush("Eb.Text"),
            FontWeight = weight ?? FontWeights.Normal,
            TextAlignment = align,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (lineHeight.HasValue) tb.LineHeight = lineHeight.Value;
        if (maxWidth.HasValue) tb.MaxWidth = maxWidth.Value;
        return tb;
    }

    public static TextBlock Num(string text, double size, Brush? brush = null) =>
        Text(text, size, brush, FontWeights.SemiBold);

    public static Border Round(UIElement child, double radius, Brush? fill = null, Brush? border = null, double borderThickness = 0, Thickness? padding = null)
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

    public static Border Pill(UIElement child, Brush fill, double radius = 999, Thickness? padding = null) =>
        Round(child, radius, fill, null, 0, padding ?? new Thickness(5, 1.5, 5, 1.5));

    public static StackPanel Row(double gap = 0, params UIElement[] children)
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

    public static StackPanel Col(double gap = 0, params UIElement[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in children)
        {
            if (c is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 0, gap);
            sp.Children.Add(c);
        }
        if (sp.Children.Count > 0 && sp.Children[^1] is FrameworkElement last) last.Margin = new Thickness(0);
        return sp;
    }

    public static Grid Grid2(UIElement a, UIElement b, double gap = 0)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(a, 0);
        Grid.SetColumn(b, 1);
        if (a is FrameworkElement fa) fa.Margin = new Thickness(0, 0, gap, 0);
        g.Children.Add(a);
        g.Children.Add(b);
        return g;
    }

    public static System.Windows.Shapes.Rectangle Bar(double width, double height, Brush fill, double radius)
    {
        return new System.Windows.Shapes.Rectangle
        {
            Width = width,
            Height = height,
            Fill = fill,
            RadiusX = radius,
            RadiusY = radius
        };
    }

    public static Brush Accent(double alpha = 1) =>
        new SolidColorBrush(Theme.Accent) { Opacity = alpha };

    public static Brush FromHex(string hex, double alpha = 1)
    {
        var c = Theme.ParseColor(hex, Colors.Gray);
        return new SolidColorBrush(Color.FromArgb((byte)(255 * alpha), c.R, c.G, c.B));
    }

    public static Brush A(Color c, double alpha) =>
        new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(alpha * 255, 0, 255), c.R, c.G, c.B));

    /// <summary>Vertical gradient brush, top to bottom.</summary>
    public static Brush Grad(Color from, Color to) =>
        new LinearGradientBrush(from, to, 90);

    public static System.Windows.Shapes.Ellipse Dot(double size, Brush fill) =>
        new() { Width = size, Height = size, Fill = fill };

    public static FontFamily NumFont = new("Segoe UI Variable Display, Segoe UI Semibold, Segoe UI");
    public static FontFamily TxtFont = new("Segoe UI Variable Text, Segoe UI");

    public static void Shadow(UIElement el, double blur = 8, double depth = 1, double opacity = 0.35)
    {
        el.Effect = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = blur,
            ShadowDepth = depth,
            Opacity = opacity,
            Color = Colors.Black,
            Direction = 270
        };
    }
}



public static class AppCommands
{
    public static Action? PickerAction { get; set; }
    public static Action? SettingsAction { get; set; }
    public static Action? QuitAction { get; set; }
    public static Action? RefreshAction { get; set; }
    /// <summary>Rebuilds the dock item list after widgets/pins change.</summary>
    public static Action? RebuildDockAction { get; set; }
    /// <summary>Swaps the running shell between the island and the classic dock.</summary>
    public static Action? SwitchShellAction { get; set; }
    /// <summary>Opens the widget picker positioned next to the dock.</summary>
    public static Action? OpenSettingsSectionAction { get; set; }

    public static void RebuildDock() => RebuildDockAction?.Invoke();

    public static void OpenPicker() => PickerAction?.Invoke();
    public static void OpenSettings() => SettingsAction?.Invoke();
    public static void Quit() => QuitAction?.Invoke();

    public static void ToggleAutoHide()
    {
        var s = SettingsStore.Current;
        s.AutoHide = !s.AutoHide;
        SettingsStore.Save();
        RefreshAction?.Invoke();
    }

    public static void ToggleTaskbar()
    {
        var s = SettingsStore.Current;
        s.Taskbar = s.Taskbar == TaskbarMode.Off ? TaskbarMode.Hidden : TaskbarMode.Off;
        SettingsStore.Save();
        if (s.Taskbar == TaskbarMode.Off) Core.Native.Win32.ShowTaskbar();
        else Core.Native.Win32.HideTaskbar();
        RefreshAction?.Invoke();
    }

    public static void PinApp(StartApp app)
    {
        var s = SettingsStore.Current;
        if (s.Pinned.Any(p => string.Equals(p.Path, app.Path, StringComparison.OrdinalIgnoreCase))) return;
        s.Pinned.Add(new PinnedApp
        {
            Name = app.Name,
            Path = app.Path,
            Args = app.Args,
            Kind = app.Kind
        });
        SettingsStore.Save();
        RebuildDock();
    }

    public static void OpenStart()
    {
        try
        {
            INPUT[] inputs = new[]
            {
                new INPUT { type = 1, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = 0x5B } } },
                new INPUT { type = 1, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = 0x5B, dwFlags = 2 } } }
            };
            Win32.SendInput((uint)inputs.Length, inputs, System.Runtime.InteropServices.Marshal.SizeOf<INPUT>());
        }
        catch { }
    }
    }







