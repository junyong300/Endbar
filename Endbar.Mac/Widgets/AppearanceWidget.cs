using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Light/dark appearance toggle.</summary>
public sealed class AppearanceWidget : MacWidget
{
    private readonly TextBlock _glyph;
    private readonly TextBlock _value;

    public override string Id => "appearance";
    public override string Category => "system";
    public override string DisplayName => "Appearance";
    public override double Aspect => 1.65;

    public AppearanceWidget()
    {
        _glyph = MacUi.Text("☀", 14, Res("Eb.Text"));
        _value = MacUi.Text("--", 11, Res("Eb.Text2"));
        Content = new Border { Child = MacUi.Row(6, _glyph, _value), Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var appearance = MacAppearanceService.I;
        if (!appearance.Known)
        {
            _glyph.Text = "◐";
            _value.Text = appearance.Status.Length > 0 ? "no access" : "--";
            _value.Foreground = Res("Eb.Text3");
            return;
        }
        _glyph.Text = appearance.IsDark ? "☾" : "☀";
        _value.Text = appearance.IsDark ? "Dark" : "Light";
        _value.Foreground = Res("Eb.Text2");
    }

    private static string StatusText()
    {
        var appearance = MacAppearanceService.I;
        if (appearance.Known) return appearance.IsDark ? "Dark mode is on" : "Light mode is on";
        return appearance.Status.Length > 0 ? appearance.Status : "Appearance unknown until macOS grants access.";
    }

    public override Control CreateCard()
    {
        var appearance = MacAppearanceService.I;
        var root = new StackPanel { Spacing = 10, Width = 250 };
        root.Children.Add(MacUi.Text("Appearance", 14, Res("Eb.Text"), FontWeight.SemiBold));

        var status = MacUi.Text(StatusText(), 11, Res("Eb.Text3"));

        var toggle = MacUi.Flat("Toggle", () =>
        {
            if (appearance.Toggle())
            {
                status.Text = appearance.IsDark ? "Dark mode is on" : "Light mode is on";
                Update();
            }
            else
            {
                status.Text = appearance.Status.Length > 0 ? appearance.Status : "Could not change the appearance";
            }
        });

        var refresh = MacUi.Flat("Refresh", () =>
        {
            appearance.Poll();
            status.Text = StatusText();
            Update();
        });

        root.Children.Add(status);
        root.Children.Add(MacUi.Row(8, toggle, refresh));
        root.Children.Add(MacUi.Text("Uses System Events; macOS asks for permission once.", 9.5, Res("Eb.Text3")));

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Eb.Panel"),
            BorderBrush = Res("Eb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}

