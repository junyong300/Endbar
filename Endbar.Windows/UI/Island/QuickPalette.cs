using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Endbar.Core;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>One row in the command palette.</summary>
public sealed class PaletteCommand
{
    public required string Title { get; init; }
    public string Hint { get; init; } = "";
    public string Glyph { get; init; } = IslandGlyphs.Sparkle;
    public string Keywords { get; init; } = "";
    public Action? Run { get; init; }
    public bool Enabled { get; init; } = true;
}

/// <summary>
/// Ctrl+Alt+K command palette: every island tab, window snap, AI window, focus action and app
/// launch, filtered as you type.
/// </summary>
public sealed class QuickPalette : Window
{
    private static QuickPalette? _instance;

    private readonly TextBox _search;
    private readonly StackPanel _results;
    private readonly Border _panel;
    private readonly List<PaletteCommand> _all = new();
    private List<PaletteCommand> _shown = new();
    private int _selected;

    public static void ShowSingleton()
    {
        try
        {
            if (_instance is { IsVisible: true })
            {
                _instance.Activate();
                _instance._search.Focus();
                return;
            }
            _instance = new QuickPalette();
            _instance.Show();
            _instance.Activate();
            _instance._search.Focus();
        }
        catch { }
    }

    public QuickPalette()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontFamily = IslandPalette.TxtFont;
        Width = 560;
        Height = 404;

        var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
        double dpi = 1.0;
        try { dpi = VisualTreeHelper.GetDpi(this).DpiScaleX; } catch { }
        var work = screen.WorkingArea;
        Left = (work.Left + work.Width / 2.0) / dpi - Width / 2;
        Top = work.Top / dpi + 96;

        _panel = new Border
        {
            CornerRadius = new CornerRadius(20),
            Background = new SolidColorBrush(Color.FromArgb(0xF4, 0x14, 0x14, 0x17)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 44, ShadowDepth = 16, Opacity = 0.55, Color = Colors.Black, Direction = 270 },
            Opacity = 0,
            RenderTransform = new TranslateTransform(0, -8),
            RenderTransformOrigin = new Point(0.5, 0.2)
        };
        var root = new Grid { Margin = new Thickness(14) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var searchRow = new Grid();
        searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var icon = IslandGlyphs.Icon(IslandGlyphs.Search, 16, IslandPalette.Text3, 1.4);
        icon.Margin = new Thickness(8, 0, 10, 0);
        Grid.SetColumn(icon, 0);
        searchRow.Children.Add(icon);
        _search = new TextBox
        {
            FontSize = 15,
            FontFamily = IslandPalette.TxtFont,
            Foreground = IslandPalette.Text,
            CaretBrush = IslandPalette.Text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0, 6, 0, 6),
            VerticalContentAlignment = VerticalAlignment.Center,
            SelectionBrush = IslandPalette.Alpha(Theme.Accent, 0.45)
        };
        _search.TextChanged += (_, _) => Filter();
        _search.PreviewKeyDown += OnSearchKey;
        Grid.SetColumn(_search, 1);
        searchRow.Children.Add(_search);
        Grid.SetRow(searchRow, 0);
        root.Children.Add(searchRow);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 10, 0, 8),
            Focusable = false
        };
        _results = new StackPanel();
        scroll.Content = _results;
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 0, 0) };
        footer.Children.Add(Hint("↑↓", "navigate"));
        footer.Children.Add(Hint("↵", "run"));
        footer.Children.Add(Hint("esc", "close"));
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        _panel.Child = root;
        Content = _panel;

        Loaded += (_, _) =>
        {
            BuildCommands();
            Filter();
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            _panel.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            if (_panel.RenderTransform is TranslateTransform t)
                t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(210)) { EasingFunction = ease });
            _search.Focus();
        };
        Deactivated += (_, _) => Close();
        Closed += (_, _) => { _instance = null; };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
        };
    }

    private FrameworkElement Hint(string key, string what)
    {
        var stack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        var chip = new Border
        {
            CornerRadius = new CornerRadius(5),
            BorderBrush = IslandPalette.Line,
            BorderThickness = new Thickness(0.8),
            Padding = new Thickness(5, 1, 5, 1),
            Child = IslandPalette.Txt(key, 9.5, IslandPalette.Text2, FontWeights.SemiBold)
        };
        stack.Children.Add(chip);
        var label = IslandPalette.Txt(what, 9.5, IslandPalette.Text3, FontWeights.Medium);
        label.Margin = new Thickness(5, 0, 0, 0);
        stack.Children.Add(label);
        return stack;
    }

    // ------------------------------------------------------------------ commands

    private void BuildCommands()
    {
        _all.Clear();
        var shell = (Application.Current.MainWindow as IslandWindow)?.Shell;
        void Page(string id, string title, string glyph) => _all.Add(new PaletteCommand
        {
            Title = "Open " + title,
            Hint = "island",
            Glyph = glyph,
            Keywords = "tab page " + title,
            Run = () => shell?.ShowPage(id)
        });

        Page("home", "Home", IslandGlyphs.Home);
        Page("ai", "AI usage", IslandGlyphs.Sparkle);
        Page("music", "Now playing", IslandGlyphs.Music);
        Page("focus", "Focus timer", IslandGlyphs.Timer);
        Page("clipboard", "Clipboard", IslandGlyphs.Clipboard);
        Page("notes", "Notes", IslandGlyphs.Note);
        Page("calendar", "Calendar", IslandGlyphs.Calendar);
        Page("shelf", "File shelf", IslandGlyphs.Folder);
        Page("system", "System", IslandGlyphs.Gauge);
        Page("apps", "Apps", IslandGlyphs.Grid);
        Page("more", "Widgets", IslandGlyphs.Sparkle);

        _all.Add(new PaletteCommand
        {
            Title = KeepAwake.Active ? "Stop keeping awake" : "Keep the machine awake",
            Hint = "system",
            Glyph = IslandGlyphs.Bolt,
            Keywords = "caffeine sleep display awake",
            Run = () => { KeepAwake.Toggle(); shell?.Toast("Keep awake", KeepAwake.Label); }
        });
        _all.Add(new PaletteCommand
        {
            Title = "Toggle Do Not Disturb",
            Hint = "system",
            Glyph = IslandGlyphs.Close,
            Keywords = "dnd notifications silence",
            Run = () => AppRuntime.I.Toggles.SetDnd(!AppRuntime.I.Toggles.Dnd)
        });
        _all.Add(new PaletteCommand
        {
            Title = "Start / pause focus session",
            Hint = "focus",
            Glyph = IslandGlyphs.Timer,
            Keywords = "pomodoro timer work",
            Run = () => { TimeHub.PomoToggle(AppRuntime.I.Now); shell?.ShowPage("focus"); }
        });
        _all.Add(new PaletteCommand
        {
            Title = "Lock the screen",
            Hint = "system",
            Glyph = IslandGlyphs.Pin,
            Keywords = "lock logout secure",
            Run = LockScreen
        });

        void Snap(string title, SnapZone zone, string keywords) => _all.Add(new PaletteCommand
        {
            Title = "Snap window: " + title,
            Hint = "window",
            Glyph = IslandGlyphs.Window,
            Keywords = "arrange tile " + keywords,
            Run = () => WindowSnap.Snap(zone)
        });

        Snap("left half", SnapZone.LeftHalf, "left");
        Snap("right half", SnapZone.RightHalf, "right");
        Snap("top half", SnapZone.TopHalf, "top");
        Snap("bottom half", SnapZone.BottomHalf, "bottom");
        Snap("top left", SnapZone.TopLeft, "corner");
        Snap("top right", SnapZone.TopRight, "corner");
        Snap("bottom left", SnapZone.BottomLeft, "corner");
        Snap("bottom right", SnapZone.BottomRight, "corner");
        Snap("maximise", SnapZone.Maximize, "full");
        Snap("centre", SnapZone.Center, "middle");
        _all.Add(new PaletteCommand
        {
            Title = "Move window to the next display",
            Hint = "window",
            Glyph = IslandGlyphs.Window,
            Keywords = "monitor screen move display",
            Run = () => WindowSnap.MoveToOtherMonitor(1)
        });

        _all.Add(new PaletteCommand
        {
            Title = "Clear clipboard history",
            Hint = "clipboard",
            Glyph = IslandGlyphs.Clipboard,
            Keywords = "wipe reset",
            Run = () => { ClipboardHistory.I.Clear(); shell?.ShowPage("clipboard"); }
        });
        _all.Add(new PaletteCommand
        {
            Title = "Empty the file shelf",
            Hint = "shelf",
            Glyph = IslandGlyphs.Folder,
            Keywords = "clear files",
            Run = () => { FileShelf.I.Clear(); shell?.ShowPage("shelf"); }
        });
        _all.Add(new PaletteCommand
        {
            Title = "Widgets…",
            Hint = "endbar",
            Glyph = IslandGlyphs.Grid,
            Keywords = "picker add widget",
            Run = () => AppCommands.OpenPicker()
        });
        _all.Add(new PaletteCommand
        {
            Title = "Settings…",
            Hint = "endbar",
            Glyph = IslandGlyphs.Gauge,
            Keywords = "preferences options",
            Run = () => AppCommands.OpenSettings()
        });
        _all.Add(new PaletteCommand
        {
            Title = "Quit Endbar",
            Hint = "endbar",
            Glyph = IslandGlyphs.Close,
            Keywords = "exit close",
            Run = () => AppCommands.Quit()
        });

        foreach (var app in AppsService.I.Pinned.Take(12))
        {
            var captured = app;
            _all.Add(new PaletteCommand
            {
                Title = "Launch " + captured.Name,
                Hint = "app",
                Glyph = IslandGlyphs.Grid,
                Keywords = "open app run " + captured.Name,
                Run = () => StartAppLauncher.Launch(captured)
            });
        }
    }

    private void LockScreen()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("rundll32.exe", "user32.dll,LockWorkStation") { UseShellExecute = false }); }
        catch { }
    }

    // ------------------------------------------------------------------ filtering

    private void Filter()
    {
        var query = _search.Text.Trim();
        _shown = string.IsNullOrEmpty(query)
            ? _all.Take(9).ToList()
            : _all.Select(c => (command: c, score: Score(c, query)))
                .Where(x => x.score > 0)
                .OrderByDescending(x => x.score)
                .Take(9)
                .Select(x => x.command)
                .ToList();
        _selected = 0;
        Render();
    }

    private static int Score(PaletteCommand command, string query)
    {
        var haystack = (command.Title + " " + command.Keywords).ToLowerInvariant();
        var needle = query.ToLowerInvariant();
        if (haystack.Contains(needle)) return 100 - haystack.IndexOf(needle, StringComparison.Ordinal);
        // subsequence match
        int i = 0, score = 0, streak = 0;
        foreach (var c in haystack)
        {
            if (i < needle.Length && c == needle[i]) { i++; streak++; score += 2 + streak; }
            else streak = 0;
        }
        return i == needle.Length ? score : 0;
    }

    private void Render()
    {
        _results.Children.Clear();
        for (int i = 0; i < _shown.Count; i++)
        {
            var command = _shown[i];
            bool selected = i == _selected;
            var row = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = selected ? IslandPalette.Alpha(Theme.Accent, 0.26) : Brushes.Transparent,
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 2),
                Cursor = Cursors.Hand
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var glyph = IslandGlyphs.Icon(command.Glyph, 15, selected ? IslandPalette.Text : IslandPalette.Text2, 1.4);
            glyph.Margin = new Thickness(2, 0, 11, 0);
            Grid.SetColumn(glyph, 0);
            grid.Children.Add(glyph);
            var title = IslandPalette.Txt(command.Title, 13, selected ? IslandPalette.Text : IslandPalette.Text, FontWeights.Medium);
            Grid.SetColumn(title, 1);
            grid.Children.Add(title);
            if (command.Hint.Length > 0)
            {
                var hint = IslandPalette.Txt(command.Hint, 9.5, IslandPalette.Text3, FontWeights.Medium);
                Grid.SetColumn(hint, 2);
                grid.Children.Add(hint);
            }
            row.Child = grid;
            row.MouseLeftButtonDown += (_, e) => { e.Handled = true; Run(command); };
            row.MouseEnter += (_, _) => { _selected = _shown.IndexOf(command); Render(); };
            _results.Children.Add(row);
        }
        if (_shown.Count == 0)
        {
            var empty = IslandPalette.Txt("No matching command", 12, IslandPalette.Text3);
            empty.Margin = new Thickness(10, 12, 0, 0);
            _results.Children.Add(empty);
        }
    }

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down:
                if (_shown.Count > 0) { _selected = (_selected + 1) % _shown.Count; Render(); }
                e.Handled = true;
                break;
            case Key.Up:
                if (_shown.Count > 0) { _selected = (_selected - 1 + _shown.Count) % _shown.Count; Render(); }
                e.Handled = true;
                break;
            case Key.Enter:
                if (_shown.Count > 0) Run(_shown[_selected]);
                e.Handled = true;
                break;
        }
    }

    private void Run(PaletteCommand command)
    {
        Close();
        try { command.Run?.Invoke(); } catch { }
    }
}
