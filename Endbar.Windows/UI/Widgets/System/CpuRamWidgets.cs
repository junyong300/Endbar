using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;
using Path = System.Windows.Shapes.Path;

namespace Endbar.UI.Widgets;

/// <summary>CPU tile: progress ring with a chip glyph and the load percentage.</summary>
public sealed class SysCpuWidget : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _value;

    public override string Id => "cpu";
    public override string Category => "system";
    public override string DisplayName => "CPU";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0x64, 0xD2, 0xFF);

    public SysCpuWidget()
    {
        var grid = new Grid();
        _ring = new Ring
        {
            Value = 9,
            Thickness = 2.6,
            RingBrush = Sys.Br("Lb.Teal"),
            TrackBrush = Sys.Br("Lb.Track"),
            StartAngle = -90,
            Margin = new Thickness(6.5)
        };
        grid.Children.Add(_ring);

        var canvas = new Canvas();
        var icon = Sys.Icon(SysIcons.Cpu, 9.0, Sys.Br("Lb.Text"), 1.0);
        Canvas.SetLeft(icon, 17.5);
        Canvas.SetTop(icon, 12.7);
        canvas.Children.Add(icon);
        _value = Sys.Num("9", 12.2, Sys.Br("Lb.Text"), 9.6);
        _value.Width = 44;
        _value.TextAlignment = TextAlignment.Center;
        Canvas.SetLeft(_value, 0);
        Canvas.SetTop(_value, 23.4);
        canvas.Children.Add(_value);
        grid.Children.Add(canvas);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var v = Sys.Clamp(rt.System.CpuLoad, 0, 100);
            _ring.Value = v;
            _value.Text = v.ToString("0");
        }
        catch { }
    }
    public override FrameworkElement? CreateCard() => new SysProcessUsageCard(useCpu: true);
}

/// <summary>RAM tile: progress ring with a memory-stick glyph and the load percentage.</summary>
public sealed class SysRamWidget : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _value;

    public override string Id => "ram";
    public override string Category => "system";
    public override string DisplayName => "RAM";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0x0A, 0x84, 0xFF);

    public SysRamWidget()
    {
        var grid = new Grid();
        _ring = new Ring
        {
            Value = 69,
            Thickness = 2.6,
            RingBrush = Sys.Br("Lb.Blue"),
            TrackBrush = Sys.Br("Lb.Track"),
            StartAngle = -90,
            Margin = new Thickness(6.5)
        };
        grid.Children.Add(_ring);

        var canvas = new Canvas();
        var ram = Sys.Icon(SysIcons.Ram + " " + SysIcons.RamPins, 10.6, Sys.Br("Lb.Text"), 0.7, Sys.Br("Lb.Text"), 7.4);
        Canvas.SetLeft(ram, 16.7);
        Canvas.SetTop(ram, 12.5);
        canvas.Children.Add(ram);
        _value = Sys.Num("69", 12.2, Sys.Br("Lb.Text"), 9.6);
        _value.Width = 44;
        _value.TextAlignment = TextAlignment.Center;
        Canvas.SetLeft(_value, 0);
        Canvas.SetTop(_value, 23.4);
        canvas.Children.Add(_value);
        grid.Children.Add(canvas);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var v = Sys.Clamp(rt.System.MemPercent, 0, 100);
            _ring.Value = v;
            _value.Text = v.ToString("0");
        }
        catch { }
    }
    public override FrameworkElement? CreateCard() => new SysProcessUsageCard(useCpu: false);
}
/// <summary>Dedicated GPU memory use, reported in GiB across detected adapters.</summary>
public sealed class SysVramWidget : WidgetBase
{
    private readonly System.Diagnostics.PerformanceCounter[] _counters = Counters();
    private readonly TextBlock _value;
    private long _lastRead;

    public override string Id => "vram";
    public override string Category => "system";
    public override string DisplayName => "VRAM";
    public override double Aspect => 1.0;
    public override Color? Tint => Color.FromRgb(0xBF, 0x5A, 0xF2);

    public SysVramWidget()
    {
        var root = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        root.Children.Add(Sys.Txt("VRAM", 7, Sys.Br("Lb.Text2"), FontWeights.SemiBold));
        _value = Sys.Num("—", 11.5, Sys.Br("Lb.Text"), 11);
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        root.Children.Add(_value);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        if (Environment.TickCount64 - _lastRead < 2000) return;
        _lastRead = Environment.TickCount64;
        try
        {
            double bytes = 0;
            foreach (var counter in _counters) bytes += counter.NextValue();
            _value.Text = bytes > 0 ? (bytes / 1_073_741_824).ToString("0.0") + " GB" : "—";
        }
        catch { _value.Text = "—"; }
    }

    private static System.Diagnostics.PerformanceCounter[] Counters()
    {
        try
        {
            return new System.Diagnostics.PerformanceCounterCategory("GPU Adapter Memory")
                .GetInstanceNames()
                .Select(name => new System.Diagnostics.PerformanceCounter(
                    "GPU Adapter Memory", "Dedicated Usage", name, readOnly: true))
                .ToArray();
        }
        catch { return Array.Empty<System.Diagnostics.PerformanceCounter>(); }
    }
}

/// <summary>Shared behaviour for the "top 3 processes" tiles.</summary>
public abstract class SysTopProcWidget : WidgetBase
{
    private readonly TextBlock[] _names = new TextBlock[3];
    private readonly TextBlock[] _values = new TextBlock[3];
    private readonly Border[] _chips = new Border[3];
    private readonly Grid _horizontalRoot = new() { Margin = new Thickness(7, 0, 6, 0) };
    private readonly StackPanel _verticalRoot = new() { Margin = new Thickness(2, 3, 2, 3) };
    private readonly Grid[] _horizontalRows = new Grid[3];
    private readonly StackPanel[] _verticalRows = new StackPanel[3];
    private bool? _currentVertical;
    private string[] _curNames = { "", "", "" };
    private static DateTime _lastSample = DateTime.MinValue;

    protected abstract bool UseCpu { get; }
    protected abstract string[][] Samples { get; }

    public override string Category => "system";
    public override double Aspect => 3.05;
    public override double VerticalAspect => 0.45;
    public override bool HasVerticalLayout => true;

    protected SysTopProcWidget()
    {
        for (int i = 0; i < 3; i++)
        {
            _horizontalRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _horizontalRows[i] = new Grid();
            _horizontalRows[i].ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _horizontalRows[i].ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _horizontalRows[i].ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _verticalRows[i] = new StackPanel { Margin = new Thickness(0, 1.5, 0, 1.5) };
            _chips[i] = new Border
            {
                Width = 8.6,
                Height = 8.6,
                CornerRadius = new CornerRadius(2.5),
                Background = Sys.Br("Lb.Blue"),
                VerticalAlignment = VerticalAlignment.Center
            };
            _names[i] = Sys.Txt(Samples[i][0], 7.6, Sys.Br("Lb.Text"), FontWeights.SemiBold, 9.4);
            _values[i] = Sys.Num(Samples[i][1], 7.6, Sys.Br("Lb.Text"), 9.4);
        }
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical)
    {
        if (_currentVertical == vertical) return;
        _currentVertical = vertical;
        _horizontalRoot.Children.Clear();
        _verticalRoot.Children.Clear();

        for (int i = 0; i < 3; i++)
        {
            var horizontal = _horizontalRows[i];
            var stacked = _verticalRows[i];
            horizontal.Children.Clear();
            stacked.Children.Clear();
            if (vertical)
            {
                _chips[i].Width = 22;
                _chips[i].Height = 2.5;
                _chips[i].HorizontalAlignment = HorizontalAlignment.Left;
                _names[i].Margin = new Thickness(0, 2, 0, 0);
                _names[i].MaxWidth = 38;
                _names[i].TextTrimming = TextTrimming.CharacterEllipsis;
                _values[i].TextAlignment = TextAlignment.Left;
                stacked.Children.Add(_chips[i]);
                stacked.Children.Add(_names[i]);
                stacked.Children.Add(_values[i]);
                _verticalRoot.Children.Add(stacked);
            }
            else
            {
                _chips[i].Width = 8.6;
                _chips[i].Height = 8.6;
                _chips[i].HorizontalAlignment = HorizontalAlignment.Center;
                _names[i].Margin = new Thickness(4.5, 0, 5, 0);
                _names[i].MaxWidth = double.PositiveInfinity;
                _names[i].TextTrimming = TextTrimming.None;
                _values[i].TextAlignment = TextAlignment.Right;
                Grid.SetColumn(_names[i], 1);
                Grid.SetColumn(_values[i], 2);
                horizontal.Children.Add(_chips[i]);
                horizontal.Children.Add(_names[i]);
                horizontal.Children.Add(_values[i]);
                Grid.SetRow(horizontal, i);
                _horizontalRoot.Children.Add(horizontal);
            }
        }
        Content = vertical ? _verticalRoot : _horizontalRoot;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            if ((DateTime.UtcNow - _lastSample).TotalMilliseconds > 4000)
            {
                _lastSample = DateTime.UtcNow;
                rt.System.SampleProcesses();
            }

            var list = UseCpu ? rt.System.TopCpu : rt.System.TopMem;
            if (list.Count == 0) return;
            if (UseCpu && !list.Any(p => p.CpuPercent >= 0.05)) return; // first sample has no delta yet

            for (int i = 0; i < 3; i++)
            {
                if (i >= list.Count)
                {
                    _names[i].Text = "";
                    _values[i].Text = "";
                    continue;
                }
                var p = list[i];
                _names[i].Text = Pretty(p.Name);
                _values[i].Text = UseCpu ? FmtPercent(p.CpuPercent) : Fmt.Bytes(p.MemBytes);
                _chips[i].Background = new SolidColorBrush(BrandColor(p.Name));
                _curNames[i] = p.Name;
            }
        }
        catch { }
    }

    private static string FmtPercent(double v) => v >= 10 ? v.ToString("0") + "%" : v.ToString("0.0") + "%";

    private static string Pretty(string name)
    {
        var n = name.Trim();
        return n.ToLowerInvariant() switch
        {
            "chrome" => "Google Chrome",
            "code" => "Visual Studio Code",
            "spotify" => "Spotify",
            "msedge" => "Microsoft Edge",
            "firefox" => "Firefox",
            "explorer" => "File Explorer",
            "discord" => "Discord",
            "telegram" => "Telegram",
            "slack" => "Slack",
            "teams" => "Microsoft Teams",
            "devenv" => "Visual Studio",
            "notepad" => "Notepad",
            "idea64" or "idea" => "IntelliJ IDEA",
            "pycharm64" or "pycharm" => "PyCharm",
            "windowsterminal" or "wt" => "Windows Terminal",
            "dsh" => "DeepSeek Harness",
            "endbar" => "Endbar",
            "steam" => "Steam",
            "spotifywebhelper" => "Spotify",
            "photoshop" => "Photoshop",
            "figma" => "Figma",
            "obs64" or "obs" => "OBS Studio",
            "vlc" => "VLC",
            _ => n.Length > 1 && n == n.ToLowerInvariant()
                ? char.ToUpperInvariant(n[0]) + n[1..]
                : n
        };
    }

    private static Color BrandColor(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("chrome") || n.Contains("code") || n.Contains("edge") || n.Contains("idea") || n.Contains("pycharm"))
            return Color.FromRgb(0x0A, 0x84, 0xFF);
        if (n.Contains("spotify") || n.Contains("excel") || n.Contains("whatsapp"))
            return Color.FromRgb(0x30, 0xD1, 0x58);
        if (n.Contains("discord")) return Color.FromRgb(0x58, 0x65, 0xF2);
        if (n.Contains("slack") || n.Contains("teams")) return Color.FromRgb(0xBF, 0x5A, 0xF2);
        if (n.Contains("firefox") || n.Contains("opera")) return Color.FromRgb(0xFF, 0x9F, 0x0A);
        if (n.Contains("explorer") || n.Contains("steam")) return Color.FromRgb(0xFF, 0xD6, 0x0A);
        if (n.Contains("photoshop") || n.Contains("figma")) return Color.FromRgb(0xFF, 0x37, 0x5F);
        return Color.FromRgb(0x5E, 0x5C, 0xE6);
    }
}

public sealed class SysTopCpuWidget : SysTopProcWidget
{
    public override string Id => "top-cpu";
    public override string DisplayName => "Top CPU";
    public override Color? Tint => Color.FromRgb(0x64, 0xD2, 0xFF);

    protected override bool UseCpu => true;

    protected override string[][] Samples => new[]
    {
        new[] { "Google Chrome", "15%" },
        new[] { "Visual Studio Code", "6.2%" },
        new[] { "Spotify", "1.4%" }
    };
}

public sealed class SysTopRamWidget : SysTopProcWidget
{
    public override string Id => "top-ram";
    public override string DisplayName => "Top RAM";
    public override Color? Tint => Color.FromRgb(0x0A, 0x84, 0xFF);

    protected override bool UseCpu => false;

    protected override string[][] Samples => new[]
    {
        new[] { "Google Chrome", "2.4 GB" },
        new[] { "Visual Studio Code", "1.8 GB" },
        new[] { "Spotify", "812 MB" }
    };
}
