using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Wi-Fi power and network name with a toggle in the card.</summary>
public sealed class WifiWidget : MacWidget
{
    private readonly TextBlock _glyph;
    private readonly TextBlock _name;

    public override string Id => "wifi";
    public override string Category => "system";
    public override string DisplayName => "Wi-Fi";
    public override double Aspect => 2.15;

    public WifiWidget()
    {
        _glyph = MacUi.Text("◌", 13, Res("Lb.Text3"));
        _name = MacUi.Text("Wi-Fi", 10.5, Res("Lb.Text"), FontWeight.Medium);
        _name.MaxWidth = 110;
        Content = new Border { Child = MacUi.Row(6, _glyph, _name), Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var wifi = MacWifiService.I;
        if (!wifi.Known)
        {
            _glyph.Text = "◌";
            _glyph.Foreground = Res("Lb.Text3");
            _name.Text = "Wi-Fi";
            return;
        }

        _glyph.Text = wifi.Powered ? "◉" : "○";
        _glyph.Foreground = wifi.Powered ? MacUi.FromHex("#30D158") : Res("Lb.Text3");
        _name.Text = !wifi.Powered ? "Wi-Fi off" : wifi.Network.Length > 0 ? wifi.Network : "No network";
        _name.Foreground = wifi.Powered ? Res("Lb.Text") : Res("Lb.Text3");
    }

    public override Control CreateCard()
    {
        var wifi = MacWifiService.I;
        var root = new StackPanel { Spacing = 10, Width = 250 };
        root.Children.Add(MacUi.Text("Wi-Fi", 14, Res("Lb.Text"), FontWeight.SemiBold));

        var state = MacUi.Text(Describe(wifi), 11, Res("Lb.Text3"));
        var toggle = MacUi.Flat(wifi.Powered ? "Turn off" : "Turn on", () =>
        {
            wifi.Toggle();
            state.Text = Describe(wifi);
            Update();
        });
        var refresh = MacUi.Flat("Refresh", () =>
        {
            wifi.Poll();
            state.Text = Describe(wifi);
            Update();
        });

        root.Children.Add(state);
        root.Children.Add(MacUi.Row(8, toggle, refresh));
        root.Children.Add(MacUi.Text("Controls the wireless interface only; Ethernet is untouched.", 9.5, Res("Lb.Text3")));

        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = Res("Lb.Panel"),
            BorderBrush = Res("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }

    private static string Describe(MacWifiService wifi)
    {
        if (!wifi.Known) return "Wi-Fi interface not detected";
        if (!wifi.Powered) return "Wi-Fi is off";
        return wifi.Network.Length > 0 ? "Connected to " + wifi.Network : "Wi-Fi is on, not joined to a network";
    }
}
