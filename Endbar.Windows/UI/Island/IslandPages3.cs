using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>System: live rings, network, storage and the one-tap toggles.</summary>
public sealed class SystemPage : IIslandPage
{
    private readonly Grid _view;
    private readonly RingGauge _cpu;
    private readonly RingGauge _ram;
    private readonly RingGauge _battery;
    private readonly TextBlock _net;
    private readonly TextBlock _netSpeed;
    private readonly TextBlock _storage;
    private readonly TextBlock _storageDetail;
    private readonly TextBlock _top;
    private readonly StackPanel _toggles;
    private readonly Sparkline _historyChart;

    public string Id => "system";
    public string Title => "System";
    public string Glyph => IslandGlyphs.Gauge;
    public double PreferredHeight => 402;
    public FrameworkElement View => _view;

    public SystemPage()
    {
        _view = new Grid();
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _view.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var rings = new Grid();
        rings.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rings.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rings.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _cpu = new RingGauge { Stroke = 6, FillBrush = IslandPalette.AccentFill, Unit = "CPU" };
        _ram = new RingGauge { Stroke = 6, FillBrush = new SolidColorBrush(Color.FromRgb(0xBF, 0x5A, 0xF2)), Unit = "RAM" };
        _battery = new RingGauge { Stroke = 6, FillBrush = new SolidColorBrush(Color.FromRgb(0x30, 0xD1, 0x58)), Unit = "BAT" };
        rings.Children.Add(RingCell(_cpu, 0));
        rings.Children.Add(RingCell(_ram, 1));
        rings.Children.Add(RingCell(_battery, 2));
        Grid.SetRow(rings, 0);
        _view.Children.Add(rings);

        _historyChart = new Sparkline
        {
            Height = 34,
            Margin = new Thickness(2, 6, 2, 0),
            Stroke = IslandPalette.AccentFill,
            Thickness = 1.4,
            Opacity = 0.9
        };
        Grid.SetRow(_historyChart, 1);
        _view.Children.Add(_historyChart);

        var details = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        details.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        details.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var netCard = IslandPalette.Surface(null, 13, 11);
        var netStack = new StackPanel();
        netCard.Child = netStack;
        var netHead = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var netIcon = IslandGlyphs.Icon(IslandGlyphs.Gauge, 12, IslandPalette.Text2, 1.3);
        netIcon.Margin = new Thickness(0, 0, 6, 0);
        netHead.Children.Add(netIcon);
        netHead.Children.Add(IslandPalette.Section("NETWORK"));
        netStack.Children.Add(netHead);
        _net = IslandPalette.Txt("—", 13, IslandPalette.Text, FontWeights.SemiBold);
        _net.Margin = new Thickness(0, 5, 0, 0);
        netStack.Children.Add(_net);
        _netSpeed = IslandPalette.Txt("", 10, IslandPalette.Text2, FontWeights.Medium);
        netStack.Children.Add(_netSpeed);
        netCard.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(netCard, 0);
        details.Children.Add(netCard);

        var storageCard = IslandPalette.Surface(null, 13, 11);
        var storageStack = new StackPanel();
        storageCard.Child = storageStack;
        var storageHead = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        storageHead.Children.Add(IslandPalette.Section("STORAGE"));
        storageStack.Children.Add(storageHead);
        _storage = IslandPalette.Txt("—", 13, IslandPalette.Text, FontWeights.SemiBold);
        _storage.Margin = new Thickness(0, 5, 0, 0);
        storageStack.Children.Add(_storage);
        _storageDetail = IslandPalette.Txt("", 10, IslandPalette.Text2, FontWeights.Medium);
        storageStack.Children.Add(_storageDetail);
        storageCard.Margin = new Thickness(6, 0, 0, 0);
        Grid.SetColumn(storageCard, 1);
        details.Children.Add(storageCard);

        Grid.SetRow(details, 2);
        _view.Children.Add(details);

        var lower = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var topStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        topStack.Children.Add(IslandPalette.Section("TOP PROCESS"));
        _top = IslandPalette.Txt("—", 11.5, IslandPalette.Text2, FontWeights.Medium);
        _top.Margin = new Thickness(0, 4, 0, 0);
        topStack.Children.Add(_top);
        Grid.SetColumn(topStack, 0);
        lower.Children.Add(topStack);

        _toggles = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        lower.Children.Add(_toggles);
        Grid.SetColumn(_toggles, 1);

        Grid.SetRow(lower, 3);
        _view.Children.Add(lower);

        BuildToggles();
    }

    private static FrameworkElement RingCell(RingGauge ring, int column)
    {
        var host = new Grid { Height = 96 };
        ring.HorizontalAlignment = HorizontalAlignment.Center;
        ring.VerticalAlignment = VerticalAlignment.Center;
        ring.Width = 84;
        ring.Height = 84;
        host.Children.Add(ring);
        Grid.SetColumn(host, column);
        return host;
    }

    private void BuildToggles()
    {
        _toggles.Children.Add(Toggle("DND", "M4 6.4 H16 M4 10 H16 M4 13.6 H16",
            () => AppRuntime.I.Toggles.Dnd, AppRuntime.I.Toggles.SetDnd));
        _toggles.Children.Add(Toggle("Awake", "M11.6 2.4 L5.2 11.2 H9.4 L8.4 17.6 L14.8 8.8 H10.6 Z",
            () => KeepAwake.Active, _ => KeepAwake.Toggle()));
        _toggles.Children.Add(Toggle("Dark", "M12.4 3.2 A7.2 7.2 0 1 0 16.8 12 A5.8 5.8 0 0 1 12.4 3.2 Z",
            () => AppRuntime.I.Toggles.DarkMode, on => AppRuntime.I.Toggles.SetDarkMode(on)));
        _toggles.Children.Add(Toggle("Mute", "M4 8.2 H6.6 L10.4 4.8 V15.2 L6.6 11.8 H4 Z M13 7.4 L17.4 12.6 M17.4 7.4 L13 12.6",
            () => AppRuntime.I.Toggles.Muted, on => AppRuntime.I.Toggles.SetMuted(on)));
    }

    private FrameworkElement Toggle(string label, string glyph, Func<bool> state, Action<bool> set)
    {
        var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var icon = IslandGlyphs.Icon(glyph, 16, IslandPalette.Text2, 1.3);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        content.Children.Add(icon);
        var text = IslandPalette.Txt(label, 8.5, IslandPalette.Text3, FontWeights.SemiBold);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.Margin = new Thickness(0, 3, 0, 0);
        content.Children.Add(text);

        var button = new Border
        {
            Width = 46,
            Height = 52,
            CornerRadius = new CornerRadius(12),
            Background = state() ? IslandPalette.Alpha(Theme.Accent, 0.24) : IslandPalette.Card,
            BorderBrush = state() ? IslandPalette.Alpha(Theme.Accent, 0.5) : IslandPalette.Line,
            BorderThickness = new Thickness(0.7),
            Margin = new Thickness(5, 0, 0, 0),
            Cursor = Cursors.Hand,
            Child = content
        };
        button.Tag = (state, set, icon, text);
        button.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            var on = !state();
            set(on);
            button.Background = on ? IslandPalette.Alpha(Theme.Accent, 0.24) : IslandPalette.Card;
            button.BorderBrush = on ? IslandPalette.Alpha(Theme.Accent, 0.5) : IslandPalette.Line;
            icon.Stroke = on ? IslandPalette.Text : IslandPalette.Text2;
        };
        return button;
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var system = rt.System;
        _cpu.Present(Math.Clamp(system.CpuLoad, 0, 100));
        _ram.Present(Math.Clamp(system.MemPercent, 0, 100));
        var battery = system.Battery;
        _battery.Present(battery.HasBattery ? battery.Percent : 0);

        var net = system.Net;
        _net.Text = net.Online ? (net.IsWifi ? "Wi-Fi" : net.Ethernet ? "Ethernet" : "Online") : "Offline";
        _netSpeed.Text = net.Online ? $"{Fmt(net.Down)}/s down · {Fmt(net.Up)}/s up" : "no connection";

        var drive = system.Drives.FirstOrDefault();
        if (drive != null)
        {
            _storage.Text = Math.Round(drive.Percent) + "% full";
            _storageDetail.Text = Fmt((ulong)drive.Free) + " free of " + Fmt((ulong)drive.Total);
        }
        else
        {
            _storage.Text = "—";
            _storageDetail.Text = "";
        }

        var top = system.TopCpu.Take(3).ToList();
        _top.Text = top.Count == 0
            ? "—"
            : string.Join("\n", top.Select(p => p.Name + " · " + Math.Round(p.CpuPercent) + "%"));
        _historyChart.Values = system.CpuHistory.TakeLast(60).ToArray();
        _historyChart.InvalidateVisual();
    }

    private static string Fmt(ulong bytes)
    {
        if (bytes >= 1_000_000_000) return (bytes / 1_000_000_000.0).ToString("0.0") + " GB";
        if (bytes >= 1_000_000) return (bytes / 1_000_000.0).ToString("0.0") + " MB";
        if (bytes >= 1_000) return (bytes / 1_000.0).ToString("0") + " KB";
        return bytes + " B";
    }

    private static string Fmt(double bytesPerSecond) => Fmt((ulong)Math.Max(0, bytesPerSecond));
}

/// <summary>App launcher: pinned apps first, then everything that is running.</summary>
public sealed class AppsPage : IIslandPage
{
    private readonly ScrollViewer _view;
    private readonly WrapPanel _grid;
    private string _signature = "";

    public string Id => "apps";
    public string Title => "Apps";
    public string Glyph => IslandGlyphs.Grid;
    public double PreferredHeight => 402;
    public FrameworkElement View => _view;

    public AppsPage()
    {
        _grid = new WrapPanel();
        _view = IslandUi.Scroll(_grid);
    }

    public void Activate() => Refresh(AppRuntime.I);
    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        var apps = AppsService.I.Pinned.Concat(AppsService.I.All.Where(a => a.Running && AppsService.I.Pinned.All(p => p.Path != a.Path)))
            .GroupBy(a => a.Path)
            .Select(g => g.First())
            .Take(28)
            .ToList();
        var signature = string.Join("|", apps.Select(a => a.Path));
        if (signature == _signature) return;
        _signature = signature;
        _grid.Children.Clear();
        if (apps.Count == 0)
        {
            var hint = IslandPalette.Txt("Pin apps to the dock and they show up here", 11.5, IslandPalette.Text3);
            hint.Margin = new Thickness(4, 20, 0, 0);
            _grid.Children.Add(hint);
            return;
        }
        foreach (var app in apps)
            _grid.Children.Add(Tile(app));
    }

    private FrameworkElement Tile(StartApp app)
    {
        var stack = new StackPanel { Width = 74 };
        var art = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(10),
            Background = IslandPalette.Card,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        if (app.Icon is { } icon) art.Background = new ImageBrush(icon) { Stretch = Stretch.Uniform };
        stack.Children.Add(art);
        var name = IslandPalette.Txt(app.Name, 9.5, IslandPalette.Text2, FontWeights.Medium);
        name.TextAlignment = TextAlignment.Center;
        name.Margin = new Thickness(0, 5, 0, 0);
        stack.Children.Add(name);

        var border = new Border
        {
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(5, 8, 5, 8),
            Margin = new Thickness(3),
            Background = Brushes.Transparent,
            Child = stack,
            Cursor = Cursors.Hand,
            ToolTip = app.Name
        };
        border.MouseEnter += (_, _) => border.Background = IslandPalette.Hover;
        border.MouseLeave += (_, _) => border.Background = Brushes.Transparent;
        border.MouseLeftButtonUp += (_, e) => { e.Handled = true; StartAppLauncher.Launch(app); };
        return border;
    }
}

/// <summary>"More": the dock's own widget cards, shown inside the island.</summary>
public sealed class WidgetsPage : IIslandPage
{
    private static readonly string[] CardIds =
    {
        "weather", "screen-time", "todos", "currency", "storage", "network", "top-cpu", "top-ram",
        "now-playing-bar", "claude-usage", "opencode-usage", "ai-limits", "day-timeline", "temperature"
    };

    private readonly ScrollViewer _view;
    private readonly StackPanel _list;
    private readonly List<WidgetBase> _widgets = new();
    private bool _built;

    public string Id => "more";
    public string Title => "Widgets";
    public string Glyph => IslandGlyphs.Stack;
    public double PreferredHeight => 402;
    public FrameworkElement View => _view;

    public WidgetsPage()
    {
        _list = new StackPanel();
        _view = IslandUi.Scroll(_list);
    }

    public void Activate()
    {
        if (_built) return;
        _built = true;
        foreach (var id in CardIds)
        {
            try
            {
                var widget = WidgetCatalog.Registry.Create(id);
                var card = widget?.CreateCard();
                if (widget == null || card == null) continue;
                widget.Configure(new Dictionary<string, string>());
                widget.OnTick(AppRuntime.I);
                _widgets.Add(widget);
                var host = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = IslandPalette.Card,
                    BorderBrush = IslandPalette.Line,
                    BorderThickness = new Thickness(0.7),
                    Padding = new Thickness(0),
                    Margin = new Thickness(0, 0, 0, 8),
                    Child = card
                };
                _list.Children.Add(host);
            }
            catch { }
        }
        if (_list.Children.Count == 0)
            _list.Children.Add(IslandPalette.Txt("No widget cards available", 11.5, IslandPalette.Text3));
    }

    public void Deactivate() { }

    public void Refresh(AppRuntime rt)
    {
        foreach (var widget in _widgets)
        {
            try { widget.OnTick(rt); } catch { }
        }
    }
}
