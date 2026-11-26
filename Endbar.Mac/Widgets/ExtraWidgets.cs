using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Endbar.Core;
using Endbar.UI.Widgets; // WeatherService

namespace Endbar.Mac.Widgets;

// ------------------------------------------------------------------ app launcher

/// <summary>Pinned or recent applications, with real bundle icons extracted by sips.</summary>
public sealed class AppsWidget : MacWidget
{
    private readonly StackPanel _row = new() { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
    private int _iconCount = 3;

    public override string Id => "apps";
    public override string Category => "apps";
    public override string DisplayName => "Apps";
    public override double Aspect => 2.6;

    public AppsWidget()
    {
        Content = new Border { Child = _row, Padding = new Thickness(4, 0, 4, 0) };
        Rebuild();
    }

    public override void OnTick(MacRuntime rt)
    {
        MacAppsService.I.Refresh();
        if (_row.Children.Count == 0) Rebuild();
    }

    private void Rebuild()
    {
        var apps = MacAppsService.I.Apps;
        if (apps.Count == 0)
        {
            _row.Children.Clear();
            _row.Children.Add(MacUi.Text("Apps", 10, Res("Lb.Text3")));
            return;
        }

        var pinned = SettingsStore.Current.Pinned.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var chosen = pinned.Count > 0
            ? apps.Where(a => pinned.Contains(a.Name)).ToList()
            : apps.Take(_iconCount).ToList();
        if (chosen.Count == 0) chosen = apps.Take(_iconCount).ToList();

        _row.Children.Clear();
        foreach (var app in chosen)
        {
            var icon = new Image { Width = 26, Height = 26, Stretch = Stretch.Uniform };
            try
            {
                if (app.IconPath.Length > 0) icon.Source = new Bitmap(app.IconPath);
            }
            catch { }

            var slot = new Border
            {
                Width = 32,
                Height = 32,
                CornerRadius = new CornerRadius(7),
                Child = icon,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
            };
            ToolTip.SetTip(slot, app.Name);
            slot.PointerEntered += (_, _) => slot.Background = Res("Lb.Hover");
            slot.PointerExited += (_, _) => slot.Background = Brushes.Transparent;
            slot.PointerPressed += (_, _) => MacAppsService.Launch(app);
            _row.Children.Add(slot);
        }
        _iconCount = Math.Clamp(_iconCount, 1, 5);
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 420 };
        root.Children.Add(MacUi.Text("Applications", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var grid = new WrapPanel { Orientation = Orientation.Horizontal };
        root.Children.Add(new ScrollViewer { Content = grid, MaxHeight = 320 });

        void Build()
        {
            grid.Children.Clear();
            MacAppsService.I.Refresh(force: true);
            foreach (var app in MacAppsService.I.Apps)
            {
                var icon = new Image { Width = 34, Height = 34, Stretch = Stretch.Uniform };
                try
                {
                    if (app.IconPath.Length > 0) icon.Source = new Bitmap(app.IconPath);
                }
                catch { }
                var label = MacUi.Text(app.Name, 9.5, Res("Lb.Text2"), align: TextAlignment.Center);
                label.MaxWidth = 74;
                var tile = new Border
                {
                    Width = 82,
                    Height = 64,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(3),
                    Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                    Child = new StackPanel { Spacing = 3, Children = { icon, label } }
                };
                ToolTip.SetTip(tile, app.Path);
                tile.PointerEntered += (_, _) => tile.Background = Res("Lb.Hover");
                tile.PointerExited += (_, _) => tile.Background = Brushes.Transparent;
                tile.PointerPressed += (_, _) => MacAppsService.Launch(app);
                grid.Children.Add(tile);
            }
            if (grid.Children.Count == 0)
                grid.Children.Add(MacUi.Text("No applications found in /Applications.", 11, Res("Lb.Text3")));
        }

        Build();
        root.Children.Add(MacUi.Row(8, MacUi.Flat("Rescan", Build),
            MacUi.Text(MacAppsService.I.Apps.Count + " apps", 10, Res("Lb.Text3"))));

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

// ------------------------------------------------------------------ system extras

/// <summary>Boot volume usage.</summary>
public sealed class StorageWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;
    private readonly Meter _meter;

    public override string Id => "storage";
    public override string Category => "system";
    public override string DisplayName => "Storage";
    public override double Aspect => 1.95;

    public StorageWidget()
    {
        _value = MacUi.Number("--", 13, Res("Lb.Text"));
        _sub = MacUi.Text("storage", 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.FromHex("#FF9F0A") };
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_sub);
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var deep = MacSystemDeepService.I;
        if (deep.DiskTotalGb <= 0)
        {
            _value.Text = "--";
            _sub.Text = "storage";
            return;
        }
        _value.Text = Math.Round(deep.DiskPercent) + "%";
        _sub.Text = $"{deep.DiskUsedGb:0} / {deep.DiskTotalGb:0} GB";
        _meter.Value = deep.DiskPercent;
    }
}

/// <summary>Busiest process by CPU.</summary>
public sealed class TopCpuWidget : MacWidget
{
    private readonly TextBlock _name;
    private readonly TextBlock _value;

    public override string Id => "top-cpu";
    public override string Category => "system";
    public override string DisplayName => "Top CPU";
    public override double Aspect => 2.1;

    public TopCpuWidget()
    {
        _value = MacUi.Number("--", 12.5, Res("Lb.Text"));
        _name = MacUi.Text("top cpu", 8.2, Res("Lb.Text3"));
        _name.MaxWidth = 80;
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_name);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var top = MacSystemDeepService.I.TopCpu.FirstOrDefault();
        _value.Text = top is null ? "--" : Math.Round(top.Cpu) + "%";
        _name.Text = top?.Command ?? "top cpu";
    }

    public override Control CreateCard() => ProcessCard("Heaviest processes (CPU)", byCpu: true);
    internal static Control ProcessCard(string title, bool byCpu) => ProcessCardFactory.Build(title, byCpu);
}

/// <summary>Busiest process by memory.</summary>
public sealed class TopRamWidget : MacWidget
{
    private readonly TextBlock _name;
    private readonly TextBlock _value;

    public override string Id => "top-ram";
    public override string Category => "system";
    public override string DisplayName => "Top Memory";
    public override double Aspect => 2.1;

    public TopRamWidget()
    {
        _value = MacUi.Number("--", 12.5, Res("Lb.Text"));
        _name = MacUi.Text("top memory", 8.2, Res("Lb.Text3"));
        _name.MaxWidth = 80;
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_name);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var top = MacSystemDeepService.I.TopMemory.FirstOrDefault();
        _value.Text = top is null ? "--" : Math.Round(top.MemoryMb) + " MB";
        _name.Text = top?.Command ?? "top memory";
    }

    public override Control CreateCard() => ProcessCardFactory.Build("Heaviest processes (memory)", byCpu: false);
}

internal static class ProcessCardFactory
{
    public static Control Build(string title, bool byCpu)
    {
        var root = new StackPanel { Spacing = 8, Width = 320 };
        root.Children.Add(MacUi.Text(title, 14, MacTheme.Brush("Lb.Text"), FontWeight.SemiBold));
        var list = new StackPanel { Spacing = 4 };
        root.Children.Add(list);

        void Fill()
        {
            list.Children.Clear();
            var rows = byCpu ? MacSystemDeepService.I.TopCpu : MacSystemDeepService.I.TopMemory;
            if (rows.Count == 0)
            {
                list.Children.Add(MacUi.Text("No samples yet.", 11, MacTheme.Brush("Lb.Text3")));
                return;
            }
            foreach (var row in rows)
            {
                var value = byCpu ? row.Cpu.ToString("0.#") + "%" : row.MemoryMb.ToString("0") + " MB";
                list.Children.Add(MacUi.Row(10,
                    MacUi.Text(row.Command, 11, MacTheme.Brush("Lb.Text2")),
                    MacUi.Number(value, 11, MacTheme.Brush("Lb.Text"))));
            }
        }

        Fill();
        root.Children.Add(MacUi.Flat("Refresh", () => { MacSystemDeepService.I.PollProcesses(); Fill(); }));
        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(14),
            Background = MacTheme.Brush("Lb.Panel"),
            BorderBrush = MacTheme.Brush("Lb.Line"),
            BorderThickness = new Thickness(1),
            Child = root
        };
    }
}

/// <summary>Thermal throttling: 100% means the CPU is running unthrottled.</summary>
public sealed class ThermalWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public override string Id => "thermal";
    public override string Category => "system";
    public override string DisplayName => "Thermal";
    public override double Aspect => 2.0;

    public ThermalWidget()
    {
        _value = MacUi.Number("--", 13, Res("Lb.Text"));
        _sub = MacUi.Text("thermal", 8.2, Res("Lb.Text3"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_sub);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var limit = MacSystemDeepService.I.ThermalLimit;
        if (limit < 0)
        {
            _value.Text = "--";
            _sub.Text = "thermal";
            return;
        }
        _value.Text = limit + "%";
        _sub.Text = limit >= 100 ? "no throttling" : "throttled";
        _value.Foreground = limit >= 100 ? Res("Lb.Text") : MacUi.FromHex("#FF9F0A");
    }
}

/// <summary>Trash size, with an empty action.</summary>
public sealed class TrashWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public override string Id => "trash";
    public override string Category => "files";
    public override string DisplayName => "Trash";
    public override double Aspect => 1.85;

    public TrashWidget()
    {
        _value = MacUi.Text("🗑", 15, Res("Lb.Text"));
        _sub = MacUi.Text("empty", 8.4, Res("Lb.Text3"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_sub);
        Content = new Border { Child = stack, Padding = new Thickness(6, 0, 6, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var deep = MacSystemDeepService.I;
        _sub.Text = deep.TrashItems == 0 ? "empty" : deep.TrashItems + " items";
    }

    public override Control CreateCard()
    {
        var deep = MacSystemDeepService.I;
        var root = new StackPanel { Spacing = 10, Width = 260 };
        root.Children.Add(MacUi.Text("Trash", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var status = MacUi.Text(deep.TrashItems == 0
            ? "The Trash is empty."
            : $"{deep.TrashItems} items · {deep.TrashMb:0.#} MB", 11, Res("Lb.Text3"));
        root.Children.Add(status);

        var empty = MacUi.Flat("Empty Trash", () =>
        {
            try
            {
                var trash = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".Trash");
                foreach (var entry in Directory.EnumerateFileSystemEntries(trash))
                {
                    try
                    {
                        if (Directory.Exists(entry)) Directory.Delete(entry, true);
                        else File.Delete(entry);
                    }
                    catch { }
                }
            }
            catch { }
            MacSystemDeepService.I.PollFolders();
            status.Text = MacSystemDeepService.I.TrashItems == 0
                ? "The Trash is empty."
                : $"{MacSystemDeepService.I.TrashItems} items · {MacSystemDeepService.I.TrashMb:0.#} MB";
            Update();
        });

        var open = MacUi.Flat("Open in Finder", () =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("open",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".Trash")) { UseShellExecute = false });
            }
            catch { }
        });

        root.Children.Add(MacUi.Row(8, empty, open));
        root.Children.Add(MacUi.Text("Deletes are permanent; macOS does not keep a second copy.", 9.5, Res("Lb.Text3")));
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

/// <summary>Downloads folder quick access.</summary>
public sealed class DownloadsWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public override string Id => "downloads";
    public override string Category => "files";
    public override string DisplayName => "Downloads";
    public override double Aspect => 2.1;

    public DownloadsWidget()
    {
        _value = MacUi.Text("⬇", 14, Res("Lb.Text"));
        _sub = MacUi.Text("downloads", 8.2, Res("Lb.Text3"));
        Content = new Border { Child = MacUi.Row(6, _value, _sub), Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var count = MacSystemDeepService.I.DownloadCount;
        _sub.Text = count == 0 ? "empty" : count + " items";
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 260 };
        root.Children.Add(MacUi.Text("Downloads", 14, Res("Lb.Text"), FontWeight.SemiBold));
        root.Children.Add(MacUi.Text($"{MacSystemDeepService.I.DownloadCount} items in ~/Downloads", 11, Res("Lb.Text3")));
        root.Children.Add(MacUi.Flat("Open in Finder", () =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("open",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")) { UseShellExecute = false });
            }
            catch { }
        }));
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

/// <summary>One-click screenshot into ~/Desktop.</summary>
public sealed class ScreenshotWidget : MacWidget
{
    private readonly TextBlock _status;

    public override string Id => "screenshot";
    public override string Category => "system";
    public override string DisplayName => "Screenshot";
    public override double Aspect => 1.8;

    public ScreenshotWidget()
    {
        _status = MacUi.Text("⌘⇧4", 13, Res("Lb.Text"));
        Content = new Border { Child = _status, Padding = new Thickness(7, 0, 7, 0) };
    }

    public override Control CreateCard()
    {
        var root = new StackPanel { Spacing = 10, Width = 260 };
        root.Children.Add(MacUi.Text("Screenshot", 14, Res("Lb.Text"), FontWeight.SemiBold));
        var status = MacUi.Text("Captures the screen to ~/Desktop instantly.", 11, Res("Lb.Text3"));
        root.Children.Add(status);
        root.Children.Add(MacUi.Flat("Capture now", () =>
        {
            var path = MacSystemDeepService.Screenshot();
            status.Text = path.Length > 0 ? "Saved " + Path.GetFileName(path) : "Capture failed.";
        }));
        root.Children.Add(MacUi.Text("For a selection, press ⌘⇧4; Endbar's capture is full-screen.", 9.5, Res("Lb.Text3")));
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

// ------------------------------------------------------------------ progress clocks

/// <summary>Day / month / year progress, mirroring the Windows progress widgets.</summary>
public abstract class ProgressWidget : MacWidget
{
    private readonly TextBlock _value;
    private readonly TextBlock _caption;
    private readonly Meter _meter;

    protected abstract string Caption { get; }
    protected abstract double Percent(DateTime now);

    public override string Category => "time";
    public override double Aspect => 1.7;

    protected ProgressWidget()
    {
        _value = MacUi.Number("--%", 13, Res("Lb.Text"));
        _caption = MacUi.Text(Caption, 8.2, Res("Lb.Text3"));
        _meter = new Meter { Height = 3, Radius = 1.5, FillBrush = MacUi.Accent() };
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_value);
        stack.Children.Add(_meter);
        stack.Children.Add(_caption);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var value = Percent(MacRuntime.I.Now);
        _value.Text = Math.Round(value) + "%";
        _meter.Value = value;
    }
}

public sealed class DayProgressWidget : ProgressWidget
{
    public override string Id => "day-progress";
    public override string DisplayName => "Day Progress";
    protected override string Caption => "of today";
    protected override double Percent(DateTime now) => now.TimeOfDay.TotalSeconds / 86400.0 * 100;
}

public sealed class MonthProgressWidget : ProgressWidget
{
    public override string Id => "month-progress";
    public override string DisplayName => "Month Progress";
    protected override string Caption => "of month";
    protected override double Percent(DateTime now)
    {
        var days = DateTime.DaysInMonth(now.Year, now.Month);
        return (now.Day - 1 + now.TimeOfDay.TotalSeconds / 86400.0) / days * 100;
    }
}

public sealed class YearProgressWidget : ProgressWidget
{
    public override string Id => "year-progress";
    public override string DisplayName => "Year Progress";
    protected override string Caption => "of year";
    protected override double Percent(DateTime now)
    {
        var start = new DateTime(now.Year, 1, 1);
        var total = (new DateTime(now.Year + 1, 1, 1) - start).TotalDays;
        return (now - start).TotalDays / total * 100;
    }
}

// ------------------------------------------------------------------ clock extras

/// <summary>Date tile, for docks that want the date without the time.</summary>
public sealed class DateTileWidget : MacWidget
{
    private readonly TextBlock _day;
    private readonly TextBlock _date;

    public override string Id => "dock-date";
    public override string Category => "time";
    public override string DisplayName => "Date";
    public override double Aspect => 1.55;

    public DateTileWidget()
    {
        _day = MacUi.Text("--", 12.5, Res("Lb.Text"), FontWeight.SemiBold);
        _date = MacUi.Text("", 8.6, Res("Lb.Text3"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(_day);
        stack.Children.Add(_date);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var now = MacRuntime.I.Now;
        _day.Text = now.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);
        _date.Text = now.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
    }
}

/// <summary>Day-of-month number, like a calendar page.</summary>
public sealed class DayNumberWidget : MacWidget
{
    private readonly TextBlock _number;
    private readonly TextBlock _month;

    public override string Id => "day-number";
    public override string Category => "time";
    public override string DisplayName => "Day Number";
    public override double Aspect => 1.45;

    public DayNumberWidget()
    {
        _number = MacUi.Number("--", 16, Res("Lb.Text"));
        _month = MacUi.Text("", 8.2, Res("Lb.Text3"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(_number);
        stack.Children.Add(_month);
        Content = new Border { Child = stack, Padding = new Thickness(6, 0, 6, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var now = MacRuntime.I.Now;
        _number.Text = now.Day.ToString();
        _month.Text = now.ToString("MMM", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();
    }
}

// ------------------------------------------------------------------ weather extras

/// <summary>Sunrise and sunset from the weather feed.</summary>
public sealed class SunriseWidget : MacWidget
{
    private readonly TextBlock _rise;
    private readonly TextBlock _set;

    public override string Id => "sunrise";
    public override string Category => "system";
    public override string DisplayName => "Sunrise";
    public override double Aspect => 1.85;

    public SunriseWidget()
    {
        _rise = MacUi.Text("↑ --:--", 10.5, Res("Lb.Text"));
        _set = MacUi.Text("↓ --:--", 10.5, Res("Lb.Text2"));
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(_rise);
        stack.Children.Add(_set);
        Content = new Border { Child = stack, Padding = new Thickness(7, 0, 7, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var weather = WeatherService.I;
        _rise.Text = weather.IsLive ? "↑ " + weather.Sunrise.ToString("HH:mm") : "↑ --:--";
        _set.Text = weather.IsLive ? "↓ " + weather.Sunset.ToString("HH:mm") : "↓ --:--";
    }
}

/// <summary>Seven-day forecast as small bars.</summary>
public sealed class SevenDayWidget : MacWidget
{
    private readonly StackPanel _columns = new() { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };

    public override string Id => "seven-days";
    public override string Category => "system";
    public override string DisplayName => "7-Day Forecast";
    public override double Aspect => 2.9;

    public SevenDayWidget()
    {
        Content = new Border { Child = _columns, Padding = new Thickness(6, 0, 6, 0) };
        Update();
    }

    public override void OnTick(MacRuntime rt) => Update();

    private void Update()
    {
        var weather = WeatherService.I;
        _columns.Children.Clear();
        if (!weather.IsLive || weather.Days.Count == 0)
        {
            _columns.Children.Add(MacUi.Text("no forecast", 9, Res("Lb.Text3")));
            return;
        }

        var days = weather.Days.Take(5).ToList();
        var high = days.Max(d => d.HighC);
        var low = days.Min(d => d.LowC);
        foreach (var day in days)
        {
            var glyph = MacUi.Text(WeatherWidget.Glyph(day.Code, true), 11, Res("Lb.Text"), align: TextAlignment.Center);
            var bar = new Meter
            {
                Height = 3,
                Radius = 1.5,
                Width = 26,
                Value = high - low <= 0 ? 50 : (day.HighC - low) / (high - low) * 100,
                FillBrush = MacUi.Accent()
            };
            var label = MacUi.Text(day.Date.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture),
                7.6, Res("Lb.Text3"), align: TextAlignment.Center);
            var column = new StackPanel { Spacing = 2, Children = { glyph, bar, label } };
            _columns.Children.Add(column);
        }
    }
}



