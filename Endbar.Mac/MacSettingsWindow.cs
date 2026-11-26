using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Endbar.Core;

namespace Endbar.Mac;

/// <summary>Settings for the macOS dock: style, size, edge, behaviour, widget order.</summary>
public sealed class MacSettingsWindow : Window
{
    private readonly StackPanel _widgetList = new();
    private static MacSettingsWindow? _open;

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

    public static MacSettingsWindow CreateForPreview() => new();

    private MacSettingsWindow()
    {
        Title = "Endbar Settings";
        Width = 580;
        Height = 700;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = MacTheme.Brush("Lb.Panel");

        var root = new StackPanel { Spacing = 16, Margin = new Thickness(22) };
        Content = new ScrollViewer { Content = root };

        var s = SettingsStore.Current;

        root.Children.Add(Header("Dock"));

        root.Children.Add(Field("Style", Combo(Enum.GetNames<DockStyle>(), s.Style.ToString(), 180, name =>
        {
            if (!Enum.TryParse<DockStyle>(name, out var value)) return;
            s.Style = value;
            Apply();
        })));

        root.Children.Add(Field("Size", Combo(Enum.GetNames<DockSize>(), s.Size.ToString(), 180, name =>
        {
            if (!Enum.TryParse<DockSize>(name, out var value)) return;
            s.Size = value;
            Apply();
        })));

        root.Children.Add(Field("Edge", Combo(Enum.GetNames<DockEdge>(), s.Edge.ToString(), 180, name =>
        {
            if (!Enum.TryParse<DockEdge>(name, out var value)) return;
            s.Edge = value;
            Apply();
        })));

        var accent = new TextBox
        {
            Text = s.Accent,
            Width = 110,
            FontFamily = FontFamily.Parse("SF Mono, Menlo"),
            FontSize = 12
        };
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
            swatch.PointerPressed += (_, _) =>
            {
                s.Accent = hex;
                accent.Text = hex;
                Apply();
            };
            swatches.Children.Add(swatch);
        }
        root.Children.Add(Field("Accent", MacUi.Row(10, accent, swatches)));

        root.Children.Add(SliderRow("Spacing", 0, 14, s.Spacing, value => { s.Spacing = value; Apply(); }));
        root.Children.Add(SliderRow("Padding", 0, 14, s.Padding, value => { s.Padding = value; Apply(); }));
        root.Children.Add(SliderRow("Distance from edge", 0, 40, s.DistanceFromEdge, value => { s.DistanceFromEdge = value; Apply(); }));

        root.Children.Add(Toggle("Auto-hide the dock", s.AutoHide, value => { s.AutoHide = value; Apply(); }));
        root.Children.Add(Toggle("Magnify tiles on hover", s.Magnification, value => { s.Magnification = value; Apply(); }));
        root.Children.Add(SliderRow("Magnification", 1.0, 1.6, s.MagnifyScale, value => { s.MagnifyScale = value; Apply(); }));
        root.Children.Add(Toggle("Show seconds in the clock", s.ShowSeconds, value => { s.ShowSeconds = value; Apply(); }));
        root.Children.Add(Toggle("12-hour clock", s.Hour12, value => { s.Hour12 = value; Apply(); }));
        root.Children.Add(Toggle("Open at login", MacLoginItem.IsEnabled, value =>
        {
            if (MacLoginItem.Set(value)) MacLoginItem.NotifyLaunchd();
        }));

        root.Children.Add(Header("Widgets"));

        // AI tiles: report consumed quota or what is left.
        var measureRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var usedButton = MeasureOption("Used", AiUsageMeasure.Used, s);
        var leftButton = MeasureOption("Left", AiUsageMeasure.Remaining, s);
        measureRow.Children.Add(usedButton);
        measureRow.Children.Add(leftButton);
        root.Children.Add(Field("AI usage", measureRow));
        root.Children.Add(MacUi.Text("Applies to Claude, ChatGPT, OpenCode and Gemini tiles.", 10, MacTheme.Brush("Lb.Text3")));
        root.Children.Add(_widgetList);
        FillWidgets();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        buttons.Children.Add(MacUi.Flat("Reset dock", () =>
        {
            SettingsStore.Reset();
            Apply();
            FillWidgets();
        }));
        buttons.Children.Add(MacUi.Flat("Open settings folder", () =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("open", AppPaths.DataDir) { UseShellExecute = false });
            }
            catch { }
        }));
        buttons.Children.Add(MacUi.Flat("Quit Endbar", () =>
            (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown()));
        root.Children.Add(buttons);
    }

    private void FillWidgets()
    {
        _widgetList.Children.Clear();
        var s = SettingsStore.Current;

        // Enabled widgets in their dock order, then everything else alphabetically.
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
            var name = MacUi.Text($"{catalog[id].Name}", 12, MacTheme.Brush("Lb.Text"));
            var category = MacUi.Text(catalog[id].Category, 10, MacTheme.Brush("Lb.Text3"));
            var row = new Grid { Margin = new Thickness(0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            var labels = new StackPanel { Spacing = 0, Children = { name, category } };
            Grid.SetColumn(labels, 0);
            row.Children.Add(labels);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            actions.Children.Add(Small("▲", () => Move(index, -1)));
            actions.Children.Add(Small("▼", () => Move(index, 1)));
            actions.Children.Add(Small("✕", () =>
            {
                s.Widgets.RemoveAll(w => w.Id == id);
                Apply();
                FillWidgets();
            }));
            Grid.SetColumn(actions, 1);
            row.Children.Add(actions);
            _widgetList.Children.Add(row);
        }

        if (available.Count > 0)
        {
            _widgetList.Children.Add(MacUi.Text("Add a widget", 11, MacTheme.Brush("Lb.Text3")));
            foreach (var id in available)
            {
                var add = MacUi.Flat($"+  {catalog[id].Name}", () =>
                {
                    s.Widgets.Add(new WidgetInstance { Id = id });
                    Apply();
                    FillWidgets();
                }, 11);
                add.HorizontalAlignment = HorizontalAlignment.Left;
                _widgetList.Children.Add(add);
            }
        }

        void Move(int from, int delta)
        {
            var target = from + delta;
            if (target < 0 || target >= s.Widgets.Count) return;
            (s.Widgets[from], s.Widgets[target]) = (s.Widgets[target], s.Widgets[from]);
            Apply();
            FillWidgets();
        }
    }

    private Button MeasureOption(string text, AiUsageMeasure mode, AppSettings settings)
    {
        var active = settings.AiUsage == mode;
        var button = new Button
        {
            Content = MacUi.Text(text, 11.5, active ? Brushes.White : MacTheme.Brush("Lb.Text2")),
            Padding = new Thickness(12, 5, 12, 5),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Background = active ? MacUi.Accent(0.85) : MacTheme.Brush("Lb.Hover")
        };
        button.Click += (_, _) =>
        {
            Core.AiMeasure.Set(mode);
            Apply();
            Close();
            ShowSingleton();
        };
        return button;
    }

    private static Button Small(string glyph, Action click)    {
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

    private static TextBlock Header(string text) =>
        MacUi.Text(text, 13, MacTheme.Brush("Lb.Text"), FontWeight.SemiBold);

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

    private static ComboBox Combo(IEnumerable<string> items, string selected, double width, Action<string> changed)
    {
        var box = new ComboBox
        {
            ItemsSource = items.ToList(),
            SelectedItem = selected,
            Width = width,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is string name) changed(name);
        };
        return box;
    }
}

