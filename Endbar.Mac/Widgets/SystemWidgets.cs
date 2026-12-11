using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core;
using Endbar.UI.Widgets; // shared WeatherService

namespace Endbar.Mac.Widgets;

/// <summary>Current conditions from Open-Meteo, using the shared weather reader.</summary>
public sealed class WeatherWidget : MacWidget
{
    private readonly TextBlock _temp;
    private readonly TextBlock _range;
    private readonly TextBlock _glyph;

    public override string Id => "weather";
    public override string Category => "system";
    public override string DisplayName => "Weather";
    public override double Aspect => 1.9;
    public override double VerticalAspect => 1.6;
    public override bool HasVerticalLayout => true;

    public WeatherWidget()
    {
        _glyph = MacUi.Text("☀", 15, Res("Eb.Text"));
        _temp = MacUi.Number("--°", 17, Res("Eb.Text"));
        _range = MacUi.Text("", 8.8, Res("Eb.Text3"));

        var text = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(_temp);
        text.Children.Add(_range);

        Content = new Border { Child = MacUi.Row(6, _glyph, text), Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt)
    {
        WeatherService.I.Poll();
        Update();
    }

    public override Control? CreateCompact()
    {
        var glyph = Compact.Value("☁", 12);
        var temp = Compact.Caption("--", 8);
        var column = Compact.Column(0);
        column.Children.Add(glyph);
        column.Children.Add(temp);
        return Live(Compact.Wrap(column), () =>
        {
            var weather = WeatherService.I;
            glyph.Text = weather.IsLive ? Glyph(weather.Code, weather.IsDay) : "☁";
            temp.Text = weather.IsLive ? Math.Round(weather.TempC) + "°" : "--";
        });
    }

    private void Update()
    {
        var w = WeatherService.I;
        if (!w.IsLive)
        {
            _glyph.Text = "☁";
            _temp.Text = "—";
            _range.Text = "no data";
            return;
        }
        _glyph.Text = Glyph(w.Code, w.IsDay);
        _temp.Text = Math.Round(w.TempC) + "°";
        _range.Text = $"H {Math.Round(w.HighC)}°  L {Math.Round(w.LowC)}°";
    }

    internal static string Glyph(int code, bool day) => code switch
    {
        0 => day ? "☀" : "🌙",
        1 or 2 => day ? "🌤" : "☁",
        3 => "☁",
        45 or 48 => "🌫",
        >= 51 and <= 57 => "🌦",
        >= 61 and <= 67 => "🌧",
        >= 71 and <= 77 => "🌨",
        >= 80 and <= 82 => "🌧",
        85 or 86 => "🌨",
        >= 95 => "⛈",
        _ => "☀"
    };

    internal static string Describe(int code) => code switch
    {
        0 => "Clear",
        1 or 2 => "Partly cloudy",
        3 => "Overcast",
        45 or 48 => "Fog",
        >= 51 and <= 57 => "Drizzle",
        >= 61 and <= 67 => "Rain",
        >= 71 and <= 77 => "Snow",
        >= 80 and <= 82 => "Showers",
        85 or 86 => "Snow showers",
        >= 95 => "Thunderstorm",
        _ => "Clear"
    };

    public override Control CreateCard()
    {
        var w = WeatherService.I;
        var root = new StackPanel { Spacing = 10, Width = 280 };
        if (!w.IsLive)
        {
            root.Children.Add(MacUi.Text("Weather", 14, Res("Eb.Text"), FontWeight.SemiBold));
            var hint = MacUi.Text("No current conditions yet. Check the city in Settings, then refresh.", 11, Res("Eb.Text3"));
            hint.TextWrapping = TextWrapping.Wrap;
            hint.MaxWidth = 250;
            root.Children.Add(hint);
            root.Children.Add(MacUi.Flat("Refresh", () => WeatherService.I.Poll()));
            return Card(root);
        }
        root.Children.Add(MacUi.Row(8,
            MacUi.Text(Glyph(w.Code, w.IsDay), 26, Res("Eb.Text")),
            new StackPanel
            {
                Spacing = 1,
                Children =
                {
                    MacUi.Number(Math.Round(w.TempC) + "°", 24, Res("Eb.Text")),
                    MacUi.Text($"{Describe(w.Code)} · {w.City}", 10.5, Res("Eb.Text3"))
                }
            }));

        root.Children.Add(MacUi.Text($"High {Math.Round(w.HighC)}°   Low {Math.Round(w.LowC)}°", 11, Res("Eb.Text2")));
        root.Children.Add(MacUi.Text($"Wind {Math.Round(w.WindKmh)} km/h   Rain {w.RainMm:0.#} mm", 11, Res("Eb.Text2")));
        root.Children.Add(MacUi.Text($"Pressure {Math.Round(w.PressureHpa)} hPa   UV {w.Uv:0.#}", 11, Res("Eb.Text2")));
        root.Children.Add(MacUi.Text("Live from Open-Meteo", 9.5, Res("Eb.Text3")));

        return Card(root);
    }

    private static Control Card(Control content) => new Border
    {
        Padding = new Thickness(16),
        CornerRadius = new CornerRadius(14),
        Background = MacTheme.Brush("Eb.Panel"),
        BorderBrush = MacTheme.Brush("Eb.Line"),
        BorderThickness = new Thickness(1),
        Child = content
    };
}
/// <summary>Claude and OpenCode side by side, matching the Windows "AI limits" tile.</summary>
public sealed class AiLimitsWidget : MacWidget
{
    private readonly Meter _claudeMeter;
    private readonly TextBlock _claudeValue;
    private readonly Meter _openMeter;
    private readonly TextBlock _openValue;

    public override string Id => "ai-limits";
    public override string Category => "ai";
    public override string DisplayName => "AI Limits";
    public override double Aspect => 4.675;

    public AiLimitsWidget()
    {
        _claudeMeter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.A(Col("claude"), 1) };
        _claudeValue = MacUi.Num("-", 9.2, Res("Eb.Text"));
        _openMeter = new Meter { Height = 3, Radius = 1.5, FillBrush = Res("Eb.Text") };
        _openValue = MacUi.Num("-", 9.2, Res("Eb.Text"));

        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(Line("Claude", _claudeMeter, _claudeValue));
        stack.Children.Add(Line("OpenCode", _openMeter, _openValue));
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    private static Control Line(string label, Meter meter, TextBlock value)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(46)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        var text = MacUi.Text(label, 8.6, MacTheme.Brush("Eb.Text2"));
        Grid.SetColumn(text, 0);
        Grid.SetColumn(meter, 1);
        Grid.SetColumn(value, 2);
        meter.Margin = new Thickness(5, 0, 5, 0);
        meter.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(text);
        grid.Children.Add(meter);
        grid.Children.Add(value);
        return grid;
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var claude = MacRuntime.I.ClaudeUsage.Snapshot;
        var open = MacRuntime.I.OpenCodeUsage.Snapshot;

        var c = claude.Ok ? Core.AiMeasure.FromUsed(claude.SessionPercent) : -1;
        _claudeMeter.Value = Math.Max(0, c);
        _claudeMeter.Opacity = c < 0 ? 0.25 : 1;
        _claudeValue.Text = Core.AiMeasure.Text(c);

        var o = open.Ok ? Core.AiMeasure.FromUsed(open.RollingPercent) : -1;
        _openMeter.Value = Math.Max(0, o);
        _openMeter.Opacity = o < 0 ? 0.25 : 1;
        _openValue.Text = Core.AiMeasure.Text(o);
    }
}





