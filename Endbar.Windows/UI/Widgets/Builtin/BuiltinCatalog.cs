using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.Core.Media;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

public sealed class ClockWidget : WidgetBase
{
    private readonly TextBlock _time;
    private readonly TextBlock _date;

    public override string Id => "clock";
    public override string Category => "productivity";
    public override string DisplayName => "Clock";
    public override double Aspect => 2.24;

    public ClockWidget()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, 0, 7, 0) };
        _time = Ui.Num("5:43:59 PM", 15, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        _date = Ui.Text("Sun 11 Oct", 6.5, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _date.Margin = new Thickness(0, 1, 0, 0);
        col.Children.Add(_time);
        col.Children.Add(_date);
        root.Children.Add(col);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        var s = rt.Settings;
        var now = rt.Now;
        _time.Text = Fmt.Clock(now, s.Hour12, s.ShowSeconds) + (s.Hour12 ? " " + Fmt.AmPm(now) : "");
        _date.Text = now.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture);
    }
}

public sealed class CpuWidget : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _value;

    public override string Id => "cpu";
    public override string Category => "system";
    public override string DisplayName => "CPU";
    public override double Aspect => 1.0;
    public override bool Chrome => false;

    public CpuWidget()
    {
        var grid = new Grid();
        _ring = new Ring
        {
            Value = 9,
            Thickness = 2.6,
            RingBrush = Theme.Brush("Lb.Teal"),
            TrackBrush = Ui.A(Colors.White, 0.10),
            Margin = new Thickness(2)
        };
        _value = Ui.Num("9", 13, Theme.Brush("Lb.Text"));
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        _value.TextAlignment = TextAlignment.Center;
        var inner = new Grid();
        inner.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M2 0 H9 V7 A1 1 0 0 1 8 8 H3 A1 1 0 0 1 2 7 Z"),
            Fill = Theme.Brush("Lb.Text2"),
            Width = 11,
            Height = 8,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 11)
        });
        inner.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
            Children = { _value }
        });
        _ring.Content = inner;
        grid.Children.Add(_ring);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        var v = rt.System.CpuLoad;
        _ring.Value = v;
        _value.Text = v.ToString("0");
    }
}

public sealed class RamWidget : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _value;

    public override string Id => "ram";
    public override string Category => "system";
    public override string DisplayName => "RAM";
    public override double Aspect => 1.0;
    public override bool Chrome => false;

    public RamWidget()
    {
        var grid = new Grid();
        _ring = new Ring
        {
            Value = 69,
            Thickness = 2.6,
            RingBrush = Theme.Brush("Lb.Blue"),
            TrackBrush = Ui.A(Colors.White, 0.10),
            Margin = new Thickness(2)
        };
        _value = Ui.Num("69", 13, Theme.Brush("Lb.Text"));
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        _value.TextAlignment = TextAlignment.Center;
        var inner = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        inner.Children.Add(new TextBlock
        {
            Text = "▤",
            FontSize = 6,
            Foreground = Theme.Brush("Lb.Text2"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 0)
        });
        inner.Children.Add(_value);
        _ring.Content = inner;
        grid.Children.Add(_ring);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        var v = rt.System.MemPercent;
        _ring.Value = v;
        _value.Text = v.ToString("0");
    }
}

public sealed class BatteryRingWidget : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _value;

    public override string Id => "battery-ring";
    public override string Category => "system";
    public override string DisplayName => "Battery Ring";
    public override double Aspect => 1.0;
    public override bool Chrome => false;

    public BatteryRingWidget()
    {
        var grid = new Grid();
        _ring = new Ring
        {
            Value = 86,
            Thickness = 2.8,
            RingBrush = Theme.Brush("Lb.Green"),
            TrackBrush = Ui.A(Colors.White, 0.10),
            Margin = new Thickness(2)
        };
        _value = Ui.Num("86", 12, Theme.Brush("Lb.Text"));
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        _value.TextAlignment = TextAlignment.Center;
        _ring.Content = _value;
        grid.Children.Add(_ring);
        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        var b = rt.System.Battery;
        _ring.Value = b.Percent;
        _ring.RingBrush = b.Percent <= 20 ? Theme.Brush("Lb.Red") : b.Charging ? Theme.Brush("Lb.Green") : Theme.Brush("Lb.Text");
        _value.Text = (b.Charging ? "⚡" : "") + b.Percent;
    }
}

public sealed class WeatherWidget : WidgetBase
{
    private readonly TextBlock _temp;
    private readonly TextBlock _range;
    private readonly TextBlock _icon;
    private readonly Grid _horizontalRoot = new();
    private readonly StackPanel _horizontalValues = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _verticalRoot = new() { VerticalAlignment = VerticalAlignment.Center };

    public override string Id => "weather";
    public override string Category => "weather";
    public override string DisplayName => "Weather";
    public override double Aspect => 1.90;
    public override double VerticalAspect => 0.85;
    public override bool HasVerticalLayout => true;

    public WeatherWidget()
    {
        _horizontalRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _horizontalRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _icon = new TextBlock
        {
            Text = "☀",
            FontSize = 18,
            Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x3C)),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(7, 0, 6, 0)
        };
        _temp = Ui.Num("36°", 15, Theme.Brush("Lb.Text"));
        _temp.FontFamily = Ui.NumFont;
        _range = Ui.Text("H 41° L 29°", 6.2, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical)
    {
        _horizontalRoot.Children.Clear();
        _verticalRoot.Children.Clear();
        _horizontalValues.Children.Clear();
        if (vertical)
        {
            _icon.Margin = new Thickness(0, 0, 0, 1);
            _icon.HorizontalAlignment = HorizontalAlignment.Center;
            _temp.HorizontalAlignment = HorizontalAlignment.Center;
            _range.HorizontalAlignment = HorizontalAlignment.Center;
            _verticalRoot.Children.Add(_icon);
            _verticalRoot.Children.Add(_temp);
            _verticalRoot.Children.Add(_range);
            Content = _verticalRoot;
        }
        else
        {
            _icon.Margin = new Thickness(7, 0, 6, 0);
            _icon.HorizontalAlignment = HorizontalAlignment.Stretch;
            _temp.HorizontalAlignment = HorizontalAlignment.Left;
            _range.HorizontalAlignment = HorizontalAlignment.Left;
            _horizontalValues.Children.Clear();
            _horizontalValues.Children.Add(_temp);
            _horizontalValues.Children.Add(_range);
            Grid.SetColumn(_icon, 0);
            Grid.SetColumn(_horizontalValues, 1);
            _horizontalRoot.Children.Add(_icon);
            _horizontalRoot.Children.Add(_horizontalValues);
            Content = _horizontalRoot;
        }
    }

    public override void OnTick(AppRuntime rt)
    {
        var w = WeatherStore.I;
        _temp.Text = w.TempText;
        _range.Text = w.RangeText;
        _icon.Text = w.Glyph;
    }
}

public sealed class NowPlayingWidget : WidgetBase
{
    private readonly Border _art;
    private readonly TextBlock _title;
    private readonly TextBlock _artist;

    public override string Id => "now-playing";
    public override string Category => "media";
    public override string DisplayName => "Now Playing";
    public override double Aspect => 4.67;

    public NowPlayingWidget()
    {
        var root = new Grid { Margin = new Thickness(3) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _art = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(7),
            Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3C)),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_art, 0);
        root.Children.Add(_art);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, 0, 4, 0) };
        _title = Ui.Text("Nothing playing", 7.4, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        _artist = Ui.Text("", 6.2, Theme.Brush("Lb.Text2"));
        text.Children.Add(_title);
        text.Children.Add(_artist);
        Grid.SetColumn(text, 1);
        root.Children.Add(text);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
        buttons.Children.Add(ControlGlyph("⏮", 7));
        buttons.Children.Add(ControlGlyph("▶", 9));
        buttons.Children.Add(ControlGlyph("⏭", 7));
        Grid.SetColumn(buttons, 2);
        root.Children.Add(buttons);

        Content = root;
    }

    private FrameworkElement ControlGlyph(string glyph, double size)
    {
        return new TextBlock
        {
            Text = glyph,
            FontSize = size,
            Foreground = Theme.Brush("Lb.Text"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(3, 0, 3, 0),
            Opacity = 0.9
        };
    }

    public override void OnTick(AppRuntime rt)
    {
        var t = rt.Media.Current;
        _title.Text = t.HasTrack ? t.Title : "Nothing playing";
        _artist.Text = t.HasTrack ? t.Artist : "";
        if (t.Art != null) _art.Background = new ImageBrush(t.Art) { Stretch = Stretch.UniformToFill };
    }
}

public sealed class ScreenTimeWidget : WidgetBase
{
    private readonly TextBlock _value;
    private readonly BarChart _bars;

    public override string Id => "screen-time";
    public override string Category => "productivity";
    public override string DisplayName => "Screen Time";
    public override double Aspect => 3.71;

    public ScreenTimeWidget()
    {
        var root = new Grid { Margin = new Thickness(7, 0, 7, 0) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(Ui.Text("Screen Time", 6.2, Theme.Brush("Lb.Text2"), FontWeights.Medium));
        _value = Ui.Num("2h 20m", 11.5, Theme.Brush("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        left.Children.Add(_value);
        Grid.SetColumn(left, 0);
        root.Children.Add(left);

        _bars = new BarChart
        {
            Height = 16,
            Width = 30,
            Brush = Theme.Brush("Lb.Blue"),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            MinBar = 1.2,
            Gap = 1.2
        };
        Grid.SetColumn(_bars, 1);
        root.Children.Add(_bars);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        var secs = rt.ScreenTime.TodaySeconds;
        _value.Text = secs < 60 ? "0m" : Fmt.Duration(TimeSpan.FromSeconds(secs));
        _bars.Values = rt.ScreenTime.HourBuckets.Select(h => (double)h).ToList();
    }
}

public sealed class AiLimitsWidget : WidgetBase
{
    private readonly ProgressRow _claude;
    private readonly ProgressRow _chatgpt;

    public override string Id => "ai-limits";
    public override string Category => "ai";
    public override string DisplayName => "AI Limits";
    public override double Aspect => 4.67;

    public AiLimitsWidget()
    {
        var root = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
        _claude = new ProgressRow("Claude", Color.FromRgb(0xD9, 0x77, 0x57));
        _chatgpt = new ProgressRow("ChatGPT", Color.FromRgb(0x10, 0xA3, 0x7F));
        root.Children.Add(_claude);
        root.Children.Add(_chatgpt);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        var ai = AiLimitsStore.I;
        _claude.Set(ai.ClaudePercent, ai.ClaudeReset);
        var chat = rt.ChatGptUsage.Snapshot;
        _chatgpt.Set(chat.Ok ? chat.PrimaryPercent : null,
            chat.Ok ? AiLive.Reset(chat.PrimaryReset, "") : "Sign in");
    }

    private sealed class ProgressRow : Grid
    {
        private readonly TextBlock _time;
        private readonly TextBlock _pct;
        private readonly System.Windows.Shapes.Rectangle _fill;

        public ProgressRow(string name, Color brand)
        {
            Height = 20;
            Margin = new Thickness(0, 0, 0, 1);
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var glyph = new Border
            {
                Width = 11,
                Height = 11,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(brand),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            Grid.SetColumn(glyph, 0);
            Children.Add(glyph);

            var bar = new Border
            {
                Height = 2.6,
                CornerRadius = new CornerRadius(2),
                Background = Ui.A(Colors.White, 0.14),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            _fill = new System.Windows.Shapes.Rectangle
            {
                Fill = Theme.Brush("Lb.Green"),
                RadiusX = 2,
                RadiusY = 2,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            bar.Child = _fill;
            Grid.SetColumn(bar, 1);
            Children.Add(bar);

            _time = Ui.Text("", 6.0, Theme.Brush("Lb.Text2"), FontWeights.Medium);
            _time.TextAlignment = TextAlignment.Right;
            _time.MinWidth = 22;
            _time.Margin = new Thickness(0, 0, 5, 0);
            Grid.SetColumn(_time, 2);
            Children.Add(_time);

            _pct = Ui.Num("", 7.4, Theme.Brush("Lb.Text"));
            _pct.TextAlignment = TextAlignment.Right;
            _pct.MinWidth = 16;
            Grid.SetColumn(_pct, 3);
            Children.Add(_pct);

            Loaded += (_, _) => UpdateFill();
            SizeChanged += (_, _) => UpdateFill();
        }

        private double _percent;
        private bool _hasPercent;
        private void UpdateFill() => _fill.Width = _hasPercent
            ? Math.Max(0, ActualWidth * _percent / 100)
            : 0;

        public void Set(double? percent, string reset)
        {
            _hasPercent = percent is not null;
            _percent = Math.Clamp(percent ?? 0, 0, 100);
            _pct.Text = percent is null ? "—" : $"{_percent:0}%";
            _time.Text = reset;
            Dispatcher.BeginInvoke(new Action(UpdateFill));
        }
    }
}

/// <summary>Placeholder store for AI usage until real sign-in readers land.</summary>
public sealed class AiLimitsStore
{
    private static AiLimitsStore? _i;
    public static AiLimitsStore I => _i ??= new AiLimitsStore();

    public double ClaudePercent { get; private set; } = 41;
    public double ChatGptPercent { get; private set; } = 34;
    public string ClaudeReset { get; private set; } = "2h 14m";
    public string ChatGptReset { get; private set; } = "2h 30m";
}

/// <summary>Weather data shared by the weather widgets and cards.</summary>
public sealed class WeatherStore
{
    private static WeatherStore? _i;
    public static WeatherStore I => _i ??= new WeatherStore();

    public double TempC { get; set; } = 36;
    public double HighC { get; set; } = 41;
    public double LowC { get; set; } = 29;
    public string Condition { get; set; } = "Clear";
    public string City { get; set; } = "Lisbon";

    public string Unit => SettingsStore.Current.Weather.Unit;
    public double ToUnit(double c) => Unit == "f" ? c * 9 / 5 + 32 : c;
    public string TempText => $"{Math.Round(ToUnit(TempC))}°";
    public string RangeText => $"H {Math.Round(ToUnit(HighC))}° L {Math.Round(ToUnit(LowC))}°";
    public string Glyph => Condition switch
    {
        "Clear" => "☀",
        "Partly cloudy" => "⛅",
        "Cloudy" => "☁",
        "Rain" => "🌧",
        _ => "☀"
    };
}

public static partial class WidgetCatalog
{
    static partial void RegisterBuiltin(WidgetRegistry r)
    {
        r.Register(() => new ClockWidget());
        r.Register(() => new CpuWidget());
        r.Register(() => new RamWidget());
        r.Register(() => new BatteryRingWidget());
        r.Register(() => new WeatherWidget());
        r.Register(() => new NowPlayingWidget());
        r.Register(() => new ScreenTimeWidget());
        r.Register(() => new AiLimitsWidget());
    }
}



