using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Endbar.Mac.Widgets;

/// <summary>Vector dial: hour, minute and second hands over a 12-hour face.</summary>
public sealed class AnalogClockWidget : MacWidget
{
    private readonly AnalogFace _face = new();

    public override string Id => "analog-clock";
    public override string Category => "time";
    public override string DisplayName => "Analog Clock";
    public override double Aspect => 1.15;

    public AnalogClockWidget()
    {
        Content = new Border { Child = _face, Padding = new Thickness(3) };
        _face.Now = DateTime.Now;
    }

    public override void OnTick(MacRuntime rt)
    {
        _face.Now = rt.Now;
        _face.InvalidateVisual();
    }
}

public sealed class AnalogFace : Control
{
    public DateTime Now { get; set; } = DateTime.Now;

    public override void Render(DrawingContext ctx)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (size <= 4) return;
        var radius = size / 2 - 2;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);

        var line = MacTheme.Brush("Lb.Line");
        var text = MacTheme.Brush("Lb.Text");
        var muted = MacTheme.Brush("Lb.Text3");

        ctx.DrawEllipse(null, new Pen(line, 1.2), center, radius, radius);

        // 12 hour ticks; the quarter marks are longer and brighter.
        for (var i = 0; i < 12; i++)
        {
            var angle = i * Math.PI / 6 - Math.PI / 2;
            var major = i % 3 == 0;
            var inner = radius - (major ? radius * 0.18 : radius * 0.10);
            var outer = radius - radius * 0.05;
            ctx.DrawLine(new Pen(major ? text : muted, major ? 1.6 : 1.0),
                new Point(center.X + Math.Cos(angle) * inner, center.Y + Math.Sin(angle) * inner),
                new Point(center.X + Math.Cos(angle) * outer, center.Y + Math.Sin(angle) * outer));
        }

        var seconds = Now.Second + Now.Millisecond / 1000.0;
        var minutes = Now.Minute + seconds / 60.0;
        var hours = Now.Hour % 12 + minutes / 60.0;

        Hand(hours / 12 * 2 * Math.PI, radius * 0.50, 2.6, text);
        Hand(minutes / 60 * 2 * Math.PI, radius * 0.74, 1.9, text);
        Hand(seconds / 60 * 2 * Math.PI, radius * 0.82, 1.0, MacUi.Accent());
        ctx.DrawEllipse(MacUi.Accent(), null, center, 1.9, 1.9);

        void Hand(double angle, double length, double thickness, IBrush brush)
        {
            var a = angle - Math.PI / 2;
            var tail = thickness * 1.4;
            ctx.DrawLine(new Pen(brush, thickness, lineCap: PenLineCap.Round),
                new Point(center.X - Math.Cos(a) * tail, center.Y - Math.Sin(a) * tail),
                new Point(center.X + Math.Cos(a) * length, center.Y + Math.Sin(a) * length));
        }
    }
}

/// <summary>Time in a few cities at once.</summary>
public sealed class WorldClockWidget : MacWidget
{
    public static readonly (string City, string Zone)[] Zones =
    {
        ("New York", "America/New_York"),
        ("London", "Europe/London"),
        ("Tokyo", "Asia/Tokyo"),
        ("Seoul", "Asia/Seoul"),
        ("Sydney", "Australia/Sydney"),
        ("Los Angeles", "America/Los_Angeles")
    };

    private static readonly string[] Selected = { "Los Angeles", "New York", "London" };
    private readonly TextBlock _lines;

    public override string Id => "world-clock";
    public override string Category => "time";
    public override string DisplayName => "World Clock";
    public override double Aspect => 2.05;

    public WorldClockWidget()
    {
        _lines = MacUi.Text("", 9.6, Res("Lb.Text"));
        _lines.FontFamily = MacUi.NumFont;
        _lines.LineHeight = 12;
        Content = new Border { Child = _lines, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    /// <summary>Zones chosen for the tile; unknown names are dropped, three are kept.</summary>
    private string[] ChosenZones()
    {
        var stored = Setting("zones", string.Empty);
        var parsed = ParseZones(stored);
        return parsed.Count > 0 ? parsed.ToArray() : Selected;
    }

    internal static List<string> ParseZones(string raw)
    {
        var known = Zones.Select(z => z.City).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(known.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(4)
            .ToList();
    }

    /// <summary>"UTC+5", "UTC-8", "UTC+5:30" — the display form used next to each city.</summary>
    internal static string OffsetLabel(TimeSpan offset)
    {
        var abs = offset.Duration();
        var sign = offset < TimeSpan.Zero ? "−" : "+";
        return abs.Minutes == 0 ? $"UTC{sign}{abs.Hours}" : $"UTC{sign}{abs.Hours}:{abs.Minutes:00}";
    }

    private void Update()
    {
        var now = DateTime.UtcNow;
        var parts = new List<string>();
        foreach (var city in ChosenZones())
        {
            var zone = Zones.FirstOrDefault(z => string.Equals(z.City, city, StringComparison.OrdinalIgnoreCase)).Zone;
            if (zone is null) continue;
            try
            {
                var local = TimeZoneInfo.ConvertTimeFromUtc(now, TimeZoneInfo.FindSystemTimeZoneById(zone));
                parts.Add(city[..Math.Min(3, city.Length)].ToUpperInvariant() + "  " + local.ToString("HH:mm"));
            }
            catch { }
        }
        _lines.Text = string.Join("\n", parts);
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 8, Width = 280 };
        root.Children.Add(MacUi.Text("World clock", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var list = new StackPanel { Spacing = 4 };
        root.Children.Add(list);

        void Build()
        {
            list.Children.Clear();
            var now = DateTime.UtcNow;
            var chosen = ChosenZones();
            foreach (var (city, zone) in Zones)
            {
                try
                {
                    var info = TimeZoneInfo.FindSystemTimeZoneById(zone);
                    var local = TimeZoneInfo.ConvertTimeFromUtc(now, info);
                    var label = $"{city}  ({OffsetLabel(info.GetUtcOffset(now))})";

                    var check = new CheckBox
                    {
                        Content = MacUi.Row(8,
                            MacUi.Text(label, 11, Res("Lb.Text2")),
                            MacUi.Number(local.ToString("HH:mm"), 11.5, Res("Lb.Text"))),
                        IsChecked = chosen.Contains(city, StringComparer.OrdinalIgnoreCase)
                    };
                    check.IsCheckedChanged += (_, _) =>
                    {
                        var current = ChosenZones().ToList();
                        if (check.IsChecked == true)
                        {
                            if (!current.Contains(city, StringComparer.OrdinalIgnoreCase)) current.Add(city);
                            if (current.Count > 3) current.RemoveAt(0);
                        }
                        else
                        {
                            current.RemoveAll(c => string.Equals(c, city, StringComparison.OrdinalIgnoreCase));
                        }
                        SetSetting("zones", string.Join(",", current));
                        Build();
                        Update();
                    };
                    list.Children.Add(check);
                }
                catch
                {
                    list.Children.Add(MacUi.Text(city, 11, Res("Lb.Text3")));
                }
            }
        }

        Build();
        root.Children.Add(MacUi.Text("Pick up to three cities for the tile.", 9.5, Res("Lb.Text3")));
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

/// <summary>Active time today from HID idle detection.</summary>
public sealed class ScreenTimeWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;

    public override string Id => "screen-time";
    public override string Category => "system";
    public override string DisplayName => "Screen Time";
    public override double Aspect => 1.75;

    public ScreenTimeWidget()
    {
        _value = MacUi.Number("--", 13, Res("Lb.Text"));
        _sub = MacUi.Text("active today", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#0A84FF") };
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        stack.Children.Add(_sub);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var service = MacScreenTimeService.I;
        if (!service.Available)
        {
            _value.Text = "--";
            _sub.Text = "screen time";
            return;
        }
        _value.Text = MacScreenTimeService.Format(service.ActiveToday);
        _sub.Text = service.Idle.TotalMinutes < 1 ? "active now" : "idle " + MacScreenTimeService.Format(service.Idle);
        _meter.Value = Math.Clamp(service.ActiveToday.TotalHours / 12 * 100, 0, 100);
    }
}

/// <summary>Output volume with a slider popover.</summary>
public sealed class VolumeWidget : MacWidget
{
    private readonly TextBlock _glyph;
    private readonly TextBlock _value;

    public override string Id => "volume";
    public override string Category => "system";
    public override string DisplayName => "Volume";
    public override double Aspect => 1.55;

    public VolumeWidget()
    {
        _glyph = MacUi.Text("🔊", 13, Res("Lb.Text"));
        _value = MacUi.Number("--", 12, Res("Lb.Text"));
        Content = new Border { Child = MacUi.Row(5, _glyph, _value), Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var volume = MacVolumeService.I;
        if (!volume.Available)
        {
            _value.Text = "--";
            _glyph.Text = "🔈";
            return;
        }
        _value.Text = volume.Muted ? "muted" : volume.Volume + "%";
        _glyph.Text = volume.Muted || volume.Volume == 0 ? "🔇" : volume.Volume < 40 ? "🔈" : volume.Volume < 75 ? "🔉" : "🔊";
    }

    public override Control CreateCard()
    {
        var volume = MacVolumeService.I;
        var root = new StackPanel { Spacing = 10, Width = 250 };
        root.Children.Add(MacUi.Text("Output volume", 14, Res("Lb.Text"), FontWeight.SemiBold));

        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 100,
            Value = Math.Max(0, volume.Volume),
            Width = 216,
            IsEnabled = volume.Available
        };
        var label = MacUi.Number(volume.Available ? volume.Volume + "%" : "--", 12, Res("Lb.Text2"));
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != Slider.ValueProperty) return;
            var level = (int)Math.Round(slider.Value);
            volume.Set(level);
            label.Text = level + "%";
            Update();
        };

        var mute = MacUi.Flat("Mute", () =>
        {
            volume.ToggleMute();
            Update();
        });

        root.Children.Add(slider);
        root.Children.Add(MacUi.Row(10, label, mute));
        root.Children.Add(MacUi.Text("Controls the system output volume.", 9.5, Res("Lb.Text3")));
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


