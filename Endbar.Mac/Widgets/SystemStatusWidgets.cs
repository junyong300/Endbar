using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>CPU load from host_statistics, with the 1-minute load average for context.</summary>
public sealed class CpuWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;

    public override string Id => "cpu";
    public override string Category => "system";
    public override string DisplayName => "CPU";
    public override double Aspect => 1.9;

    public CpuWidget()
    {
        _value = MacUi.Number("--%", 13, Res("Lb.Text"));
        _sub = MacUi.Text("CPU", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#30D158") };

        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_sub);
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    public override Control? CreateCompact()
    {
        var value = Compact.Value("--%", 11);
        var bar = Compact.Bar(0, MacUi.FromHex("#30D158"));
        var column = Compact.Column();
        column.Children.Add(value);
        column.Children.Add(bar);
        column.Children.Add(Compact.Caption("CPU"));
        return Live(Compact.Wrap(column), () =>
        {
            var sys = MacSystemService.I;
            value.Text = Math.Round(sys.CpuPercent) + "%";
            bar.Value = sys.CpuPercent;
        });
    }

    private void Update()
    {
        var sys = MacSystemService.I;
        var value = sys.CpuPercent;
        _value.Text = Math.Round(value) + "%";
        _meter.Value = value;
        _sub.Text = "CPU · load " + sys.Load1.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}

/// <summary>Memory pressure as used/total GB.</summary>
public sealed class RamWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;

    public override string Id => "ram";
    public override string Category => "system";
    public override string DisplayName => "Memory";
    public override double Aspect => 1.9;

    public RamWidget()
    {
        _value = MacUi.Number("--", 13, Res("Lb.Text"));
        _sub = MacUi.Text("RAM", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#BF5AF2") };

        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_sub);
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();
    public override Control? CreateCompact()
    {
        var value = Compact.Value("--", 10.5);
        var bar = Compact.Bar(0, MacUi.FromHex("#BF5AF2"));
        var column = Compact.Column();
        column.Children.Add(value);
        column.Children.Add(bar);
        column.Children.Add(Compact.Caption("RAM"));
        return Live(Compact.Wrap(column), () =>
        {
            var sys = MacSystemService.I;
            value.Text = sys.RamTotalGb <= 0 ? "--" : sys.RamUsedGb.ToString("0.0") + "G";
            bar.Value = sys.RamPercent;
        });
    }

    private void Update()
    {
        var sys = MacSystemService.I;
        if (sys.RamTotalGb <= 0)
        {
            _value.Text = "--";
            _sub.Text = "RAM";
            _meter.Value = 0;
            return;
        }
        _value.Text = sys.RamUsedGb.ToString("0.0") + " GB";
        _meter.Value = sys.RamPercent;
        _sub.Text = "RAM · of " + sys.RamTotalGb.ToString("0") + " GB";
    }
}

/// <summary>Battery percentage, charging state and the time estimate.</summary>
public sealed class BatteryWidget : MacWidget
{
    private readonly TextBlock _glyph;
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;

    public override string Id => "battery-ring";
    public override string Category => "system";
    public override string DisplayName => "Battery";
    public override double Aspect => 1.75;

    public BatteryWidget()
    {
        _glyph = MacUi.Text("●", 12, Res("Lb.Text3"));
        _value = MacUi.Number("--%", 13, Res("Lb.Text"));
        _sub = MacUi.Text("", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#30D158") };

        var text = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(_value);
        text.Children.Add(_meter);
        text.Children.Add(_sub);

        Content = new Border { Child = MacUi.Row(5, _glyph, text), Padding = new Thickness(6, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();
    public override Control? CreateCompact()
    {
        var value = Compact.Value("--%", 11);
        var bar = Compact.Bar(0, MacUi.FromHex("#30D158"));
        var column = Compact.Column();
        column.Children.Add(value);
        column.Children.Add(bar);
        column.Children.Add(Compact.Caption("battery"));
        return Live(Compact.Wrap(column), () =>
        {
            var sys = MacSystemService.I;
            value.Text = sys.BatteryPercent < 0 ? "--" : sys.BatteryPercent + "%";
            bar.Value = Math.Max(0, sys.BatteryPercent);
        });
    }

    private void Update()
    {
        var sys = MacSystemService.I;
        var percent = sys.BatteryPercent;
        if (percent < 0)
        {
            _value.Text = "--%";
            _sub.Text = sys.BatteryOnAc ? "on power" : "no battery";
            _glyph.Text = "◇";
            _meter.Value = 0;
            _meter.Opacity = 0.25;
            return;
        }

        _meter.Opacity = 1;
        _value.Text = percent + "%";
        _meter.Value = percent;
        _meter.FillBrush = percent <= 10 ? MacUi.FromHex("#FF453A")
            : percent <= 25 ? MacUi.FromHex("#FF9F0A")
            : sys.BatteryCharging ? MacUi.FromHex("#30D158")
            : Res("Lb.Text");
        _glyph.Text = sys.BatteryCharging ? "⚡" : percent <= 10 ? "○" : "●";
        _glyph.Foreground = sys.BatteryCharging ? MacUi.FromHex("#30D158") : Res("Lb.Text3");
        _sub.Text = sys.BatteryTime.Length > 0 ? sys.BatteryTime : sys.BatteryOnAc ? "on power" : "";
    }
}

/// <summary>Live download/upload rate from interface counters.</summary>
public sealed class NetworkWidget : MacWidget
{
    private readonly TextBlock _down;
    private readonly TextBlock _up;

    public override string Id => "network";
    public override string Category => "system";
    public override string DisplayName => "Network";
    public override double Aspect => 1.9;

    public NetworkWidget()
    {
        _down = MacUi.Number("↓ 0", 11.5, Res("Lb.Text"));
        _up = MacUi.Number("↑ 0", 11.5, Res("Lb.Text2"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_down);
        stack.Children.Add(_up);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var sys = MacSystemService.I;
        _down.Text = "↓ " + Format(sys.DownKbps);
        _up.Text = "↑ " + Format(sys.UpKbps);
    }

    internal static string Format(double kbps) =>
        kbps >= 1024 * 1024 ? (kbps / 1024 / 1024).ToString("0.0") + " GB/s"
        : kbps >= 1024 ? (kbps / 1024).ToString("0.0") + " MB/s"
        : kbps.ToString("0") + " KB/s";
}

/// <summary>What Music or Spotify is playing, with the album and artist.</summary>
public sealed class NowPlayingWidget : MacWidget
{
    private readonly TextBlock _title;
    private readonly TextBlock _sub;
    private readonly TextBlock _glyph;

    public override string Id => "now-playing";
    public override string Category => "media";
    public override string DisplayName => "Now Playing";
    public override double Aspect => 3.0;

    public NowPlayingWidget()
    {
        _glyph = MacUi.Text("♪", 16, Res("Lb.Text3"));
        _title = MacUi.Text("Nothing playing", 10.5, Res("Lb.Text"), FontWeight.Medium);
        _title.MaxWidth = 150;
        _sub = MacUi.Text("", 8.6, Res("Lb.Text3"));
        _sub.MaxWidth = 150;

        var text = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(_title);
        text.Children.Add(_sub);

        Content = new Border { Child = MacUi.Row(7, _glyph, text), Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();
    public override Control? CreateCompact()
    {
        var glyph = Compact.Value("♪", 12);
        var title = Compact.Caption("nothing", 7.4);
        var column = Compact.Column(0);
        column.Children.Add(glyph);
        column.Children.Add(title);
        return Live(Compact.Wrap(column), () =>
        {
            var now = MacMediaService.I.Current;
            glyph.Text = now is null ? "♪" : now.Playing ? "♫" : "❚❚";
            title.Text = now?.Title ?? "nothing";
        });
    }

    private void Update()
    {
        var media = MacMediaService.I;
        var now = media.Current;
        if (now is null)
        {
            _glyph.Text = "♪";
            _glyph.Foreground = Res("Lb.Text3");
            _title.Text = "Nothing playing";
            _sub.Text = media.Status == "Nothing playing" ? "" : media.Status;
            return;
        }

        _glyph.Text = now.Playing ? "♫" : "❚❚";
        _glyph.Foreground = now.App == "Spotify" ? MacUi.FromHex("#1DB954") : MacUi.FromHex("#FA2D48");
        _title.Text = now.Title;
        _sub.Text = string.IsNullOrWhiteSpace(now.Artist) ? now.Album : now.Artist;
    }

    public override Control CreateCard()
    {
        var now = MacMediaService.I.Current;
        var root = new StackPanel { Spacing = 10, Width = 280 };
        root.Children.Add(MacUi.Text("Now playing", 14, Res("Lb.Text"), FontWeight.SemiBold));
        if (now is null)
        {
            root.Children.Add(MacUi.Text(MacMediaService.I.Status, 11, Res("Lb.Text3")));
        }
        else
        {
            root.Children.Add(MacUi.Text(now.Title, 13, Res("Lb.Text"), FontWeight.SemiBold));
            if (now.Artist.Length > 0) root.Children.Add(MacUi.Text(now.Artist, 11, Res("Lb.Text2")));
            if (now.Album.Length > 0) root.Children.Add(MacUi.Text(now.Album, 10, Res("Lb.Text3")));
            root.Children.Add(MacUi.Text(now.App + (now.Playing ? " · playing" : " · paused"), 9.5, Res("Lb.Text3")));
        }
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
}

