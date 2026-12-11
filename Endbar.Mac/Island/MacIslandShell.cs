using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Endbar.Core;
using Endbar.Core.Island;

namespace Endbar.Mac.Island;

/// <summary>
/// The island surface on macOS and Linux: a transparent, always-on-top window that hugs the top of
/// the screen and is only as large as the island itself, so nothing around it swallows clicks.
/// </summary>
public sealed class MacIslandWindow : Window
{
    private readonly MacIslandShell _shell;

    public MacIslandShell Shell => _shell;

    public MacIslandWindow()
    {
        SystemDecorations = SystemDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[]
        {
            WindowTransparencyLevel.AcrylicBlur,
            WindowTransparencyLevel.Blur,
            WindowTransparencyLevel.Transparent
        };
        WindowStartupLocation = WindowStartupLocation.Manual;

        _shell = new MacIslandShell();
        Content = _shell;
        Width = MacIslandMetrics.ExpandedWidth + MacIslandMetrics.Pad * 2;
        Height = MacIslandMetrics.ExpandedMaxHeight + MacIslandMetrics.Pad * 2;

        _shell.GeometryChanged += OnGeometry;
        _shell.Reapply();

        Opened += (_, _) =>
        {
            PositionWindow();
            var topLevel = TopLevel.GetTopLevel(this);
            MacClipboardHistory.I.Attach(topLevel?.Clipboard);
        };
        Screens.Changed += (_, _) => PositionWindow();

        PointerWheelChanged += (_, e) =>
        {
            var volume = MacVolumeService.I;
            int next = Math.Clamp(Math.Max(0, volume.Volume) + (e.Delta.Y > 0 ? 4 : -4), 0, 100);
            volume.Set(next);
            _shell.NoteVolume(next);
            _shell.ShowHud(IslandHudKind.Volume, next);
            e.Handled = true;
        };

        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (object? _, DragEventArgs e) => e.DragEffects = DragDropEffects.Copy);
        AddHandler(DragDrop.DropEvent, (object? _, DragEventArgs e) =>
        {
            if (e.Data.GetFiles() is { } files)
            {
                var paths = files.Select(f => f.Path.LocalPath).Where(p => !string.IsNullOrEmpty(p));
                int added = MacShelf.I.Add(paths);
                if (added > 0) _shell.ShowPage("shelf");
            }
        });

        KeyDown += (_, e) =>
        {
            if (_shell.HandleKey(e)) e.Handled = true;
        };
    }

    public void PositionWindow()
    {
        try
        {
            var screen = Screens.Primary;
            if (screen is null) return;
            var scale = screen.Scaling <= 0 ? 1 : screen.Scaling;
            var work = screen.WorkingArea;

            double width = Width * scale;
            int x = work.X + (int)Math.Round((work.Width - width) / 2);
            int y = work.Y + (int)Math.Round(SettingsStore.Current.IslandGap * scale) - (int)Math.Round(MacIslandMetrics.Pad * scale);
            Position = new PixelPoint(x, y);
        }
        catch { }
    }

    private void OnGeometry(Rect island, double radius)
    {
        double width = island.Width + MacIslandMetrics.Pad * 2;
        double height = island.Height + MacIslandMetrics.Pad * 2;
        if (Math.Abs(Width - width) > 0.5 || Math.Abs(Height - height) > 0.5)
        {
            Width = width;
            Height = height;
            PositionWindow();
        }
    }
}

/// <summary>The island itself: a pill that springs open into a tabbed panel.</summary>
public sealed class MacIslandShell : UserControl, IMacIslandActions
{
    private readonly Border _island;
    private readonly Grid _layers;
    private Grid _collapsed = null!;
    private Grid _expanded = null!;
    private Grid _toastHost = null!;
    private Grid _hudHost = null!;
    private Grid _pageHost = null!;
    private StackPanel _tabs = null!;
    private TextBlock _collapsedText = null!;
    private TextBlock _collapsedClock = null!;
    private TextBlock _headerClock = null!;
    private MacMeter _collapsedMeter = null!;
    private TextBlock _hudTitle = null!;
    private TextBlock _hudText = null!;
    private MacMeter _hudMeter = null!;
    private Grid _paletteHost = null!;
    private TextBox _paletteSearch = null!;
    private StackPanel _paletteResults = null!;
    private readonly List<(string Title, string Hint, Action Run)> _commands = new();
    private List<(string Title, string Hint, Action Run)> _filtered = new();
    private int _paletteIndex;
    private int _lastVolume = -1;

    private readonly Spring _width = new(MacIslandMetrics.CollapsedMinWidth) { Stiffness = 360, Damping = 32 };
    private readonly Spring _height = new(MacIslandMetrics.CollapsedHeight) { Stiffness = 360, Damping = 32 };
    private readonly Spring _radius = new(MacIslandMetrics.CollapsedRadius) { Stiffness = 360, Damping = 32 };
    private readonly Spring _collapsedOpacity = new(1) { Stiffness = 420, Damping = 34 };
    private readonly Spring _expandedOpacity = new(0) { Stiffness = 320, Damping = 32 };
    private readonly Spring _toastOpacity = new(0) { Stiffness = 320, Damping = 30 };
    private readonly Spring _hudOpacity = new(0) { Stiffness = 420, Damping = 34 };
    private readonly Spring _contentOpacity = new(1) { Stiffness = 280, Damping = 28 };

    private readonly Dictionary<string, IMacIslandPage> _pages = new();
    private readonly Stack<UsageDrop> _drops = new();
    private readonly DispatcherTimer _expandDelay;
    private readonly DispatcherTimer _collapseDelay;
    private readonly DispatcherTimer _toastTimer;
    private readonly DispatcherTimer _hudTimer;

    private IMacIslandPage? _activePage;
    private MacMode _mode = MacMode.Collapsed;
    private MacMode _restoreMode = MacMode.Collapsed;
    private bool _pointerInside;
    private bool _pinned;

    public event Action<Rect, double>? GeometryChanged;

    public MacIslandShell()
    {
        _island = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            CornerRadius = new CornerRadius(MacIslandMetrics.CollapsedRadius),
            BoxShadow = BoxShadows.Parse("0 10 34 0 #66000000"),
            ClipToBounds = true
        };
        var grid = new Grid();
        _island.Child = grid;

        _layers = new Grid();
        _island.Background = MacIslandPalette.Dock;
        grid.Children.Add(_layers);

        _collapsed = BuildCollapsed();
        _layers.Children.Add(_collapsed);
        _expanded = BuildExpanded(out var tabs, out var clock, out var pageHost);
        _tabs = tabs;
        _headerClock = clock;
        _pageHost = pageHost;
        _expanded.Opacity = 0;
        _layers.Children.Add(_expanded);

        _toastHost = new Grid { Opacity = 0, IsHitTestVisible = false };
        _layers.Children.Add(_toastHost);

        _hudHost = BuildHud(out var hudTitle, out var hudText, out var hudMeter);
        _hudTitle = hudTitle;
        _hudText = hudText;
        _hudMeter = hudMeter;
        _hudHost.Opacity = 0;
        _hudHost.IsHitTestVisible = false;
        _layers.Children.Add(_hudHost);

        _paletteHost = BuildPalette();
        _paletteHost.IsVisible = false;
        _layers.Children.Add(_paletteHost);
        BuildCommands();

        Content = _island;

        Register(new MacHomePage());
        Register(new MacAiPage());
        Register(new MacMusicPage());
        Register(new MacFocusPage());
        Register(new MacClipboardPage());
        Register(new MacNotesPage());
        Register(new MacCalendarPage());
        Register(new MacShelfPage());
        Register(new MacAppsPage());
        Register(new MacSystemPage());
        BuildTabs();

        _expandDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(85) };
        _expandDelay.Tick += (_, _) =>
        {
            _expandDelay.Stop();
            if (_pointerInside && _mode == MacMode.Collapsed) Expand();
        };
        _collapseDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(460) };
        _collapseDelay.Tick += (_, _) =>
        {
            _collapseDelay.Stop();
            if (!_pointerInside && !_pinned && _mode == MacMode.Expanded) Collapse();
        };
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6.4) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            if (!_pointerInside) DismissToast();
        };
        _hudTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1750) };
        _hudTimer.Tick += (_, _) =>
        {
            _hudTimer.Stop();
            HideHud();
        };

        PointerEntered += (_, _) =>
        {
            _pointerInside = true;
            if (_mode == MacMode.Notification) { _toastTimer.Stop(); _toastTimer.Start(); }
            else if (_mode == MacMode.Collapsed) { _expandDelay.Stop(); _expandDelay.Start(); }
        };
        PointerExited += (_, _) =>
        {
            _pointerInside = false;
            _expandDelay.Stop();
            if (_mode == MacMode.Expanded) { _collapseDelay.Stop(); _collapseDelay.Start(); }
        };
        PointerPressed += (_, _) =>
        {
            if (_mode == MacMode.Collapsed) Expand();
            else if (_mode == MacMode.Notification) DismissToast();
        };

        MacAnim.Add(new ShellTick(this));
        ApplyStyle();
        Apply();
        MacRuntime.I.Tick += OnTick;
        MacRuntime.I.SettingsChanged += () =>
        {
            ApplyStyle();
            Apply();
        };
        MacUsageFeed.I.Dropped += OnDrop;
        MacTheme.Changed += ApplyStyle;
    }

    // ------------------------------------------------------------------ construction

    private Grid BuildCollapsed()
    {
        var grid = new Grid
        {
            Margin = new Thickness(15, 0, 13, 0),
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            VerticalAlignment = VerticalAlignment.Center
        };
        var mark = MacIslandUi.Icon("M10 2.6 C10.7 6.2 12.4 8 16 8.7 C12.4 9.4 10.7 11.2 10 14.8 C9.3 11.2 7.6 9.4 4 8.7 C7.6 8 9.3 6.2 10 2.6 Z",
            14, Brushes.Transparent, fill: MacIslandPalette.Accent);
        mark.Margin = new Thickness(0, 0, 9, 0);
        mark.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(mark, 0);
        grid.Children.Add(mark);

        _collapsedText = MacIslandUi.Text("Endbar", 12, MacIslandPalette.Text, FontWeight.SemiBold);
        Grid.SetColumn(_collapsedText, 1);
        grid.Children.Add(_collapsedText);

        _collapsedMeter = new MacMeter(5) { Width = 32, VerticalAlignment = VerticalAlignment.Center, ShowGhost = false };
        _collapsedClock = MacIslandUi.Num("", 12, MacIslandPalette.Text2);
        _collapsedClock.Margin = new Thickness(8, 0, 0, 0);
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_collapsedMeter);
        right.Children.Add(_collapsedClock);
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);
        return grid;
    }

    private Grid BuildExpanded(out StackPanel tabs, out TextBlock clock, out Grid pageHost)
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("46,*") };
        var header = new Grid { Margin = new Thickness(14, 0, 12, 0), ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(tabs, 0);
        header.Children.Add(tabs);

        clock = MacIslandUi.Num("", 12, MacIslandPalette.Text2);
        clock.Margin = new Thickness(0, 0, 8, 0);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(MacIslandUi.RoundIcon("M9.2 3.8 A5.4 5.4 0 1 1 3.8 9.2 A5.4 5.4 0 1 1 9.2 3.8 Z M13.2 13.2 L17 17",
            OpenPalette, 26, 13, null, "Command palette"));
        right.Children.Add(clock);
        right.Children.Add(MacIslandUi.RoundIcon("M6.4 8.2 L10 11.8 L13.6 8.2", Collapse, 26, 12, null, "Collapse"));
        Grid.SetColumn(right, 2);
        header.Children.Add(right);
        grid.Children.Add(header);

        pageHost = new Grid { Margin = new Thickness(18, 0, 18, 12) };
        Grid.SetRow(pageHost, 1);
        grid.Children.Add(pageHost);
        return grid;
    }

    private Grid BuildHud(out TextBlock title, out TextBlock text, out MacMeter meter)
    {
        var grid = new Grid
        {
            Margin = new Thickness(18, 0, 18, 0),
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto")
        };
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        var icon = MacIslandUi.Icon("M4 8.2 H6.6 L10.4 4.8 V15.2 L6.6 11.8 H4 Z M12.8 7.4 A3.6 3.6 0 0 1 12.8 12.6", 18, MacIslandPalette.Text, 1.4);
        left.Children.Add(icon);
        title = MacIslandUi.Text("Volume", 11, MacIslandPalette.Text2, FontWeight.SemiBold);
        left.Children.Add(title);
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);

        meter = new MacMeter(6) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 12, 0), ShowGhost = false };
        Grid.SetColumn(meter, 1);
        grid.Children.Add(meter);

        text = MacIslandUi.Num("", 12, MacIslandPalette.Text);
        Grid.SetColumn(text, 2);
        grid.Children.Add(text);
        return grid;
    }

    private void Register(IMacIslandPage page) => _pages[page.Id] = page;

    // ------------------------------------------------------------------ palette

    private Grid BuildPalette()
    {
        var host = new Grid
        {
            Background = MacIslandPalette.Dock,
            Margin = new Thickness(1),
            RowDefinitions = new RowDefinitions("Auto,*")
        };
        _paletteSearch = new TextBox
        {
            Watermark = "Type a command…",
            Height = 34,
            FontSize = 13,
            Background = MacTheme.Alpha(Colors.White, 0.05),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 0, 12, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(14, 10, 14, 6)
        };
        _paletteSearch.TextChanged += (_, _) => FilterPalette();
        _paletteSearch.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Down) { _paletteIndex = Math.Min(_paletteIndex + 1, Math.Max(0, _filtered.Count - 1)); FilterPalette(keepIndex: true); e.Handled = true; }
            else if (e.Key == Key.Up) { _paletteIndex = Math.Max(0, _paletteIndex - 1); FilterPalette(keepIndex: true); e.Handled = true; }
            else if (e.Key == Key.Enter) { RunPalette(); e.Handled = true; }
            else if (e.Key == Key.Escape) { ClosePalette(); e.Handled = true; }
        };
        host.Children.Add(_paletteSearch);

        _paletteResults = new StackPanel { Margin = new Thickness(8, 0, 8, 8) };
        var scroll = new ScrollViewer { Content = _paletteResults, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        Grid.SetRow(scroll, 1);
        host.Children.Add(scroll);
        return host;
    }

    private void BuildCommands()
    {
        _commands.Clear();
        foreach (var page in _pages.Values)
            _commands.Add(("Open " + page.Title, "page", () => { ClosePalette(); ShowPage(page.Id); }));

        _commands.Add(("Keep the machine awake", "system", () =>
        {
            MacKeepAwake.Toggle();
            ShowHud(IslandHudKind.Note, 0, MacKeepAwake.Label);
        }));
        _commands.Add(("Clear clipboard history", "clipboard", () =>
        {
            MacClipboardHistory.I.Clear();
            ShowPage("clipboard");
        }));
        _commands.Add(("Empty the file shelf", "shelf", () =>
        {
            MacShelf.I.Clear();
            ShowPage("shelf");
        }));
        _commands.Add(("Snap window left", "window", () => MacWindowSnap.Snap(MacSnapZone.LeftHalf)));
        _commands.Add(("Snap window right", "window", () => MacWindowSnap.Snap(MacSnapZone.RightHalf)));
        _commands.Add(("Maximise window", "window", () => MacWindowSnap.Snap(MacSnapZone.Max)));
        _commands.Add(("Centre window", "window", () => MacWindowSnap.Snap(MacSnapZone.Center)));
        _commands.Add(("Lock the screen", "system", MacLockScreen.Lock));
        _commands.Add(("Settings…", "endbar", () => MacSettingsWindow.ShowSingleton()));
        _commands.Add(("Quit Endbar", "endbar", MacTray.Quit));
    }

    public void OpenPalette()
    {
        if (_mode != MacMode.Expanded) Expand();
        _paletteHost.IsVisible = true;
        _paletteSearch.Text = "";
        _paletteIndex = 0;
        FilterPalette();
        _paletteSearch.Focus();
    }

    public void ClosePalette()
    {
        _paletteHost.IsVisible = false;
        _paletteSearch.Text = "";
    }

    private void FilterPalette(bool keepIndex = false)
    {
        var query = (_paletteSearch.Text ?? "").Trim();
        _filtered = string.IsNullOrEmpty(query)
            ? _commands.Take(9).ToList()
            : _commands.Where(c => (c.Title + " " + c.Hint).Contains(query, StringComparison.OrdinalIgnoreCase)).Take(9).ToList();
        if (!keepIndex) _paletteIndex = 0;
        _paletteIndex = Math.Clamp(_paletteIndex, 0, Math.Max(0, _filtered.Count - 1));

        _paletteResults.Children.Clear();
        for (int i = 0; i < _filtered.Count; i++)
        {
            var command = _filtered[i];
            bool selected = i == _paletteIndex;
            var row = new Border
            {
                CornerRadius = new CornerRadius(9),
                Background = selected ? MacTheme.Alpha(MacIslandPalette.AccentColor, 0.26) : Brushes.Transparent,
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 2),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            grid.Children.Add(MacIslandUi.Text(command.Title, 12.5, MacIslandPalette.Text, FontWeight.Medium));
            var hint = MacIslandUi.Text(command.Hint, 9.5, MacIslandPalette.Text3, FontWeight.Medium);
            Grid.SetColumn(hint, 1);
            grid.Children.Add(hint);
            row.Child = grid;
            row.PointerPressed += (_, _) => { _paletteIndex = i; RunPalette(); };
            _paletteResults.Children.Add(row);
        }
        if (_filtered.Count == 0)
            _paletteResults.Children.Add(new TextBlock { Text = "No matching command", FontSize = 12, Foreground = MacIslandPalette.Text3, Margin = new Thickness(10, 8, 0, 0) });
    }

    private void RunPalette()
    {
        if (_filtered.Count == 0) return;
        var command = _filtered[Math.Clamp(_paletteIndex, 0, _filtered.Count - 1)];
        ClosePalette();
        try { command.Run(); } catch { }
    }

    /// <summary>Re-apply the current geometry (the host calls this once it has subscribed).</summary>
    public void Reapply() => Apply();

    /// <summary>Keyboard from the host window: Esc closes the palette or the island, Cmd/Ctrl+K opens it.</summary>
    public bool HandleKey(KeyEventArgs e)
    {
        bool modifier = e.KeyModifiers.HasFlag(KeyModifiers.Meta) || e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (e.Key == Key.Escape)
        {
            if (_paletteHost.IsVisible) { ClosePalette(); return true; }
            Collapse();
            return true;
        }
        if (modifier && e.Key == Key.K)
        {
            OpenPalette();
            return true;
        }
        return false;
    }

    private void BuildTabs()
    {
        foreach (var page in _pages.Values)
        {
            var icon = MacIslandUi.Icon(page.Glyph, 15, MacIslandPalette.Text2, 1.4);
            var button = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(9),
                Background = Brushes.Transparent,
                Child = icon,
                Cursor = new Cursor(StandardCursorType.Hand),
                Tag = page.Id
            };
            ToolTip.SetTip(button, page.Title);
            var captured = page;
            button.PointerPressed += (_, e) => { e.Handled = true; ShowPage(captured.Id); };
            _tabs.Children.Add(button);
        }
    }

    // ------------------------------------------------------------------ pages

    public void ShowPage(string id)
    {
        if (!_pages.TryGetValue(id, out var page)) return;
        if (_mode != MacMode.Expanded) Expand();
        if (ReferenceEquals(page, _activePage)) return;
        _activePage?.Deactivate();
        _activePage = page;
        page.Activate();
        _pageHost.Children.Clear();
        _pageHost.Children.Add(page.View);
        if (_mode == MacMode.Expanded) _height.To(PageHeight());

        _contentOpacity.Jump(0.2);
        _contentOpacity.To(1);
        MacAnim.Kick();
        UpdateTabs();
    }

    private double PageHeight() =>
        Math.Clamp(_activePage?.PreferredHeight ?? MacIslandMetrics.ExpandedMaxHeight, 250, MacIslandMetrics.ExpandedMaxHeight);

    private void UpdateTabs()
    {
        foreach (var child in _tabs.Children)
        {
            if (child is not Border tab) continue;
            bool active = string.Equals(tab.Tag as string, _activePage?.Id, StringComparison.Ordinal);
            tab.Background = active ? MacTheme.Alpha(MacIslandPalette.AccentColor, 0.24) : Brushes.Transparent;
            if (tab.Child is Border holder && holder.Child is Avalonia.Controls.Shapes.Path path)
                path.Stroke = active ? MacIslandPalette.Text : MacIslandPalette.Text2;
        }
    }

    // ------------------------------------------------------------------ state machine

    public void Expand()
    {
        if (_mode == MacMode.Notification) DismissToast();
        _mode = MacMode.Expanded;
        _width.To(MacIslandMetrics.ExpandedWidth);
        _height.To(PageHeight());
        _radius.To(MacIslandMetrics.ExpandedRadius);
        _collapsedOpacity.To(0);
        _expandedOpacity.To(1);
        _toastOpacity.To(0);
        _hudOpacity.To(0);
        _collapsed.IsHitTestVisible = false;
        _expanded.IsHitTestVisible = true;
        if (_activePage is null) ShowPage("home");
        _activePage?.Activate();
        MacAnim.Kick();
    }

    public void Collapse()
    {
        if (_mode == MacMode.Collapsed) return;
        _mode = MacMode.Collapsed;
        _pinned = false;
        _toastTimer.Stop();
        _collapsedOpacity.To(1);
        _expandedOpacity.To(0);
        _toastOpacity.To(0);
        _hudOpacity.To(0);
        _collapsed.IsHitTestVisible = true;
        _expanded.IsHitTestVisible = false;
        _width.To(MeasureCollapsedWidth());
        _height.To(MacIslandMetrics.CollapsedHeight);
        _radius.To(MacIslandMetrics.CollapsedRadius);
        _activePage?.Deactivate();
        MacAnim.Kick();
        UpdateCollapsed();
    }

    public void Toggle()
    {
        if (_mode == MacMode.Expanded) Collapse();
        else { _pinned = true; Expand(); }
    }

    // ------------------------------------------------------------------ drop cards

    public void ShowUsageDrop(UsageDrop drop)
    {
        _drops.Push(drop);
        if (_mode == MacMode.Notification) return;
        ShowNextDrop();
    }

    private void OnDrop(UsageDrop drop) => ShowUsageDrop(drop);

    private void ShowNextDrop()
    {
        if (_drops.Count == 0) { Restore(); return; }
        var drop = _drops.Pop();
        _restoreMode = _mode is MacMode.Expanded ? MacMode.Expanded : MacMode.Collapsed;
        _mode = MacMode.Notification;

        _toastHost.Children.Clear();
        _toastHost.Children.Add(new MacUsageToast(drop));
        _toastHost.IsHitTestVisible = true;
        _toastHost.PointerPressed -= ToastPressed;
        _toastHost.PointerPressed += ToastPressed;

        _collapsedOpacity.To(0);
        _expandedOpacity.To(0);
        _expanded.IsHitTestVisible = false;
        _toastOpacity.Jump(0.35);
        _toastOpacity.To(1);
        _width.To(MacIslandMetrics.NotificationWidth);
        _height.To(MacIslandMetrics.NotificationHeight);
        _radius.To(MacIslandMetrics.NotificationRadius);
        _hudOpacity.To(0);
        MacAnim.Kick();

        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void ToastPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
        DismissToast();
    }

    public void DismissToast()
    {
        if (_mode != MacMode.Notification) return;
        _toastTimer.Stop();
        _toastHost.IsHitTestVisible = false;
        _toastOpacity.To(0);
        MacAnim.Kick();
        if (_drops.Count > 0)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
            timer.Tick += (_, _) => { timer.Stop(); ShowNextDrop(); };
            timer.Start();
            return;
        }
        Restore();
    }

    private void Restore()
    {
        _mode = MacMode.Collapsed;
        if (_restoreMode == MacMode.Expanded) { _pinned = true; Expand(); return; }
        _collapsedOpacity.To(1);
        _toastOpacity.To(0);
        _width.To(MeasureCollapsedWidth());
        _height.To(MacIslandMetrics.CollapsedHeight);
        _radius.To(MacIslandMetrics.CollapsedRadius);
        _collapsed.IsHitTestVisible = true;
        MacAnim.Kick();
        UpdateCollapsed();
    }

    // ------------------------------------------------------------------ HUD

    public void ShowHud(IslandHudKind kind, double value, string? text = null)
    {
        if (_mode == MacMode.Notification) return;
        _hudTitle.Text = kind switch
        {
            IslandHudKind.Volume => "Volume",
            IslandHudKind.Brightness => "Brightness",
            IslandHudKind.Battery => "Battery",
            _ => "Endbar"
        };
        _hudMeter.IsVisible = kind != IslandHudKind.Note;
        _hudMeter.Present(Math.Clamp(value, 0, 100));
        _hudMeter.FillBrush = kind == IslandHudKind.Battery ? new SolidColorBrush(Color.Parse("#30D158")) : MacIslandPalette.Accent;
        _hudText.Text = text ?? (kind == IslandHudKind.Note ? "" : Math.Round(value) + "%");

        if (_mode == MacMode.Hud) { _hudTimer.Stop(); _hudTimer.Start(); return; }
        _restoreMode = _mode == MacMode.Expanded ? MacMode.Expanded : MacMode.Collapsed;
        _mode = MacMode.Hud;
        _collapsedOpacity.To(0);
        _expandedOpacity.To(0);
        _expanded.IsHitTestVisible = false;
        _toastOpacity.To(0);
        _hudOpacity.To(1);
        _width.To(MacIslandMetrics.HudWidth);
        _height.To(MacIslandMetrics.HudHeight);
        _radius.To(MacIslandMetrics.HudRadius);
        MacAnim.Kick();
        _hudTimer.Stop();
        _hudTimer.Start();
    }

    private void HideHud()
    {
        if (_mode != MacMode.Hud) return;
        _hudOpacity.To(0);
        _mode = MacMode.Collapsed;
        if (_restoreMode == MacMode.Expanded) { _mode = MacMode.Collapsed; Expand(); return; }
        _collapsedOpacity.To(1);
        _width.To(MeasureCollapsedWidth());
        _height.To(MacIslandMetrics.CollapsedHeight);
        _radius.To(MacIslandMetrics.CollapsedRadius);
        _collapsed.IsHitTestVisible = true;
        MacAnim.Kick();
        UpdateCollapsed();
    }

    public void Toast(string title, string subtitle)
    {
        ShowHud(IslandHudKind.Note, 0, subtitle);
        _hudTitle.Text = title;
    }

    // ------------------------------------------------------------------ tick / style

    /// <summary>Keep the poll from announcing a volume change the wheel already showed.</summary>
    public void NoteVolume(int volume) => _lastVolume = volume;

    private void OnTick()
    {
        _activePage?.Refresh();
        if (SettingsStore.Current.IslandHuds)
        {
            int volume = MacVolumeService.I.Volume;
            if (_lastVolume < 0) _lastVolume = volume;
            else if (volume >= 0 && volume != _lastVolume)
            {
                _lastVolume = volume;
                ShowHud(IslandHudKind.Volume, volume);
            }
        }
        UpdateCollapsed();
        _headerClock.Text = DateTime.Now.ToString(SettingsStore.Current.Hour12 ? "h:mm" : "HH:mm");
        _collapsedClock.Text = DateTime.Now.ToString(SettingsStore.Current.Hour12 ? "h:mm" : "HH:mm");
        MacUsageFeed.I.Poll();
    }

    private void UpdateCollapsed()
    {
        if (_mode != MacMode.Collapsed) return;
        var track = MacMediaService.I.Current;
        string text;
        double meter = -1;
        if (MacFocusState.Running)
        {
            text = "Focus " + MacFocusState.RemainingText;
        }
        else if (track is { Title.Length: > 0 })
        {
            text = track.Title;
        }
        else
        {
            var readings = MacUsageFeed.I.Readings;
            var top = readings.Where(r => r.Connected).OrderByDescending(r => r.Consumed).FirstOrDefault();
            if (top is not null)
            {
                text = top.Provider + " · " + top.Window;
                meter = AiMeasure.FromUsed(top.Consumed);
                _collapsedMeter.IsVisible = true;
                _collapsedMeter.CurrentBrand = top.Brand;
                _collapsedMeter.FillBrush = MacIslandPalette.ProviderFill(top.Brand);
                _collapsedMeter.Present(Math.Clamp(meter, 0, 100));
            }
            else
            {
                text = MacKeepAwake.Active ? "Awake" : "Endbar";
            }
        }
        if (text != _collapsedText.Text)
        {
            _collapsedText.Text = text;
            _width.To(MeasureCollapsedWidth());
            MacAnim.Kick();
        }
        if (meter < 0) _collapsedMeter.IsVisible = false;
    }

    private double MeasureCollapsedWidth()
    {
        double textWidth = Math.Max(30, _collapsedText.Text?.Length * 6.6 ?? 40);
        double content = 15 + 9 + 14 + 10 + textWidth + 8 +
                         (_collapsedMeter.IsVisible ? 32 + 8 : 0) + 40 + 13;
        return Math.Clamp(Math.Ceiling(content), MacIslandMetrics.CollapsedMinWidth, MacIslandMetrics.CollapsedMaxWidth);
    }

    public void ApplyStyle()
    {
        var style = SettingsStore.Current.Style;
        bool glass = style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear;
        var dock = MacTheme.ColorOf("Eb.Dock");
        byte alpha = style switch
        {
            DockStyle.Liquid => 0xA8,
            DockStyle.Ios => 0xC0,
            DockStyle.Clear => 0x90,
            DockStyle.White => 0xFF,
            _ => 0xFF
        };
        _island.Background = new SolidColorBrush(Color.FromArgb(alpha, dock.R, dock.G, dock.B));
        _hudMeter.FillBrush = MacIslandPalette.Accent;
        UpdateTabs();
    }

    // ------------------------------------------------------------------ frame

    internal bool Step(double dt)
    {
        bool moving = false;
        moving |= _width.Step(dt);
        moving |= _height.Step(dt);
        moving |= _radius.Step(dt);
        moving |= _collapsedOpacity.Step(dt);
        moving |= _expandedOpacity.Step(dt);
        moving |= _toastOpacity.Step(dt);
        moving |= _hudOpacity.Step(dt);
        moving |= _contentOpacity.Step(dt);
        if (moving) Apply();
        return moving;
    }

    private void Apply()
    {
        double width = Math.Max(60, _width.Value);
        double height = Math.Max(24, _height.Value);
        double radius = Math.Clamp(_radius.Value, 8, height / 2);

        _island.Width = width;
        _island.Height = height;
        _island.CornerRadius = new CornerRadius(radius);

        _collapsed.Opacity = Ease.Clamp01(_collapsedOpacity.Value);
        _expanded.Opacity = Ease.Clamp01(_expandedOpacity.Value);
        _toastHost.Opacity = Ease.Clamp01(_toastOpacity.Value);
        _hudHost.Opacity = Ease.Clamp01(_hudOpacity.Value);
        _pageHost.Opacity = Ease.Clamp01(_contentOpacity.Value);

        GeometryChanged?.Invoke(new Rect(0, 0, width, height), radius);
    }

    private sealed class ShellTick : IMacTick
    {
        private readonly MacIslandShell _shell;
        public ShellTick(MacIslandShell shell) => _shell = shell;
        public bool Tick(double dt) => _shell.Step(dt);
    }
}

public enum MacMode { Collapsed, Expanded, Notification, Hud }

/// <summary>"Your quota went down": old → new, the delta, and the bar travelling down.</summary>
public sealed class MacUsageToast : Border, IMacTick
{
    private readonly MacMeter _meter;
    private readonly TextBlock _to;
    private readonly TextBlock _delta;
    private readonly Border _deltaChip;
    private readonly Spring _chipOpacity = new(0) { Stiffness = 260, Damping = 22 };
    private readonly Spring _chipScale = new(0.55) { Stiffness = 320, Damping = 18 };
    private readonly double _fromDisplay;
    private readonly double _toDisplay;
    private double _shown;
    private double _velocity;

    public MacUsageToast(UsageDrop drop)
    {
        Width = MacIslandMetrics.NotificationWidth;
        Height = MacIslandMetrics.NotificationHeight;
        CornerRadius = new CornerRadius(MacIslandMetrics.NotificationRadius);
        Background = MacIslandPalette.Dock;
        Padding = new Thickness(18, 13, 18, 12);
        ClipToBounds = true;

        _fromDisplay = drop.FromDisplay;
        _toDisplay = drop.ToDisplay;
        _shown = _fromDisplay;

        var stacked = new StackPanel { Spacing = 7 };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var badge = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(7),
            Background = MacIslandPalette.ProviderBrush(drop.Reading.Brand),
            Margin = new Thickness(0, 0, 9, 0)
        };
        header.Children.Add(badge);

        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(MacIslandUi.Text(drop.Reading.Provider, 12.5, MacIslandPalette.Text, FontWeight.SemiBold));
        title.Children.Add(MacIslandUi.Chip(MacIslandUi.Text(drop.Reading.Window.ToLowerInvariant(), 10, MacIslandPalette.Text2, FontWeight.Medium),
            MacTheme.Alpha(Colors.White, 0.07), 6, new Thickness(6, 1.5, 6, 1.5)));
        Grid.SetColumn(title, 1);
        header.Children.Add(title);

        _delta = MacIslandUi.Num(drop.DeltaText, 11.5, Brushes.White);
        _deltaChip = MacIslandUi.Chip(_delta, MacIslandPalette.ProviderBrush(drop.Reading.Brand), 999, new Thickness(8, 2.5, 8, 2.5));
        _deltaChip.Opacity = 0;
        _deltaChip.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        _deltaChip.RenderTransform = new ScaleTransform(0.55, 0.55);
        Grid.SetColumn(_deltaChip, 2);
        header.Children.Add(_deltaChip);
        stacked.Children.Add(header);

        var numbers = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9, VerticalAlignment = VerticalAlignment.Center };
        numbers.Children.Add(MacIslandUi.Num(Math.Round(_fromDisplay).ToString("0") + "%", 15, MacIslandPalette.Text3));
        numbers.Children.Add(MacIslandUi.Icon("M2 10 H16 M11.4 5.4 L16 10 L11.4 14.6", 14, MacIslandPalette.Text3, 1.4));
        _to = MacIslandUi.Num(Math.Round(_toDisplay).ToString("0") + "%", 21, MacIslandPalette.Text);
        numbers.Children.Add(_to);
        stacked.Children.Add(numbers);

        _meter = new MacMeter(9) { CurrentBrand = drop.Reading.Brand, FillBrush = MacIslandPalette.ProviderFill(drop.Reading.Brand) };
        _meter.Jump(Math.Clamp(_fromDisplay, 0, 100));
        stacked.Children.Add(_meter);

        var caption = MacIslandUi.Text(
            drop.Reset
                ? (string.IsNullOrWhiteSpace(drop.Reading.Reset) ? "window reset" : "window reset · back in " + drop.Reading.Reset)
                : (string.IsNullOrWhiteSpace(drop.Reading.Reset) ? "usage fell" : "usage fell · resets in " + drop.Reading.Reset),
            10.5, MacIslandPalette.Text3, FontWeight.Medium);
        stacked.Children.Add(caption);
        Child = stacked;

        MacAnim.Add(this);
        _meter.Present(Math.Clamp(_toDisplay, 0, 100));
        _chipOpacity.To(1);
        _chipScale.To(1);
        MacAnim.Kick();
    }

    public bool Tick(double dt)
    {
        bool moving = false;
        if (Math.Abs(_toDisplay - _shown) > 0.05)
        {
            const double stiffness = 150, damping = 24;
            double accel = -stiffness * (_shown - _toDisplay) - damping * _velocity;
            _velocity += accel / 240.0;
            _shown += _velocity / 240.0;
            _to.Text = Math.Round(_shown).ToString("0") + "%";
            moving = true;
        }
        moving |= _chipOpacity.Step(dt);
        moving |= _chipScale.Step(dt);
        _deltaChip.Opacity = Ease.Clamp01(_chipOpacity.Value);
        if (_deltaChip.RenderTransform is ScaleTransform scale)
        {
            double value = Math.Max(0.2, _chipScale.Value);
            scale.ScaleX = value;
            scale.ScaleY = value;
        }
        return moving;
    }
}
