using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Island;
using Endbar.Core.Native;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

public enum IslandMode { Collapsed, Expanded, Notification, Hud }

/// <summary>
/// The island itself: a notch-sized pill that morphs into a panel. Every transition runs on the
/// shared spring pump, so opening, closing, switching pages and the usage-drop card all ease with
/// the same physical feel (and stop costing frames the moment they settle).
/// </summary>
public sealed class IslandShell : Grid, IIslandActions
{
    // ------------------------------------------------------------------ visuals
    private readonly Border _island;
    private readonly Border _glass;
    private readonly Border _tint;
    private readonly Border _rim;
    private readonly Grid _collapsed;
    private readonly Grid _expanded;
    private readonly Grid _toastHost;
    private readonly Grid _hudHost;
    private readonly Grid _pageHost;
    private readonly StackPanel _tabs;
    private readonly TextBlock _collapsedText;
    private readonly TextBlock _collapsedClock;
    private readonly Grid _collapsedMark;
    private readonly StackPanel _collapsedUsage;
    private readonly List<(TextBlock Percent, UsageMeter Meter)> _collapsedItems = new();
    private readonly Border _plate;
    private readonly TextBlock _headerClock;
    private readonly TextBlock _hudIconHost;
    private readonly UsageMeter _hudMeter;
    private readonly TextBlock _hudText;
    private readonly TextBlock _hudTitle;
    private readonly Grid _toastCardHost;

    // ------------------------------------------------------------------ motion
    private readonly Spring _width = new(IslandMetrics.CollapsedMinWidth) { Stiffness = 360, Damping = 32 };
    private readonly Spring _height = new(IslandMetrics.CollapsedHeight) { Stiffness = 360, Damping = 32 };
    private readonly Spring _radius = new(IslandMetrics.CollapsedRadius) { Stiffness = 360, Damping = 32 };
    private readonly Spring _collapsedOpacity = new(1) { Stiffness = 420, Damping = 34 };
    private readonly Spring _expandedOpacity = new(0) { Stiffness = 320, Damping = 32 };
    private readonly Spring _toastOpacity = new(0) { Stiffness = 320, Damping = 30 };
    private readonly Spring _toastShift = new(0) { Stiffness = 320, Damping = 30 };
    private readonly Spring _hudOpacity = new(0) { Stiffness = 420, Damping = 34 };
    private readonly Spring _collapsedShift = new(0) { Stiffness = 420, Damping = 34 };
    private readonly Spring _expandedShift = new(0) { Stiffness = 320, Damping = 32 };
    private readonly Spring _contentShift = new(0) { Stiffness = 320, Damping = 30 };
    private readonly Spring _contentOpacity = new(1) { Stiffness = 280, Damping = 28 };
    private readonly TranslateTransform _collapsedTransform = new();
    private readonly TranslateTransform _expandedTransform = new();
    private readonly TranslateTransform _contentTransform = new();
    private readonly TranslateTransform _toastTransform = new();
    private readonly TranslateTransform _hudTransform = new();
    private readonly DispatcherTimer _hoverExpand;
    private readonly DispatcherTimer _hoverCollapse;
    private readonly DispatcherTimer _outsideWatch;
    private readonly DispatcherTimer _toastTimer;
    private readonly DispatcherTimer _hudTimer;

    private readonly Dictionary<string, IIslandPage> _pages = new();
    private readonly Stack<UsageDrop> _dropQueue = new();
    private IIslandPage? _activePage;
    private IslandMode _mode = IslandMode.Collapsed;
    private IslandMode _restoreMode = IslandMode.Collapsed;
    private bool _pinned;
    private double _collapsedWidth = IslandMetrics.CollapsedMinWidth;
    private bool _pointerInside;
    private DateTime _pointerLeftAt = DateTime.MaxValue;
    private DateTime _lastGlass = DateTime.MinValue;
    private string _hudKind = "";

    /// <summary>Raised whenever the island's on-screen geometry changed (window updates its region).</summary>
    public event Action<Rect, double>? GeometryChanged;

    /// <summary>Raised when a text field needs real keyboard focus.</summary>
    public event Action? KeyboardWanted;

    public IslandMode Mode => _mode;

    /// <summary>Re-publish the current geometry (used after layout to refresh the window region).</summary>
    public void Reapply() => Apply();

    /// <summary>True when a point in shell coordinates is over the island's rounded body.</summary>
    private bool IsOverIsland(Point p)
    {
        double w = _island.ActualWidth, h = _island.ActualHeight;
        if (w <= 0 || h <= 0) return false;
        var origin = _island.TranslatePoint(new Point(0, 0), this);
        return p.X >= origin.X && p.X <= origin.X + w && p.Y >= origin.Y && p.Y <= origin.Y + h;
    }

    private void UpdateHover(Point p) => SetPointerInside(IsOverIsland(p));

    private void SetPointerInside(bool inside)
    {
        if (inside == _pointerInside) return;
        _pointerInside = inside;
        if (inside)
        {
            _pointerLeftAt = DateTime.MaxValue;
            if (_mode == IslandMode.Notification) { _toastTimer.Stop(); _toastTimer.Start(); }
            else if (_mode == IslandMode.Collapsed) { _hoverExpand.Stop(); _hoverExpand.Start(); }
        }
        else
        {
            _pointerLeftAt = DateTime.Now;
            _hoverExpand.Stop();
            if (_mode == IslandMode.Expanded) { _hoverCollapse.Stop(); _hoverCollapse.Start(); }
        }
    }

    /// <summary>True while the user has clicked the island open and it stays until dismissed.</summary>
    public bool IsPinned => _pinned;

    /// <summary>True while the pointer is over the island (the drop card pauses on hover).</summary>
    public bool IsPointerInside => _pointerInside;

    /// <summary>Current animated size (diagnostics / preview).</summary>
    public Size CurrentSize => new(_width.Value, _height.Value);

    public double PreferredHeightOfActive => _activePage?.PreferredHeight ?? -1;
    public bool IsExpanded => _mode is IslandMode.Expanded or IslandMode.Notification or IslandMode.Hud;

    public IslandShell()
    {
        ClipToBounds = false;
        Background = Brushes.Transparent;
        SnapsToDevicePixels = false;
        UseLayoutRounding = false;

        _island = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            ClipToBounds = true
        };
        var islandGrid = new Grid { ClipToBounds = true };
        _island.Child = islandGrid;

        _glass = new Border { CornerRadius = new CornerRadius(IslandMetrics.CollapsedRadius), ClipToBounds = true };
        islandGrid.Children.Add(_glass);

        _tint = new Border
        {
            CornerRadius = new CornerRadius(IslandMetrics.CollapsedRadius),
            Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x0B, 0x0B, 0x0D)),
            IsHitTestVisible = false
        };
        islandGrid.Children.Add(_tint);

        _rim = new Border
        {
            CornerRadius = new CornerRadius(IslandMetrics.CollapsedRadius),
            BorderThickness = new Thickness(1),
            BorderBrush = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0x3B, 0xFF, 0xFF, 0xFF), 0),
                    new GradientStop(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF), 0.5),
                    new GradientStop(Color.FromArgb(0x05, 0xFF, 0xFF, 0xFF), 1)
                }, new Point(0.2, 0), new Point(0.8, 1)),
            IsHitTestVisible = false
        };
        islandGrid.Children.Add(_rim);

        // ---------------------------------------------------------------- collapsed pill
        _collapsed = new Grid
        {
            Margin = new Thickness(16, 0, 14, 0),
            RenderTransform = _collapsedTransform,
            VerticalAlignment = VerticalAlignment.Center
        };
        _collapsed.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _collapsed.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _collapsed.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var mark = new Grid { Width = 16, Height = 16, Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center };
        mark.Children.Add(IslandGlyphs.Filled(IslandGlyphs.Sparkle, 15, IslandPalette.Accent));
        Grid.SetColumn(mark, 0);
        _collapsed.Children.Add(mark);
        _collapsedMark = mark;

        _collapsedText = IslandPalette.Txt("Endbar", 12, IslandPalette.Text, FontWeights.SemiBold);
        _collapsedText.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(_collapsedText, 1);
        _collapsed.Children.Add(_collapsedText);

        _collapsedUsage = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
        Grid.SetColumn(_collapsedUsage, 1);
        _collapsed.Children.Add(_collapsedUsage);

        _collapsedClock = IslandPalette.Num("", 12, IslandPalette.Text2);
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_collapsedClock);
        Grid.SetColumn(right, 2);
        _collapsed.Children.Add(right);
        islandGrid.Children.Add(_collapsed);

        // ---------------------------------------------------------------- expanded panel
        // Opaque plate: the pill sits behind the panel in the same layer stack, and without this it
        // shows through the panel's header gaps while the two cross-fade. It follows the island's
        // animated size and radius; as the panel's own background it left square corners.
        _plate = new Border { Background = new SolidColorBrush(Theme.ColorOf("Eb.Dock")), Opacity = 0, IsHitTestVisible = false };
        islandGrid.Children.Add(_plate);

        // Fixed final size: the page lays out once and the island clip reveals it, so the width
        // animation never reflows text or re-measures the panel every frame.
        _expanded = new Grid
        {
            Background = Brushes.Transparent,
            Width = IslandMetrics.ExpandedWidth,
            Height = IslandMetrics.ExpandedHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Opacity = 0,
            IsHitTestVisible = false,
            RenderTransform = _expandedTransform
        };
        _expanded.RowDefinitions.Add(new RowDefinition { Height = new GridLength(IslandMetrics.HeaderHeight) });
        _expanded.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = new Grid { Margin = new Thickness(14, 0, 12, 0) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _tabs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        BuildTabs();
        Grid.SetColumn(_tabs, 0);
        header.Children.Add(_tabs);

        var headerRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _headerClock = IslandPalette.Num("", 12, IslandPalette.Text2);
        _headerClock.Margin = new Thickness(0, 0, 8, 0);
        headerRight.Children.Add(IslandUi.IconButton(IslandGlyphs.Settings, () => AppCommands.OpenSettings(), 26, 13, null, "Settings"));
        headerRight.Children.Add(_headerClock);
        headerRight.Children.Add(IslandUi.IconButton(IslandGlyphs.Chevron, Collapse, 26, 12, null, "Collapse"));
        Grid.SetColumn(headerRight, 2);
        header.Children.Add(headerRight);
        Grid.SetRow(header, 0);
        _expanded.Children.Add(header);

        _pageHost = new Grid
        {
            Margin = new Thickness(IslandMetrics.PagePaddingX, 0, IslandMetrics.PagePaddingX, IslandMetrics.PagePaddingY),
            RenderTransform = _contentTransform
        };
        Grid.SetRow(_pageHost, 1);
        _expanded.Children.Add(_pageHost);
        // Canvas measures its child independently of the animated viewport.
        var pageViewport = new Canvas { ClipToBounds = true };
        pageViewport.Children.Add(_expanded);
        islandGrid.Children.Add(pageViewport);

        // ---------------------------------------------------------------- toast
        _toastHost = new Grid { Opacity = 0, IsHitTestVisible = false, RenderTransform = _toastTransform };
        _toastCardHost = new Grid();
        _toastHost.Children.Add(_toastCardHost);
        islandGrid.Children.Add(_toastHost);

        // ---------------------------------------------------------------- hud
        _hudHost = new Grid { Opacity = 0, IsHitTestVisible = false, RenderTransform = _hudTransform, Margin = new Thickness(20, 0, 20, 0) };
        _hudHost.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _hudHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _hudHost.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hudIcon = new Grid { Width = 26, Height = 26, VerticalAlignment = VerticalAlignment.Center };
        _hudIconHost = new TextBlock();
        hudIcon.Children.Add(IslandGlyphs.Icon(IslandGlyphs.Volume, 20, IslandPalette.Text, 1.5));
        _hudTitle = IslandPalette.Txt("Volume", 11, IslandPalette.Text2, FontWeights.SemiBold);
        _hudTitle.Margin = new Thickness(11, 0, 0, 0);
        var hudLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        hudLeft.Children.Add(hudIcon);
        hudLeft.Children.Add(_hudTitle);
        Grid.SetColumn(hudLeft, 0);
        _hudHost.Children.Add(hudLeft);

        _hudMeter = new UsageMeter { Height = 6, Thickness = 6, CornerRadius = 3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 14, 0) };
        Grid.SetColumn(_hudMeter, 1);
        _hudHost.Children.Add(_hudMeter);

        _hudText = IslandPalette.Num("", 12, IslandPalette.Text);
        Grid.SetColumn(_hudText, 2);
        _hudHost.Children.Add(_hudText);
        islandGrid.Children.Add(_hudHost);

        Children.Add(_island);

        // ---------------------------------------------------------------- input
        // Resting the pointer on the pill for a moment opens it; passing across must not.
        _hoverExpand = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _hoverExpand.Tick += (_, _) => { _hoverExpand.Stop(); if (_pointerInside && _mode == IslandMode.Collapsed) Expand(); };        _hoverCollapse = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(460) };
        _hoverCollapse.Tick += (_, _) =>
        {
            _hoverCollapse.Stop();
            if (_pointerInside || _pinned || _mode != IslandMode.Expanded) return;
            if (Keyboard.FocusedElement is TextBox) return;
            Collapse();
        };
        _outsideWatch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _outsideWatch.Tick += (_, _) => WatchOutside();

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6.4) };
        _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); if (!_pointerInside) DismissToast(); };
        _hudTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1750) };
        _hudTimer.Tick += (_, _) => { _hudTimer.Stop(); HideHud(); };

        // Hover means the pointer is over the island itself, not merely somewhere in the window:
        // the window is as tall as the open panel, and treating that as the hot zone made the
        // island pop open when the cursor only passed near it.
        MouseMove += (_, e) => UpdateHover(e.GetPosition(this));
        MouseLeave += (_, _) => SetPointerInside(false);
        MouseLeftButtonDown += (_, e) =>
        {
            if (_mode == IslandMode.Collapsed)
            {
                Expand();
                _pinned = true;
                _pointerLeftAt = DateTime.MaxValue;
                e.Handled = true;
            }
            else if (_mode == IslandMode.Expanded)
            {
                // Touching the panel means the user is working in it; keep it open.
                _pinned = true;
                _pointerLeftAt = DateTime.MaxValue;
            }
        };
        AllowDrop = true;
        DragOver += OnDragOver;
        Drop += OnDrop;

        AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, e) =>
        {
            if (e.NewFocus is TextBox) KeyboardWanted?.Invoke();
        }), true);

        IslandAnimationHub.Add(new ShellTick(this));
        ApplyStyle();
        Apply();
    }

    // ------------------------------------------------------------------ pages

    private void BuildTabs()
    {
        Register(new HomePage());
        Register(new AiPage());
        Register(new MusicPage());
        Register(new FocusPage());
        Register(new ClipboardPage());
        Register(new NotesPage());
        Register(new CalendarPage());
        Register(new ShelfPage());
        Register(new SystemPage());
        Register(new AppsPage());
        Register(new WidgetsPage());

        foreach (var page in _pages.Values)
        {
            var glyph = IslandGlyphs.Icon(page.Glyph, 15, IslandPalette.Text2, 1.45);
            var button = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(1, 0, 1, 0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Child = glyph,
                ToolTip = page.Title,
                Tag = page.Id
            };
            button.MouseLeftButtonDown += (_, e) => { e.Handled = true; ShowPage(page.Id); };
            _tabs.Children.Add(button);
        }
    }

    private void Register(IIslandPage page) => _pages[page.Id] = page;

    /// <summary>The tab the island opens on: the last one used, or Home on a fresh install.</summary>
    private string StartPage()
    {
        var saved = SettingsStore.Current.IslandPage;
        return !string.IsNullOrWhiteSpace(saved) && _pages.ContainsKey(saved) ? saved : "home";
    }

    public void ShowPage(string id)
    {
        if (!_pages.TryGetValue(id, out var page)) return;
        if (!IsExpanded) Expand();
        if (ReferenceEquals(page, _activePage)) return;

        _pinned = true;
        _pointerLeftAt = DateTime.MaxValue;
        SettingsStore.Current.IslandPage = page.Id;
        SettingsStore.Save();
        _activePage?.Deactivate();
        _activePage = page;
        page.Activate();
        _pageHost.Children.Clear();
        _pageHost.Children.Add(page.View);
        _expanded.Height = PageHeight();
        if (_mode == IslandMode.Expanded) _height.To(PageHeight());
        _contentOpacity.Jump(0.15);
        _contentShift.Jump(7);
        _contentOpacity.To(1);
        _contentShift.To(0);
        IslandAnimationHub.Kick();
        UpdateTabs();
    }

    /// <summary>Repaint the glass/tint for the current dock style.</summary>
    public void ApplyStyle()
    {
        var style = SettingsStore.Current.Style;
        bool glass = style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear;
        var baseColour = Theme.ColorOf("Eb.Dock");
        double alpha = style switch
        {
            DockStyle.Liquid => 0xB8,
            DockStyle.Ios => 0xC8,
            DockStyle.Clear => 0x9C,
            DockStyle.White => 0xFF,
            _ => 0xFF
        };
        _tint.Background = new SolidColorBrush(Color.FromArgb((byte)alpha, baseColour.R, baseColour.G, baseColour.B));
        _glass.Visibility = glass ? Visibility.Visible : Visibility.Collapsed;
        _rim.BorderThickness = new Thickness(glass ? 1.1 : 1);
    }

    private double PageHeight() => Math.Clamp(_activePage?.PreferredHeight ?? IslandMetrics.ExpandedHeight, 250, IslandMetrics.ExpandedHeight);

    private void UpdateTabs()
    {
        foreach (Border tab in _tabs.Children)
        {
            bool active = string.Equals(tab.Tag as string, _activePage?.Id, StringComparison.Ordinal);
            tab.Background = active ? IslandPalette.Alpha(Theme.Accent, 0.24) : Brushes.Transparent;
            if (tab.Child is System.Windows.Shapes.Path path)
                path.Stroke = active ? IslandPalette.Text : IslandPalette.Text2;
        }
    }

    // ------------------------------------------------------------------ state machine

    public void Expand()
    {
        if (_mode == IslandMode.Notification) { _toastTimer.Stop(); _restoreMode = IslandMode.Expanded; ExpandCore(); return; }
        if (_mode == IslandMode.Hud) HideHud();
        _restoreMode = IslandMode.Expanded;
        ExpandCore();
    }

    private void ExpandCore()
    {
        _mode = IslandMode.Expanded;
        // Stop at the preallocated window region. Overshoot would force native
        // region updates (and layered-window redraws) on consecutive frames.
        _width.Stiffness = 330; _width.Damping = 37;
        _height.Stiffness = 330; _height.Damping = 37;
        _width.To(IslandMetrics.ExpandedWidth);
        _height.To(PageHeight());
        _radius.To(IslandMetrics.ExpandedRadius);
        _collapsedOpacity.To(0);
        _collapsedShift.To(-6);
        _expandedOpacity.To(1);
        _expandedShift.To(0);
        _toastOpacity.To(0);
        _toastHost.IsHitTestVisible = false;
        _hudOpacity.To(0);
        _collapsed.IsHitTestVisible = false;
        _expanded.IsHitTestVisible = true;
        if (_activePage == null) ShowPage(StartPage());
        else _activePage.Activate();
        IslandAnimationHub.Kick();
        _outsideWatch.Start();
    }

    public void Collapse()
    {
        if (_mode == IslandMode.Collapsed) return;
        if (_mode == IslandMode.Notification) { _dropQueue.Clear(); }
        _toastTimer.Stop();
        _hudTimer.Stop();
        _toastHost.IsHitTestVisible = false;
        _toastOpacity.To(0);
        _hudOpacity.To(0);
        CollapseToPill();
    }

    private void CollapseToPill()
    {
        _mode = IslandMode.Collapsed;
        _pinned = false;
        _expandedOpacity.To(0);
        _expandedShift.To(-5);
        _collapsedOpacity.To(1);
        _collapsedShift.To(0);
        _collapsed.IsHitTestVisible = true;
        _expanded.IsHitTestVisible = false;
        _width.Stiffness = 420; _width.Damping = 34;
        _height.Stiffness = 420; _height.Damping = 34;
        _width.To(MeasureCollapsedWidth());
        _height.To(IslandMetrics.CollapsedHeight);
        _radius.To(IslandMetrics.CollapsedRadius);
        _activePage?.Deactivate();
        UpdateCollapsed();
        IslandAnimationHub.Kick();
        _outsideWatch.Stop();
    }

    public void ToggleExpanded()
    {
        if (_mode == IslandMode.Expanded && _pinned) Collapse(); else { _pinned = true; Expand(); }
    }

    private void WatchOutside()
    {
        if (_mode != IslandMode.Expanded) { _outsideWatch.Stop(); return; }
        if (Keyboard.FocusedElement is TextBox) return;
        if (IsMouseOver) return;
        // A pinned island is sticky: it closes on the chevron, Esc or the hotkey, not because the
        // pointer moved away to read the panel.
        if (_pinned) return;
        if (DateTime.Now - _pointerLeftAt > TimeSpan.FromMilliseconds(900) && !_pointerInside) Collapse();
    }

    // ------------------------------------------------------------------ usage drops

    public void ShowUsagePage() => ShowPage("ai");

    public void ShowUsageDrop(UsageDrop drop)
    {
        _dropQueue.Push(drop);
        if (_mode == IslandMode.Notification) return;   // the running card will move on
        ShowNextDrop();
    }

    private void ShowNextDrop()
    {
        if (_dropQueue.Count == 0) { RestoreAfterDrop(); return; }
        var drop = _dropQueue.Pop();
        _restoreMode = _mode == IslandMode.Hud ? _restoreMode : _mode;
        _mode = IslandMode.Notification;
        _panelHeld = true;

        var view = new UsageToastView(drop);
        ReleaseToastCards();
        _toastCardHost.Children.Add(view);
        _toastHost.IsHitTestVisible = true;
        _toastHost.Cursor = Cursors.Hand;
        _toastHost.MouseLeftButtonDown -= ToastClicked;
        _toastHost.MouseLeftButtonDown += ToastClicked;

        _collapsedOpacity.To(0);
        _expandedOpacity.To(0);
        _expanded.IsHitTestVisible = false;
        // Jump first: Jump also sets the target, so the old To(1)-then-Jump(0.35) order left the
        // card stuck at 35%. Critically damped so opacity never overshoots past 1 and clamps.
        _toastOpacity.Stiffness = 320; _toastOpacity.Damping = 36;
        _toastOpacity.Jump(0);
        _toastOpacity.To(1);
        _toastShift.Jump(6);
        _toastShift.To(0);
        _width.Stiffness = 300; _width.Damping = 28;
        _height.Stiffness = 300; _height.Damping = 28;
        _width.To(IslandMetrics.NotificationWidth);
        _height.To(IslandMetrics.NotificationHeight);
        _radius.To(IslandMetrics.NotificationRadius);
        _hudOpacity.To(0);
        IslandAnimationHub.Kick();

        _toastTimer.Stop();
        _toastTimer.Start();
        _outsideWatch.Stop();
    }

    private void ToastClicked(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        DismissToast();
    }

    public void DismissToast()
    {
        if (_mode != IslandMode.Notification) return;
        _toastTimer.Stop();
        _toastHost.IsHitTestVisible = false;
        // Leave faster than the island shrinks (critically damped, no bounce) so the fixed-size
        // card is gone before the shrinking outline starts clipping it.
        _toastOpacity.Stiffness = 900; _toastOpacity.Damping = 60;
        _toastOpacity.To(0);
        _toastShift.To(-4);
        IslandAnimationHub.Kick();
        if (_dropQueue.Count > 0)
        {
            // Give the first card a beat to leave before the next one lands.
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
            timer.Tick += (_, _) => { timer.Stop(); ShowNextDrop(); };
            timer.Start();
            return;
        }
        RestoreAfterDrop();
    }

    private void RestoreAfterDrop()
    {
        // A quota change is about the AI numbers, so land on that tab instead of snapping back
        // to the pill or to whatever page happened to be open.
        _mode = IslandMode.Collapsed;
        _pinned = true;
        ExpandCore();
        ShowPage("ai");
    }

    // ------------------------------------------------------------------ hud

    public void ShowHud(HudKind kind, double value, string? text = null)
    {
        _hudKind = kind.ToString();
        _hudTitle.Text = kind switch { HudKind.Volume => "Volume", HudKind.Brightness => "Brightness", _ => "Battery" };
        _hudIconHost.Text = "";
        if (_hudHost.Children[0] is StackPanel left && left.Children[0] is Grid iconHost)
        {
            iconHost.Children.Clear();
            var glyph = kind switch
            {
                HudKind.Volume => IslandGlyphs.Volume,
                HudKind.Brightness => IslandGlyphs.Brightness,
                _ => IslandGlyphs.Battery
            };
            iconHost.Children.Add(IslandGlyphs.Icon(glyph, 20, IslandPalette.Text, 1.5));
        }
        _hudMeter.Present(Math.Clamp(value, 0, 100));
        _hudText.Text = text ?? Math.Round(value) + "%";

        if (_mode == IslandMode.Notification) return;   // never push a drop card away
        _restoreMode = _mode == IslandMode.Hud ? _restoreMode : _mode;
        _mode = IslandMode.Hud;
        _panelHeld = true;
        _collapsedOpacity.To(0);
        _expandedOpacity.To(0);
        _expanded.IsHitTestVisible = false;
        _toastOpacity.To(0);
        _hudOpacity.To(1);
        _hudTransform.Y = 4;
        _width.Stiffness = 430; _width.Damping = 33;
        _height.Stiffness = 430; _height.Damping = 33;
        _width.To(IslandMetrics.HudWidth);
        _height.To(IslandMetrics.HudHeight);
        _radius.To(IslandMetrics.HudRadius);
        IslandAnimationHub.Kick();
        _hudTimer.Stop();
        _hudTimer.Start();
    }

    private void HideHud()
    {
        if (_mode != IslandMode.Hud) return;
        _hudOpacity.To(0);
        _hudTransform.Y = -3;
        _mode = IslandMode.Collapsed;
        if (_restoreMode == IslandMode.Expanded) { _mode = IslandMode.Collapsed; ExpandCore(); }
        else
        {
            _collapsedOpacity.To(1);
            _width.To(MeasureCollapsedWidth());
            _height.To(IslandMetrics.CollapsedHeight);
            _radius.To(IslandMetrics.CollapsedRadius);
            _collapsed.IsHitTestVisible = true;
            UpdateCollapsed();
        }
        IslandAnimationHub.Kick();
    }

    // ------------------------------------------------------------------ actions

    public void OpenPalette() => QuickPalette.ShowSingleton();

    public void Toast(string title, string subtitle)
    {
        _hudTitle.Text = title;
        _hudText.Text = subtitle;
        _hudMeter.Visibility = Visibility.Collapsed;
        if (_mode == IslandMode.Hud)
        {
            _hudIconHost.Text = "";
            _hudTimer.Stop();
            _hudTimer.Interval = TimeSpan.FromMilliseconds(2200);
            _hudTimer.Start();
            return;
        }
        ShowHud(HudKind.Volume, 0);
        _hudTitle.Text = title;
        _hudText.Text = subtitle;
        _hudMeter.Visibility = Visibility.Collapsed;
        _hudTimer.Stop();
        _hudTimer.Interval = TimeSpan.FromMilliseconds(2200);
        _hudTimer.Start();
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _hudMeter.Visibility = Visibility.Visible;
            _hudTimer.Interval = TimeSpan.FromMilliseconds(1750);
        }), DispatcherPriority.Background);
    }

    // ------------------------------------------------------------------ tick

    public void Tick()
    {
        var rt = AppRuntime.I;
        if (_mode == IslandMode.Expanded && _width.AtRest && _height.AtRest)
            _activePage?.Refresh(rt);
        UpdateCollapsed();
        _headerClock.Text = IslandUi.Clock(rt.Now, rt.Settings.Hour12);
        _collapsedClock.Text = IslandUi.Clock(rt.Now, rt.Settings.Hour12);
        CaptureGlass();
    }

    /// <summary>Quota windows the pill has room for.</summary>
    private const int PillUsages = 10;

    /// <summary>Above this many the pill tightens up, so ten still fit within the open panel's width.</summary>
    private const int RoomyUsages = 6;

    /// <summary>The windows worth a place in the pill: the tightest one of every provider first, then
    /// the next tightest of any. Shown in page order, so the numbers never trade places.</summary>
    private static List<UsageReading> PillReadings(IReadOnlyList<UsageReading> readings)
    {
        var connected = readings.Where(r => r.Connected).ToList();
        var first = connected.GroupBy(r => r.Provider).Select(g => g.MaxBy(r => r.Consumed)!).ToList();
        var chosen = first.Concat(connected.Except(first).OrderByDescending(r => r.Consumed))
            .Take(PillUsages).Select(r => r.Key).ToHashSet();
        return connected.Where(r => chosen.Contains(r.Key)).ToList();
    }

    private static string ShortWindow(string window) => window switch
    {
        "Weekly" => "wk",
        "Monthly" => "mo",
        "Rolling" => "5h",   // OpenCode's rolling window is five hours
        _ => window
    };

    private void UpdateCollapsed()
    {
        var rt = AppRuntime.I;
        // The pill reports quota, not media: the track title is deliberately not shown here.
        var usage = new List<UsageReading>();
        string text;
        if (TimeHub.PomoRunning)
        {
            text = (TimeHub.OnBreak ? "Break " : "Focus ") + TimeSpan.FromSeconds(TimeHub.PomoLeft(rt.Now)).ToString(@"mm\:ss");
        }
        else
        {
            var readings = AiUsageWatcher.I.Readings.Count > 0 ? AiUsageWatcher.I.Readings : AiUsageWatcher.I.Build();
            usage = PillReadings(readings);
            text = KeepAwake.Active ? KeepAwake.Label : "Endbar";
        }

        if (!ShowCollapsed(text, usage) || _mode != IslandMode.Collapsed) return;
        _width.To(MeasureCollapsedWidth());
        IslandAnimationHub.Kick();
    }

    private string _collapsedShown = "";

    /// <summary>Fill the pill with quota numbers, or with <paramref name="text"/> when there are
    /// none. Returns true when anything visible changed.</summary>
    private bool ShowCollapsed(string text, List<UsageReading> usage)
    {
        var displays = usage.Select(r => AiMeasure.FromUsed(r.Consumed)).ToList();
        var slots = string.Join("|", usage.Select(r => r.Key)) + "|" + AiMeasure.Word;
        var shown = usage.Count == 0 ? text : slots + "|" + string.Join("|", displays.Select(AiMeasure.Number));
        if (shown == _collapsedShown) return false;
        _collapsedShown = shown;

        bool quota = usage.Count > 0;
        _collapsedText.Text = text;
        _collapsedText.Visibility = _collapsedMark.Visibility = quota ? Visibility.Collapsed : Visibility.Visible;
        _collapsedUsage.Visibility = quota ? Visibility.Visible : Visibility.Collapsed;

        bool rebuild = !Equals(_collapsedUsage.Tag, slots);
        if (rebuild)
        {
            _collapsedUsage.Tag = slots;
            BuildCollapsedUsage(usage);
        }
        for (int i = 0; i < _collapsedItems.Count; i++)
        {
            var (percent, meter) = _collapsedItems[i];
            var number = AiMeasure.Number(displays[i]);
            percent.Text = usage.Count > RoomyUsages ? number.TrimEnd('%') : number;
            if (rebuild) meter.Jump(displays[i]); else meter.Present(displays[i]);
        }
        return true;
    }

    /// <summary>One badge per provider, then a small "5h 90%" over a bar for each of its windows. The
    /// bar colour says which way to read it: green is left, red is used.</summary>
    private void BuildCollapsedUsage(List<UsageReading> usage)
    {
        foreach (var (_, meter) in _collapsedItems) IslandAnimationHub.Remove(meter);
        _collapsedItems.Clear();
        _collapsedUsage.Children.Clear();
        bool tight = usage.Count > RoomyUsages;
        foreach (var provider in usage.GroupBy(r => r.Provider))
        {
            var badge = AiBrands.Badge(provider.First().Brand, 16);
            badge.Margin = new Thickness(0, 0, tight ? 5 : 7, 0);
            badge.VerticalAlignment = VerticalAlignment.Center;
            _collapsedUsage.Children.Add(badge);
            foreach (var reading in provider)
            {
                var label = IslandPalette.Txt(ShortWindow(reading.Window), tight ? 9 : 9.5, IslandPalette.Text2, FontWeights.Medium);
                label.Margin = new Thickness(0, 0, tight ? 3 : 4, 0);
                var percent = IslandPalette.Num("", 11.5, IslandPalette.Text);
                var line = new StackPanel { Orientation = Orientation.Horizontal };
                line.Children.Add(label);
                line.Children.Add(percent);
                var meter = new UsageMeter
                {
                    Height = 4, Thickness = 4, CornerRadius = 2, ShowMarker = false,
                    FillBrush = IslandPalette.MeasureFill, GhostBrush = IslandPalette.MeasureGhost,
                    Margin = new Thickness(0, 2, 0, 0)
                };
                var item = new StackPanel { MinWidth = tight ? 30 : 40, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, tight ? 8 : 11, 0) };
                item.Children.Add(line);
                item.Children.Add(meter);
                _collapsedUsage.Children.Add(item);
                _collapsedItems.Add((percent, meter));
            }
        }
    }

    private double MeasureCollapsedWidth()
    {
        FrameworkElement shown = _collapsedUsage.Visibility == Visibility.Visible ? _collapsedUsage : _collapsedText;
        shown.Measure(new Size(double.PositiveInfinity, IslandMetrics.CollapsedHeight));
        double mark = _collapsedMark.Visibility == Visibility.Visible ? 16 + 9 : 0;
        double content = _collapsed.Margin.Left + mark + shown.DesiredSize.Width + 42 + _collapsed.Margin.Right;
        _collapsedWidth = Math.Clamp(Math.Ceiling(content), IslandMetrics.CollapsedMinWidth, IslandMetrics.CollapsedMaxWidth);
        return _collapsedWidth;
    }

    // ------------------------------------------------------------------ glass

    private void CaptureGlass()
    {
        if ((DateTime.UtcNow - _lastGlass).TotalMilliseconds < 420) return;
        // A screen grab plus blur on the UI thread drops frames; never do it mid-morph.
        if (IslandAnimationHub.Running) return;
        _lastGlass = DateTime.UtcNow;
        var settings = SettingsStore.Current;
        if (settings.Style is not (DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear)) return;
        try
        {
            var window = Window.GetWindow(this);
            if (window == null) return;
            var origin = _island.PointToScreen(new Point(0, 0));
            double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
            int w = (int)Math.Max(1, _island.ActualWidth * dpi);
            int h = (int)Math.Max(1, _island.ActualHeight * dpi);
            var bitmap = DesktopBackdrop.CaptureScreenRegion((int)origin.X, (int)origin.Y, w, h);
            if (bitmap == null) return;
            var blurred = DesktopBackdrop.Blur(bitmap, 9, 0.5);
            var source = DesktopBackdrop.ToBitmapSource(blurred);
            _glass.Background = new ImageBrush(source) { Stretch = Stretch.Fill, Opacity = 1 };
            bitmap.Dispose();
            blurred.Dispose();
        }
        catch { }
    }

    // ------------------------------------------------------------------ drag & drop

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        int added = FileShelf.I.Add(paths);
        if (added > 0)
        {
            ShowPage("shelf");
            Toast("Shelf", added + (added == 1 ? " file kept" : " files kept"));
        }
        e.Handled = true;
    }

    // ------------------------------------------------------------------ frame apply

    /// <summary>How much longer the open/close zoom takes than its raw springs. At 1 it covered 90% of
    /// the distance in about 12 frames, which reads as a jump however steady the frames are.</summary>
    internal const double ZoomSlowdown = 1.7;

    internal bool Step(double dt)
    {
        bool moving = false;
        // Tab changes keep their own pace, and a volume/brightness HUD has to answer the key press.
        moving |= _contentShift.Step(dt);
        moving |= _contentOpacity.Step(dt);
        // Slowing the clock rather than each spring keeps size, fades and shifts in step.
        if (_mode != IslandMode.Hud) dt /= ZoomSlowdown;
        moving |= _width.Step(dt);
        moving |= _height.Step(dt);
        moving |= _radius.Step(dt);
        moving |= _collapsedOpacity.Step(dt);
        moving |= _expandedOpacity.Step(dt);
        moving |= _toastOpacity.Step(dt);
        moving |= _toastShift.Step(dt);
        moving |= _hudOpacity.Step(dt);
        moving |= _collapsedShift.Step(dt);
        moving |= _expandedShift.Step(dt);
        if (moving) Apply();
        else SettleRegion();
        if (_mode != IslandMode.Notification && _toastOpacity.AtRest && _toastOpacity.Target <= 0)
            ReleaseToastCards();
        return moving;
    }

    private void Apply()
    {
        double w = Math.Max(60, _width.Value);
        double h = Math.Max(24, _height.Value);
        double r = Math.Clamp(_radius.Value, 8, h / 2);

        _island.Width = w;
        _island.Height = h;
        _island.CornerRadius = new CornerRadius(r);
        _glass.CornerRadius = new CornerRadius(r);
        _tint.CornerRadius = new CornerRadius(r);
        _rim.CornerRadius = new CornerRadius(r);
        _plate.CornerRadius = new CornerRadius(r);

        // The drop card and whatever is under it take turns on the one spring: the pill or panel is
        // only drawn below CardSwap and the card only above it. A plain cross-fade left both
        // readable on top of each other for a quarter of a second.
        const double CardSwap = 0.35;
        double card = _toastOpacity.Value;
        double cardGate = 1 - Ease.Clamp01((card - 0.05) / (CardSwap - 0.05));
        _collapsed.Opacity = Ease.Clamp01(_collapsedOpacity.Value) * cardGate;
        // Reveal the panel by height, not by width: a long track title can make the collapsed pill
        // almost as wide as the panel, and a width test then lets the tab strip show through it.
        double reveal = Ease.Clamp01((_height.Value - IslandMetrics.CollapsedHeight) / 120.0);
        // The card and the HUD also make the island taller, which is no reason to show the panel:
        // there it follows its own fade until that has caught up with the height again.
        if (_panelHeld)
        {
            double fade = Ease.Clamp01(_expandedOpacity.Value);
            if (_mode == IslandMode.Expanded && fade >= reveal) _panelHeld = false;
            else reveal = Math.Min(reveal, fade);
        }
        _expanded.Opacity = _plate.Opacity = reveal * cardGate;
        _toastHost.Opacity = Ease.Clamp01((card - CardSwap) / (1 - CardSwap));
        _toastTransform.Y = _toastShift.Value;
        _hudHost.Opacity = Ease.Clamp01(_hudOpacity.Value);
        _collapsedTransform.Y = _collapsedShift.Value;
        _expandedTransform.Y = _expandedShift.Value;
        _contentTransform.Y = _contentShift.Value;
        _pageHost.Opacity = Ease.Clamp01(_contentOpacity.Value);

        // One window region for the whole morph. Growing it monotonically still called
        // SetWindowRgn several times per animation, and each call forces the layered window to
        // redraw - that was the visible stutter. Covering the largest panel the island can reach
        // means no region call during the springs; the exact rounded shape is published at rest.
        bool settled = _width.AtRest && _height.AtRest && _radius.AtRest;
        if (settled) { PublishRegion(w, h, r); return; }
        double regionW = IslandMetrics.ExpandedWidth + 4;
        double regionH = IslandMetrics.ExpandedHeight + 4;
        if (_regionW >= regionW - 0.5 && _regionH >= regionH - 0.5) return;
        PublishRegion(regionW, regionH, 0);
    }

    /// <summary>Set while a card or HUD has the island, so height alone does not reveal the panel.</summary>
    private bool _panelHeld;

    private double _regionW, _regionH, _regionRadius;

    /// <summary>Last published window region size (diagnostics).</summary>
    public string RegionSize => $"{_regionW:0}x{_regionH:0}";
    private double _lastPaintW, _lastPaintH;

    /// <summary>Drop cards still in the tree (diagnostics).</summary>
    internal int ToastCardCount => _toastCardHost.Children.Count;

    private void PublishRegion(double w, double h, double r)
    {
        _regionW = w;
        _regionH = h;
        _regionRadius = r;
        GeometryChanged?.Invoke(new Rect((ActualWidth - w) / 2, 0, w, h), r);
    }

    /// <summary>Called on the frame the island comes to rest: trim the region to the exact shape.</summary>
    private void SettleRegion()
    {
        double w = Math.Max(60, _width.Value), h = Math.Max(24, _height.Value);
        double radius = Math.Clamp(_radius.Value, 8, h / 2);
        if (Math.Abs(w - _regionW) < 0.4 && Math.Abs(h - _regionH) < 0.4 &&
            Math.Abs(radius - _regionRadius) < 0.4) return;
        PublishRegion(w, h, radius);
    }

    /// <summary>Take finished drop cards out of the tree and the frame pump, so old cards (and
    /// their meters) are not walked every frame for the rest of the session.</summary>
    private void ReleaseToastCards()
    {
        if (_toastCardHost.Children.Count == 0) return;
        foreach (var card in _toastCardHost.Children.OfType<UsageToastView>().ToList()) card.Release();
        _toastCardHost.Children.Clear();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Apply();
    }

    private sealed class ShellTick : IIslandTick
    {
        private readonly IslandShell _shell;
        public ShellTick(IslandShell shell) => _shell = shell;
        public bool Tick(double dt) => _shell.Step(dt);
    }
}
