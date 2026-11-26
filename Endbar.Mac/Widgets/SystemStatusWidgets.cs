using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>CPU load as a ring gauge, matching the Windows tile.</summary>
public sealed class CpuWidget : MacWidget
{
    private readonly Ring _ring = new();

    public override string Id => "cpu";
    public override string Category => "system";
    public override string DisplayName => "CPU";
    public override double Aspect => 1.0;
    public override double VerticalAspect => 1.35;
    public override bool HasVerticalLayout => true;

    public CpuWidget()
    {
        _ring.ArcBrush = MacUi.FromHex("#0A84FF");
        Content = new Border { Child = _ring, Padding = new Thickness(2) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var sys = MacSystemService.I;
        _ring.Value = sys.CpuPercent;
        _ring.CenterText = Math.Round(sys.CpuPercent) + "%";
    }

    public override Control? CreateCompact()
    {
        var ring = new Ring { ArcBrush = MacUi.FromHex("#0A84FF") };
        var caption = MacUi.Text("CPU", 7.4, MacTheme.Brush("Lb.Text3"), align: TextAlignment.Center);
        var column = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };
        column.Children.Add(new Border { Child = ring, Width = 34, Height = 34 });
        column.Children.Add(caption);
        return Live(Compact.Wrap(column), () =>
        {
            var sys = MacSystemService.I;
            ring.Value = sys.CpuPercent;
            ring.CenterText = Math.Round(sys.CpuPercent) + "%";
        });
    }
}

/// <summary>Memory used as a ring gauge.</summary>
public sealed class RamWidget : MacWidget
{
    private readonly Ring _ring = new();

    public override string Id => "ram";
    public override string Category => "system";
    public override string DisplayName => "Memory";
    public override double Aspect => 1.0;
    public override double VerticalAspect => 1.35;
    public override bool HasVerticalLayout => true;

    public RamWidget()
    {
        _ring.ArcBrush = MacUi.FromHex("#BF5AF2");
        Content = new Border { Child = _ring, Padding = new Thickness(2) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var sys = MacSystemService.I;
        _ring.Value = sys.RamTotalGb <= 0 ? 0 : sys.RamPercent;
        _ring.CenterText = sys.RamTotalGb <= 0 ? "--" : Math.Round(sys.RamUsedGb) + "G";
    }

    public override Control? CreateCompact()
    {
        var ring = new Ring { ArcBrush = MacUi.FromHex("#BF5AF2") };
        var caption = MacUi.Text("RAM", 7.4, MacTheme.Brush("Lb.Text3"), align: TextAlignment.Center);
        var column = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };
        column.Children.Add(new Border { Child = ring, Width = 34, Height = 34 });
        column.Children.Add(caption);
        return Live(Compact.Wrap(column), () =>
        {
            var sys = MacSystemService.I;
            ring.Value = sys.RamTotalGb <= 0 ? 0 : sys.RamPercent;
            ring.CenterText = sys.RamTotalGb <= 0 ? "--" : Math.Round(sys.RamUsedGb) + "G";
        });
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
    public override double VerticalAspect => 1.9;
    public override bool HasVerticalLayout => true;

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
