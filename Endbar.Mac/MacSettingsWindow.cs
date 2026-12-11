using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core;
using Endbar.Core.Updates;

namespace Endbar.Mac;

/// <summary>
/// Settings as four short pages (Dock, Behaviour, AI, Widgets) instead of one long scroll:
/// the window used to be a single column of every option we ever added.
/// </summary>
public sealed class MacSettingsWindow : Window
{
    private static MacSettingsWindow? _open;
    private readonly StackPanel _body = new() { Spacing = 14, Margin = new Thickness(22) };
    private readonly StackPanel _pageHost = new();
    private readonly List<(string Key, Func<Control> Build)> _pages = new();
    private string _page = "dock";

    public static MacSettingsWindow CreateForPreview() => new();

    public static void ShowSingleton()
    {
        if (_open is { IsVisible: true })
        {
            _open.Activate();
            return;
        }
        _open = new MacSettingsWindow();
        _open.Closed += (_, _) => _open = null;
        _open.Show();
        _open.Activate();
    }

    private MacSettingsWindow()
    {
        Title = "Endbar Settings";
        Width = 600;
        Height = 660;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = MacTheme.Brush("Lb.Panel");

        _pages.Add(("dock", DockPage));
        _pages.Add(("island", IslandPage));
        _pages.Add(("behaviour", BehaviourPage));
        _pages.Add(("ai", AiPage));
        _pages.Add(("widgets", WidgetsPage));

        var nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(22, 18, 22, 0) };
        foreach (var (key, _) in _pages)
        {
            var button = NavButton(key);
            button.Tag = key;
            nav.Children.Add(button);
        }

        var root = new StackPanel { Spacing = 12 };
        root.Children.Add(nav);
        root.Children.Add(_pageHost);

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(22, 0, 22, 18) };
        footer.Children.Add(MacUi.Flat("Reset dock", () =>
        {
            SettingsStore.Reset();
            Apply();
            Show(_page);
        }));
        footer.Children.Add(MacUi.Flat("Open settings folder", () =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("open", AppPaths.DataDir) { UseShellExecute = false });
            }
            catch { }
        }));
        footer.Children.Add(MacUi.Flat("Quit Endbar", MacTray.Quit));
        root.Children.Add(footer);

        Content = new ScrollViewer { Content = root };
        Show(_page);
    }

    private Button NavButton(string key)
    {
        var button = new Button
        {
            Content = MacUi.Text(char.ToUpperInvariant(key[0]) + key[1..], 12, MacTheme.Brush("Lb.Text2"), FontWeight.Medium),
            Padding = new Thickness(12, 6, 12, 6),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Background = MacTheme.Brush("Lb.Hover")
        };
        button.Click += (_, _) => Show(key);
        return button;
    }

    private void Show(string key)
    {
        _page = key;
        var page = _pages.First(p => p.Key == key);
        _body.Children.Clear();
        _body.Children.Add(page.Build());
        _pageHost.Children.Clear();
        _pageHost.Children.Add(_body);

        // Highlight the active tab.
        if (Content is ScrollViewer { Content: StackPanel root } && root.Children[0] is StackPanel nav)
        {
            foreach (var child in nav.Children.OfType<Button>())
            {
                var active = child.Tag as string == key;
                child.Background = active ? MacUi.Accent(0.9) : MacTheme.Brush("Lb.Hover");
                if (child.Content is TextBlock label)
                    label.Foreground = active ? Brushes.White : MacTheme.Brush("Lb.Text2");
            }
        }
    }

    // ------------------------------------------------------------------ pages

    private Control DockPage()
    {
        var s = SettingsStore.Current;
        var panel = new StackPanel { Spacing = 12 };

        panel.Children.Add(Field("Style", Combo(Enum.GetNames<DockStyle>(), s.Style.ToString(), name =>
        {
            if (Enum.TryParse<DockStyle>(name, out var value)) { s.Style = value; Apply(); }
        })));
        panel.Children.Add(Field("Size", Combo(Enum.GetNames<DockSize>(), s.Size.ToString(), name =>
        {
            if (Enum.TryParse<DockSize>(name, out var value)) { s.Size = value; Apply(); }
        })));
        panel.Children.Add(Field("Edge", Combo(Enum.GetNames<DockEdge>(), s.Edge.ToString(), name =>
        {
            if (Enum.TryParse<DockEdge>(name, out var value)) { s.Edge = value; Apply(); }
        })));

        var accent = new TextBox { Text = s.Accent, Width = 110, FontFamily = FontFamily.Parse("SF Mono, Menlo"), FontSize = 12 };
        accent.LostFocus += (_, _) =>
        {
            s.Accent = string.IsNullOrWhiteSpace(accent.Text) ? "#0A84FF" : accent.Text.Trim();
            Apply();
        };
        var swatches = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        foreach (var (_, color) in MacTheme.Accents)
        {
            var swatch = new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(color),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
            };
            var hex = "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            swatch.PointerPressed += (_, _) => { s.Accent = hex; accent.Text = hex; Apply(); };
            swatches.Children.Add(swatch);
        }
        panel.Children.Add(Field("Accent", MacUi.Row(10, accent, swatches)));

        // One gap control drives both spacing and inner padding: two sliders did the same job.
        panel.Children.Add(SliderRow("Gap", 0, 14, s.Spacing, value =>
        {
            s.Spacing = value;
            s.Padding = Math.Clamp(value, 0, 10);
            Apply();
        }));
        panel.Children.Add(SliderRow("Distance from edge", 0, 40, s.DistanceFromEdge, value =>
        {
            s.DistanceFromEdge = value;
            Apply();
        }));

        return panel;
    }

    private Control IslandPage()
    {
        var s = SettingsStore.Current;
        var panel = new StackPanel { Spacing = 12 };

        panel.Children.Add(Field("Show as", Combo(new[] { "Island", "Dock bar" }, s.Shell == ShellMode.Island ? "Island" : "Dock bar", name =>
        {
            var next = name == "Island" ? ShellMode.Island : ShellMode.Dock;
            if (s.Shell == next) return;
            s.Shell = next;
            SettingsStore.Save();
            MacApp.ApplyShell();
        })));

        panel.Children.Add(MacUi.Text("The island is the Dynamic-Island panel at the top of the screen; the dock bar is the classic edge dock.",
            10.5, MacTheme.Brush("Lb.Text3")));

        panel.Children.Add(SliderRow("Distance from the top", 0, 24, s.IslandGap, value =>
        {
            s.IslandGap = Math.Round(value);
            SettingsStore.Save();
            MacApp.RepositionIsland();
        }));

        panel.Children.Add(Toggle("Volume and battery HUDs", s.IslandHuds, value =>
        {
            s.IslandHuds = value;
            SettingsStore.Save();
        }));

        panel.Children.Add(Toggle("Announce when an AI quota goes down", s.UsageDropAlerts, value =>
        {
            s.UsageDropAlerts = value;
            Island.MacUsageFeed.I.Enabled = value;
            SettingsStore.Save();
        }));

        panel.Children.Add(SliderRow("Smallest change to announce", 0.2, 10, s.UsageDropThreshold, value =>
        {
            s.UsageDropThreshold = Math.Round(value, 1);
            Island.MacUsageFeed.I.Threshold = Math.Max(0.2, s.UsageDropThreshold);
            SettingsStore.Save();
        }));

        return panel;
    }
    private Control BehaviourPage()
    {
        var s = SettingsStore.Current;
        var panel = new StackPanel { Spacing = 12 };

        panel.Children.Add(Toggle("Auto-hide the dock", s.AutoHide, value => { s.AutoHide = value; Apply(); }));
        panel.Children.Add(Toggle("Show app icons in the dock", s.ShowAppIcons, value =>
        {
            s.ShowAppIcons = value;
            Apply();
            Show("behaviour");
        }));

        // Magnification strength only matters while magnification is on.
        panel.Children.Add(Toggle("Magnify tiles on hover", s.Magnification, value =>
        {
            s.Magnification = value;
            Apply();
            Show("behaviour");
        }));
        if (s.Magnification)
            panel.Children.Add(SliderRow("Magnification", 1.0, 1.6, s.MagnifyScale, value => { s.MagnifyScale = value; Apply(); }));

        panel.Children.Add(Toggle("Show seconds in the clock", s.ShowSeconds, value => { s.ShowSeconds = value; Apply(); }));
        panel.Children.Add(Toggle("12-hour clock", s.Hour12, value => { s.Hour12 = value; Apply(); }));
        panel.Children.Add(Toggle("Open at login", MacLoginItem.IsEnabled, value =>
        {
            if (MacLoginItem.Set(value)) MacLoginItem.NotifyLaunchd();
        }));

        return panel;
    }

    private Control AiPage()
    {
        var s = SettingsStore.Current;
        var panel = new StackPanel { Spacing = 12 };

        panel.Children.Add(MacUi.Text("Show AI quota as consumed or as still available:", 11, MacTheme.Brush("Lb.Text3")));
        panel.Children.Add(MacUi.Row(6,
            MeasureOption("Used", AiUsageMeasure.Used, s),
            MeasureOption("Left", AiUsageMeasure.Remaining, s)));

        var updates = UpdateService.I;
        panel.Children.Add(new Border { Height = 6 });
        panel.Children.Add(MacUi.Text("Updates", 13, MacTheme.Brush("Lb.Text"), FontWeight.SemiBold));
        panel.Children.Add(MacUi.Text("Endbar " + updates.Current + " · " + updates.Current.ToString() switch
        {
            _ => updates.State switch
            {
                UpdateState.UpToDate => "up to date",
                UpdateState.Available => "version " + updates.Available!.Version + " available",
                UpdateState.Failed => "check failed",
                _ => "not checked yet"
            }
        }, 11, MacTheme.Brush("Lb.Text3")));

        var source = new TextBox
        {
            Text = s.UpdateManifestUrl,
            Width = 300,
            FontFamily = FontFamily.Parse("SF Mono, Menlo"),
            FontSize = 11,
            Watermark = "latest.json URL override (empty = release default)"
        };
        source.LostFocus += (_, _) => { s.UpdateManifestUrl = (source.Text ?? "").Trim(); SettingsStore.Save(); };
        panel.Children.Add(Field("Source", source));
        panel.Children.Add(MacUi.Flat("Check for updates…", () => MacUpdateWindow.ShowSingleton()));

        return panel;
    }

    private Control WidgetsPage()
    {
        var host = new StackPanel { Spacing = 4 };
        FillWidgets(host);
        return host;
    }

    private void FillWidgets(StackPanel host)
    {
        host.Children.Clear();
        var s = SettingsStore.Current;
        var catalog = MacWidgetRegistry.Catalog.ToDictionary(c => c.Id, c => c);

        var ordered = new List<string>();
        foreach (var instance in s.Widgets)
        {
            if (catalog.ContainsKey(instance.Id) && !ordered.Contains(instance.Id)) ordered.Add(instance.Id);
        }
        var available = catalog.Keys.Where(id => !ordered.Contains(id)).OrderBy(id => catalog[id].Name).ToList();

        for (var i = 0; i < ordered.Count; i++)
        {
            var id = ordered[i];
            var index = i;
            var row = new Grid { Margin = new Thickness(0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var labels = new StackPanel
            {
                Spacing = 0,
                Children =
                {
                    MacUi.Text(catalog[id].Name, 12, MacTheme.Brush("Lb.Text")),
                    MacUi.Text(catalog[id].Category, 10, MacTheme.Brush("Lb.Text3"))
                }
            };
            Grid.SetColumn(labels, 0);
            row.Children.Add(labels);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            actions.Children.Add(Small("▲", () => Move(index, -1)));
            actions.Children.Add(Small("▼", () => Move(index, 1)));
            actions.Children.Add(Small("✕", () =>
            {
                s.Widgets.RemoveAll(w => w.Id == id);
                Apply();
                Show("widgets");
            }));
            Grid.SetColumn(actions, 1);
            row.Children.Add(actions);
            host.Children.Add(row);
        }

        if (available.Count > 0)
        {
            host.Children.Add(new Border { Height = 8 });
            host.Children.Add(MacUi.Text("Add a widget", 11, MacTheme.Brush("Lb.Text3")));
            foreach (var id in available)
            {
                var add = MacUi.Flat("+  " + catalog[id].Name, () =>
                {
                    s.Widgets.Add(new WidgetInstance { Id = id });
                    Apply();
                    Show("widgets");
                }, 11);
                add.HorizontalAlignment = HorizontalAlignment.Left;
                host.Children.Add(add);
            }
        }

        void Move(int from, int delta)
        {
            var target = from + delta;
            if (target < 0 || target >= s.Widgets.Count) return;
            (s.Widgets[from], s.Widgets[target]) = (s.Widgets[target], s.Widgets[from]);
            Apply();
            Show("widgets");
        }
    }

    // ------------------------------------------------------------------ controls

    private Button MeasureOption(string text, AiUsageMeasure mode, AppSettings settings)
    {
        var active = settings.AiUsage == mode;
        var button = new Button
        {
            Content = MacUi.Text(text, 11.5, active ? Brushes.White : MacTheme.Brush("Lb.Text2")),
            Padding = new Thickness(12, 5, 12, 5),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Background = active ? MacUi.Accent(0.9) : MacTheme.Brush("Lb.Hover")
        };
        button.Click += (_, _) =>
        {
            AiMeasure.Set(mode);
            Apply();
            Show("ai");
        };
        return button;
    }

    private static Button Small(string glyph, Action click)
    {
        var button = new Button
        {
            Content = MacUi.Text(glyph, 10.5, MacTheme.Brush("Lb.Text2")),
            Width = 24,
            Height = 22,
            Padding = new Thickness(0),
            Background = MacTheme.Brush("Lb.Hover"),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6)
        };
        button.Click += (_, _) => click();
        return button;
    }

    private static void Apply()
    {
        var s = SettingsStore.Current;
        MacTheme.Apply(s.Style, s.Accent);
        MacRuntime.I.NotifySettingsChanged();
    }

    private static Control Field(string label, Control control)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(140)));
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        var text = MacUi.Text(label, 12, MacTheme.Brush("Lb.Text2"));
        Grid.SetColumn(text, 0);
        Grid.SetColumn(control, 1);
        row.Children.Add(text);
        row.Children.Add(control);
        return row;
    }

    private static Control SliderRow(string label, double min, double max, double value, Action<double> changed)
    {
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, Width = 200 };
        var readout = MacUi.Number(value.ToString("0.#"), 11, MacTheme.Brush("Lb.Text2"));
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != Slider.ValueProperty) return;
            var v = Math.Round(slider.Value, 1);
            readout.Text = v.ToString("0.#");
            changed(v);
        };
        return Field(label, MacUi.Row(8, slider, readout));
    }

    private static CheckBox Toggle(string label, bool value, Action<bool> changed)
    {
        var box = new CheckBox { Content = MacUi.Text(label, 12, MacTheme.Brush("Lb.Text")), IsChecked = value };
        box.IsCheckedChanged += (_, _) => changed(box.IsChecked == true);
        return box;
    }

    private static ComboBox Combo(IEnumerable<string> items, string selected, Action<string> changed)
    {
        var box = new ComboBox
        {
            ItemsSource = items.ToList(),
            SelectedItem = selected,
            Width = 180,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is string name) changed(name);
        };
        return box;
    }
}

