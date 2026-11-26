using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;
using Path = System.Windows.Shapes.Path;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------- shared card parts

/// <summary>Card row with a leading glyph and a switch.</summary>
internal sealed class ToggleRow : Grid
{
    private readonly Border _iconBg;
    private readonly Path _icon;
    private readonly ToggleSwitch _switch;

    public ToggleRow(string glyph, double glyphSize, string label, bool on, Action<bool> changed)
    {
        Height = 40;
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _icon = Sys.Icon(glyph, glyphSize, Sys.Br("Lb.Text2"), 1.15);
        _iconBg = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(7.5),
            Background = Sys.AT("Lb.Text", 0.07),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _icon
        };
        Children.Add(_iconBg);

        var tb = Sys.Txt(label, 12.5, Sys.Br("Lb.Text"), FontWeights.Medium);
        tb.Margin = new Thickness(10, 0, 8, 0);
        Grid.SetColumn(tb, 1);
        Children.Add(tb);

        _switch = new ToggleSwitch(on);
        _switch.VerticalAlignment = VerticalAlignment.Center;
        _switch.Toggled += v =>
        {
            UpdateColors();
            try { changed(v); } catch { }
        };
        Grid.SetColumn(_switch, 2);
        Children.Add(_switch);
        UpdateColors();
    }

    private void UpdateColors()
    {
        bool on = _switch.IsOn;
        var accent = Sys.C("Lb.Accent");
        _iconBg.Background = on ? Ui.A(accent, 0.18) : Sys.AT("Lb.Text", 0.07);
        _icon.Stroke = on ? Sys.Br("Lb.Accent") : Sys.Br("Lb.Text2");
    }
}

/// <summary>iOS-style large slider used by the brightness / volume cards.</summary>
internal sealed class SliderBar : FrameworkElement
{
    private double _value = 50;
    private bool _drag;

    public Brush Fill { get; set; } = Brushes.White;
    public Brush Track { get; set; } = Brushes.Gray;
    public double Radius { get; set; } = 22;
    public event Action<double>? Changed;

    public double Value
    {
        get => _value;
        set { _value = Sys.Clamp(value, 0, 100); InvalidateVisual(); }
    }

    public SliderBar()
    {
        Height = 46;
        Cursor = Cursors.Hand;
        MouseLeftButtonDown += (_, e) =>
        {
            _drag = true;
            CaptureMouse();
            Apply(e.GetPosition(this).X);
        };
        MouseMove += (_, e) =>
        {
            if (_drag) Apply(e.GetPosition(this).X);
        };
        MouseLeftButtonUp += (_, _) =>
        {
            _drag = false;
            ReleaseMouseCapture();
        };
    }

    private void Apply(double x)
    {
        double w = ActualWidth;
        if (w <= 0) return;
        Value = Sys.Clamp(x / w * 100, 0, 100);
        try { Changed?.Invoke(_value); } catch { }
    }

    protected override void OnRender(DrawingContext dc)
    {
        try
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double r = Math.Min(Radius, h / 2);
            dc.DrawRoundedRectangle(Track, null, new Rect(0, 0, w, h), r, r);
            double fw = Math.Max(h, w * _value / 100.0);
            if (_value > 0.5)
                dc.DrawRoundedRectangle(Fill, null, new Rect(0, 0, Math.Min(fw, w), h), r, r);
        }
        catch { }
    }
}

/// <summary>Card row with a leading glyph and two mutually exclusive chips (display mode).</summary>
internal sealed class ChipsRow : Grid
{
    private readonly Border _a;
    private readonly Border _b;
    private readonly TextBlock _at;
    private readonly TextBlock _bt;
    private readonly string _label;

    public ChipsRow(string glyph, double glyphSize, string label, string[] options, int selected, Action<int> changed)
    {
        Height = 40;
        _label = label;
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconBg = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(7.5),
            Background = Sys.AT("Lb.Text", 0.07),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Sys.Icon(glyph, glyphSize, Sys.Br("Lb.Text2"), 1.15)
        };
        Children.Add(iconBg);

        var tb = Sys.Txt(label, 12.5, Sys.Br("Lb.Text"), FontWeights.Medium);
        tb.Margin = new Thickness(10, 0, 8, 0);
        Grid.SetColumn(tb, 1);
        Children.Add(tb);

        _at = Sys.Txt(options[0], 10.5, Sys.Br("Lb.Text2"), FontWeights.SemiBold);
        _bt = Sys.Txt(options[1], 10.5, Sys.Br("Lb.Text2"), FontWeights.SemiBold);
        _a = Chip(_at);
        _b = Chip(_bt);
        var chips = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        chips.Children.Add(_a);
        chips.Children.Add(_b);
        Grid.SetColumn(chips, 2);
        Children.Add(chips);

        _a.MouseLeftButtonUp += (_, _) => Select(0, changed);
        _b.MouseLeftButtonUp += (_, _) => Select(1, changed);
        Paint(selected);
    }

    private static Border Chip(TextBlock text) => new()
    {
        CornerRadius = new CornerRadius(6),
        Padding = new Thickness(8, 3, 8, 3),
        Margin = new Thickness(4, 0, 0, 0),
        Cursor = Cursors.Hand,
        Child = text
    };

    private void Select(int index, Action<int> changed)
    {
        Paint(index);
        try { changed(index); } catch { }
    }

    private void Paint(int index)
    {
        bool onA = index == 0;
        _a.Background = onA ? Sys.Br("Lb.Accent") : Sys.AT("Lb.Text", 0.08);
        _b.Background = onA ? Sys.AT("Lb.Text", 0.08) : Sys.Br("Lb.Accent");
        _at.Foreground = onA ? Brushes.White : Sys.Br("Lb.Text2");
        _bt.Foreground = onA ? Sys.Br("Lb.Text2") : Brushes.White;
        _ = _label;
    }
}

// ---------------------------------------------------------------- quick toggles card

/// <summary>Quick Toggles card: the full switch list.</summary>
public sealed class SysQuickTogglesCard : StackPanel
{
    private readonly StackPanel _list = new();

    public SysQuickTogglesCard()
    {
        Orientation = Orientation.Vertical;
        Width = 330;
        Margin = new Thickness(14);

        var rt = AppRuntime.I;
        var head = new StackPanel();
        head.Children.Add(CardUi.Title("Quick Toggles"));
        head.Children.Add(Sys.Txt("Wi-Fi, devices, focus and power", 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium));
        Children.Add(head);

        var card = CardUi.Card();
        _list.Orientation = Orientation.Vertical;
        card.Child = _list;
        Children.Add(card);
        Children.Add(new Border { Height = 6 });

        bool dnd = false, awake = false;
        try { dnd = rt.Toggles.Dnd; awake = rt.Toggles.KeepAwake; } catch { }
        var store = SysStore.I;

        AddRow(SysIcons.Wifi, 13, "Wi-Fi", store.Wifi, v => store.Set("wifi", v));
        AddRow(SysIcons.Bluetooth, 12, "Bluetooth", store.Bluetooth, v => store.Set("bluetooth", v));
        AddRow(SysIcons.Link, 13, "Hotspot", store.Hotspot, v => store.Set("hotspot", v));
        AddRow(SysIcons.Plane, 12, "Airplane mode", store.Airplane, v => store.Set("airplane", v));
        AddRow(SysIcons.Moon, 12, "Night light", store.NightLight, v => store.Set("nightlight", v));
        AddRow(SysIcons.Mic, 12, "Microphone", store.Microphone, v => store.Set("microphone", v));
        AddRow(SysIcons.Camera, 13, "Camera", store.Camera, v => store.Set("camera", v));
        AddRow(SysIcons.Bolt, 11, "Keep awake", awake, v =>
        {
            try { AppRuntime.I.Toggles.SetKeepAwake(v); } catch { }
        });
        AddRow(SysIcons.Monitor, 13, "Desktop icons", store.DesktopIcons, v => store.Set("desktop", v));
        AddChips(SysIcons.DotCircle, 11, "Display mode", new[] { "Main", "Extend" },
            store.DisplayMode == "extend" ? 1 : 0, v => store.DisplayMode = v == 0 ? "main" : "extend");
        AddRow(SysIcons.Leaf, 12, "Energy saver", store.EnergySaver, v => store.Set("energy", v));
        AddRow(SysIcons.Bell, 12, "Do not disturb", dnd, v =>
        {
            try { AppRuntime.I.Toggles.SetDnd(v); } catch { }
        });
    }

    private void AddRow(string glyph, double size, string label, bool on, Action<bool> changed)
    {
        if (_list.Children.Count > 0)
            _list.Children.Add(new Border { Height = 1, Background = Sys.Br("Lb.Line"), Margin = new Thickness(36, 0, 0, 0) });
        _list.Children.Add(new ToggleRow(glyph, size, label, on, changed));
    }

    private void AddChips(string glyph, double size, string label, string[] options, int selected, Action<int> changed)
    {
        if (_list.Children.Count > 0)
            _list.Children.Add(new Border { Height = 1, Background = Sys.Br("Lb.Line"), Margin = new Thickness(36, 0, 0, 0) });
        _list.Children.Add(new ChipsRow(glyph, size, label, options, selected, changed));
    }
}

// ---------------------------------------------------------------- bluetooth card

/// <summary>Bluetooth card: master switch plus paired devices and their batteries.</summary>
public sealed class SysBluetoothCard : StackPanel
{
    private readonly StackPanel _devices = new();

    public SysBluetoothCard()
    {
        Orientation = Orientation.Vertical;
        Width = 310;
        Margin = new Thickness(14);

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel();
        titles.Children.Add(CardUi.Title("Bluetooth"));
        titles.Children.Add(Sys.Txt(SysSamples.Devices.Length + " paired devices", 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium));
        head.Children.Add(titles);
        var toggle = new ToggleSwitch(SysStore.I.Bluetooth) { VerticalAlignment = VerticalAlignment.Center };
        toggle.Toggled += v =>
        {
            SysStore.I.Set("bluetooth", v);
            foreach (UIElement child in _devices.Children) child.Opacity = v ? 1 : 0.4;
        };
        Grid.SetColumn(toggle, 1);
        head.Children.Add(toggle);
        Children.Add(head);

        Children.Add(new Border { Height = 8 });
        Children.Add(Sys.Txt("PAIRED DEVICES", 10, Sys.Br("Lb.Text3"), FontWeights.SemiBold));
        Children.Add(new Border { Height = 4 });

        _devices.Orientation = Orientation.Vertical;
        foreach (var d in SysSamples.Devices)
        {
            if (_devices.Children.Count > 0)
                _devices.Children.Add(new Border { Height = 1, Background = Sys.Br("Lb.Line"), Margin = new Thickness(38, 0, 0, 0) });
            _devices.Children.Add(DeviceRow(d));
        }
        var card = CardUi.Card();
        card.Child = _devices;
        Children.Add(card);

        Children.Add(new Border { Height = 10 });
        var footer = Sys.Txt("Bluetooth device settings…", 11.5, Sys.Br("Lb.Accent"), FontWeights.Medium);
        footer.Margin = new Thickness(2, 0, 0, 0);
        Children.Add(footer);
    }

    private static FrameworkElement DeviceRow(SysBtDevice d)
    {
        var g = new Grid { Height = 46 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(8),
            Background = Sys.AT("Lb.Text", 0.07),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Sys.Icon(SysIcons.Bluetooth, 13, Sys.Br("Lb.Text2"), 1.15)
        };
        g.Children.Add(icon);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 8, 0) };
        var name = Sys.Txt(d.Name, 12.5, Sys.Br("Lb.Text"), FontWeights.Medium);
        var kind = Sys.Txt((d.Connected ? "Connected · " : "") + d.Kind, 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium);
        col.Children.Add(name);
        col.Children.Add(kind);
        Grid.SetColumn(col, 1);
        g.Children.Add(col);

        var battery = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        var pct = Sys.Num(d.Battery + "%", 12, d.Battery <= 20 ? Sys.Br("Lb.Red") : Sys.Br("Lb.Text"), 14);
        pct.TextAlignment = TextAlignment.Right;
        battery.Children.Add(pct);
        battery.Children.Add(new MiniBar
        {
            Width = 34,
            Height = 3.5,
            Value = d.Battery,
            Radius = 1.75,
            FillBrush = d.Battery <= 20 ? Sys.Br("Lb.Red") : Sys.Br("Lb.Green"),
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(battery, 2);
        g.Children.Add(battery);
        return g;
    }
}

// ---------------------------------------------------------------- slider card

/// <summary>Brightness / volume card with an iOS-style slider.</summary>
public sealed class SysSliderCard : StackPanel
{
    private readonly TextBlock _value;

    public SysSliderCard(string title, bool isBrightness)
    {
        Orientation = Orientation.Vertical;
        Width = 310;
        Margin = new Thickness(14);

        var rt = AppRuntime.I;
        int initial = 50;
        try { initial = isBrightness ? (rt.Toggles.Brightness ?? 70) : rt.Toggles.Volume; } catch { }

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var glyph = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(9),
            Background = Sys.AT("Lb.Text", 0.07),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Sys.Icon(isBrightness ? SysIcons.Sun : SysIcons.Speaker, 15,
                isBrightness ? Sys.Br("Lb.Text2") : Sys.Br("Lb.Text2"), 1.2)
        };
        head.Children.Add(glyph);

        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        titles.Children.Add(CardUi.Title(title));
        titles.Children.Add(Sys.Txt(isBrightness ? "Display brightness" : "Output volume", 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium));
        Grid.SetColumn(titles, 1);
        head.Children.Add(titles);

        _value = Sys.Num(initial + "%", 20, Sys.Br("Lb.Text"), 22);
        _value.TextAlignment = TextAlignment.Right;
        _value.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_value, 2);
        head.Children.Add(_value);
        Children.Add(head);

        Children.Add(new Border { Height = 14 });

        var slider = new SliderBar
        {
            Value = initial,
            Fill = Sys.Br("Lb.Text"),
            Track = Sys.Br("Lb.Track"),
            Radius = 23
        };
        slider.Changed += v =>
        {
            int iv = (int)Math.Round(v);
            _value.Text = iv + "%";
            try
            {
                if (isBrightness) AppRuntime.I.Toggles.SetBrightness(iv);
                else AppRuntime.I.Toggles.SetVolume(iv);
            }
            catch { }
        };
        Children.Add(slider);

        Children.Add(new Border { Height = 12 });

        var options = CardUi.Card();
        var opts = new StackPanel();
        if (isBrightness)
        {
            opts.Children.Add(new ToggleRow(SysIcons.Sun, 13, "Auto-brightness", true, _ => { }));
        }
        else
        {
            opts.Children.Add(new ToggleRow(SysIcons.Speaker, 13, "Mute", false, v =>
            {
                try { AppRuntime.I.Toggles.SetMuted(v); } catch { }
            }));
        }
        options.Child = opts;
        Children.Add(options);

        Children.Add(new Border { Height = 10 });
        Children.Add(Sys.Txt(isBrightness ? "Drag to change display brightness." : "Drag to change the output volume.",
            10.5, Sys.Br("Lb.Text3"), FontWeights.Medium));
    }
}

// ---------------------------------------------------------------- notifications card

/// <summary>Notifications card: recent notifications with a clear-all action.</summary>
public sealed class SysNotificationsCard : StackPanel
{
    private readonly StackPanel _list = new();

    public SysNotificationsCard()
    {
        Orientation = Orientation.Vertical;
        Width = 330;
        Margin = new Thickness(14);

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel();
        titles.Children.Add(CardUi.Title("Notifications"));
        titles.Children.Add(Sys.Txt("Today", 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium));
        head.Children.Add(titles);

        var clear = Sys.Txt("Clear all", 11.5, Sys.Br("Lb.Accent"), FontWeights.Medium);
        clear.Cursor = Cursors.Hand;
        clear.VerticalAlignment = VerticalAlignment.Center;
        clear.MouseLeftButtonUp += (_, _) =>
        {
            _list.Children.Clear();
            _list.Children.Add(new TextBlock
            {
                Text = "You're all caught up.",
                FontSize = 12,
                Margin = new Thickness(8, 16, 8, 16),
                Foreground = Sys.Br("Lb.Text3")
            });
        };
        Grid.SetColumn(clear, 1);
        head.Children.Add(clear);
        Children.Add(head);

        Children.Add(new Border { Height = 10 });

        _list.Orientation = Orientation.Vertical;
        foreach (var n in SysSamples.Notices)
        {
            if (_list.Children.Count > 0)
                _list.Children.Add(new Border { Height = 1, Background = Sys.Br("Lb.Line"), Margin = new Thickness(44, 0, 0, 0) });
            _list.Children.Add(NoticeRow(n));
        }
        var card = CardUi.Card();
        card.Child = _list;
        Children.Add(card);

        Children.Add(new Border { Height = 10 });
        Children.Add(Sys.Txt("Notification settings…", 11.5, Sys.Br("Lb.Accent"), FontWeights.Medium));
    }

    private static FrameworkElement NoticeRow(SysNotice n)
    {
        var g = new Grid { MinHeight = 54, Margin = new Thickness(0, 4, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(n.Color),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
            Child = new TextBlock
            {
                Text = n.App.Length > 0 ? n.App[..1] : "?",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        g.Children.Add(icon);

        var col = new StackPanel { Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(Sys.Txt(n.App, 10.5, Sys.Br("Lb.Text3"), FontWeights.SemiBold));
        col.Children.Add(top);
        col.Children.Add(Sys.Txt(n.Title, 12.5, Sys.Br("Lb.Text"), FontWeights.Medium));
        var body = Sys.Txt(n.Body, 11.5, Sys.Br("Lb.Text2"), FontWeights.Normal);
        body.TextTrimming = TextTrimming.CharacterEllipsis;
        body.MaxWidth = 210;
        col.Children.Add(body);
        Grid.SetColumn(col, 1);
        g.Children.Add(col);

        var time = Sys.Txt(n.Time, 10.5, Sys.Br("Lb.Text3"), FontWeights.Medium);
        time.VerticalAlignment = VerticalAlignment.Top;
        time.Margin = new Thickness(0, 3, 0, 0);
        Grid.SetColumn(time, 2);
        g.Children.Add(time);
        return g;
    }
}
/// <summary>Live process ranking opened from the CPU and RAM tiles.</summary>
public sealed class SysProcessUsageCard : StackPanel
{
    private readonly bool _useCpu;
    private readonly TextBlock[] _names = new TextBlock[10];
    private readonly TextBlock[] _values = new TextBlock[10];
    private readonly System.Windows.Threading.DispatcherTimer _timer =
        new() { Interval = TimeSpan.FromSeconds(1) };

    public SysProcessUsageCard(bool useCpu)
    {
        _useCpu = useCpu;
        Orientation = Orientation.Vertical;
        Width = 330;
        Margin = new Thickness(14);
        Children.Add(CardUi.Title(useCpu ? "Top CPU processes" : "Top memory processes"));
        Children.Add(Sys.Txt(useCpu ? "Current processor load" : "Working set", 10.5,
            Sys.Br("Lb.Text3"), FontWeights.Medium));
        Children.Add(CardUi.Divider());

        for (int i = 0; i < _names.Length; i++)
        {
            var row = new Grid { Height = 28 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _names[i] = Sys.Txt("Sampling…", 11, Sys.Br("Lb.Text"), FontWeights.Medium);
            _names[i].TextTrimming = TextTrimming.CharacterEllipsis;
            row.Children.Add(_names[i]);
            _values[i] = Sys.Num("", 10.5, Sys.Br("Lb.Text2"), 12);
            _values[i].TextAlignment = TextAlignment.Right;
            Grid.SetColumn(_values[i], 1);
            row.Children.Add(_values[i]);
            Children.Add(row);
        }

        Refresh();
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        Unloaded += (_, _) => _timer.Stop();
    }

    private void Refresh()
    {
        try
        {
            var monitor = AppRuntime.I.System;
            monitor.SampleProcesses();
            var list = _useCpu ? monitor.TopCpu : monitor.TopMem;
            for (int i = 0; i < _names.Length; i++)
            {
                if (i >= list.Count)
                {
                    _names[i].Text = i == 0 ? "No process data yet" : "";
                    _values[i].Text = "";
                    continue;
                }

                var process = list[i];
                _names[i].Text = process.Name;
                _values[i].Text = _useCpu
                    ? process.CpuPercent.ToString("0.0") + "%"
                    : Fmt.Bytes(process.MemBytes);
            }
        }
        catch { }
    }
}
