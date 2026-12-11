using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Native;
using Endbar.UI.Widgets;

namespace Endbar.UI;

/// <summary>The dock itself: one rounded glass bar holding apps and widgets.</summary>
public sealed class DockBar : Grid
{
    private readonly AppSettings _settings;
    private readonly double _tileH;
    private readonly StackPanel _items;
    private readonly ScrollViewer _scroller;
    private readonly Border _glass;
    private readonly Border _tint;
    private readonly Border _highlight;
    private readonly StackPanel _leftApps = new() { Orientation = Orientation.Horizontal };
    private readonly StackPanel _widgets = new() { Orientation = Orientation.Horizontal };
    private readonly List<AppTile> _appTiles = new();
    private readonly List<WidgetSlot> _slots = new();
    private readonly DispatcherTimer _magnifyTimer;
    private Border? _divider;
    private double _mousePos = double.MaxValue;
    private readonly Dictionary<FrameworkElement, double> _targets = new();
    private readonly Dictionary<FrameworkElement, double> _scales = new();
    public bool HasCursor { get; private set; }

    public event Action<WidgetSlot>? WidgetClicked;
    public event Action<StartApp>? AppClicked;
    public event Action<StartApp, Point>? AppRightClicked;
    public event Action<Point>? BarRightClicked;
    public event Action? StartClicked;
    public event Action? BarDragRequested;

    private Point _pressPoint;
    private bool _pressed;
    private bool _resizing;

    /// <summary>Screen coordinate of the dragged end on the dock's long axis; bool = drag finished.</summary>
    public event Action<double, bool>? ResizeDrag;
    public event Action? ResizeReset;

    private const double ResizeGrip = 9;

    private bool InResizeZone(Point p) =>
        !_settings.Locked && !_settings.FullWidth &&
        (_settings.IsVertical
            ? ActualHeight > 0 && (p.Y <= ResizeGrip || p.Y >= ActualHeight - ResizeGrip)
            : ActualWidth > 0 && (p.X <= ResizeGrip || p.X >= ActualWidth - ResizeGrip));

    public DockBar(AppSettings settings)
    {
        _settings = settings;
        _tileH = settings.DockTileThickness;
        var radius = new CornerRadius(settings.DockHeight * 0.4);

        _glass = new Border
        {
            CornerRadius = radius,
            BorderBrush = (Brush)Application.Current.FindResource("Eb.DockBorder"),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect
            {
                BlurRadius = 26,
                ShadowDepth = 10,
                Direction = 270,
                Opacity = 0.45,
                Color = Colors.Black
            }
        };

        _tint = new Border { CornerRadius = radius, IsHitTestVisible = false };

        _items = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,   // centred when the bar is stretched wider
            Margin = new Thickness(settings.DockPadding)
        };
        _leftApps.VerticalAlignment = VerticalAlignment.Center;
        _widgets.VerticalAlignment = VerticalAlignment.Center;
        _items.Children.Add(_leftApps);
        _items.Children.Add(_widgets);

        _scroller = new ScrollViewer
        {
            Content = _items,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            PanningMode = PanningMode.HorizontalOnly,
            Focusable = false,
            IsTabStop = false
        };

        _highlight = new Border
        {
            CornerRadius = radius,
            IsHitTestVisible = false,
            BorderThickness = new Thickness(1),
            BorderBrush = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0x3D, 0xFF, 0xFF, 0xFF), 0),
                    new GradientStop(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF), 0.45),
                    new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1)
                }, new Point(0.5, 0), new Point(0.5, 1))
        };
        Children.Add(_glass);
        Children.Add(_tint);
        Children.Add(_highlight);
        Children.Add(_scroller);

        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;

        _magnifyTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        _magnifyTimer.Tick += (_, _) => StepMagnification();
        // runs only while the pointer is over app icons (see OnBarMouseMove / StepMagnification)

        MouseMove += OnBarMouseMove;
        MouseLeave += (_, _) => { HasCursor = false; _mousePos = double.MaxValue; };
        MouseRightButtonUp += (_, e) =>
        {
            var screen = PointToScreen(e.GetPosition(this));
            BarRightClicked?.Invoke(screen);
            e.Handled = true;
        };
        PreviewMouseWheel += (_, e) =>
        {
            if (_settings.IsVertical)
            {
                if (_scroller.ScrollableHeight <= 0) return;
                _scroller.ScrollToVerticalOffset(_scroller.VerticalOffset - e.Delta * 0.6);
            }
            else
            {
                if (_scroller.ScrollableWidth <= 0) return;
                _scroller.ScrollToHorizontalOffset(_scroller.HorizontalOffset - e.Delta * 0.6);
            }
            e.Handled = true;
        };
        // Drag either end to resize along the dock's long axis.
        PreviewMouseMove += (_, e) =>
        {
            if (_resizing)
            {
                var p = PointToScreen(e.GetPosition(this));
                ResizeDrag?.Invoke(_settings.IsVertical ? p.Y : p.X, false);
                e.Handled = true;
                return;
            }
            if (_gestureSlot != null) return;   // a widget drag owns the cursor
            Cursor = InResizeZone(e.GetPosition(this))
                ? (_settings.IsVertical ? Cursors.SizeNS : Cursors.SizeWE)
                : Cursors.Arrow;
        };
        PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (!InResizeZone(e.GetPosition(this))) return;
            e.Handled = true;
            if (e.ClickCount == 2) { ResizeReset?.Invoke(); return; }
            _resizing = true;
            CaptureMouse();
        };
        PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (!_resizing) return;
            _resizing = false;
            ReleaseMouseCapture();
            var p = PointToScreen(e.GetPosition(this));
            ResizeDrag?.Invoke(_settings.IsVertical ? p.Y : p.X, true);
            e.Handled = true;
        };
        LostMouseCapture += (_, _) => _resizing = false;

        MouseLeftButtonDown += (_, e) =>
        {
            _pressed = true;
            _pressPoint = e.GetPosition(this);
        };
        MouseLeftButtonUp += (_, _) => _pressed = false;
        MouseMove += (_, e) =>
        {
            if (!_pressed) return;
            if (Editing) { _pressed = false; return; }   // arranging widgets never moves the dock
            var p = e.GetPosition(this);
            if (Math.Abs(p.X - _pressPoint.X) > 8 || Math.Abs(p.Y - _pressPoint.Y) > 8)
            {
                _pressed = false;
                BarDragRequested?.Invoke();
            }
        };
        Cursor = Cursors.Arrow;

        // Edit (unlocked) mode: drag a widget to reorder it, drag its trailing edge to resize it.
        // Registered after the bar-end resize handlers, which win inside their grip zones.
        PreviewMouseLeftButtonDown += OnEditPress;
        PreviewMouseMove += OnEditMove;
        PreviewMouseLeftButtonUp += OnEditRelease;
        LostMouseCapture += (_, _) => EndEditGesture();

        Build();
        ApplyStyle();
    }

    // ------------------------------------------------------------------ edit (unlocked) mode

    public bool Editing { get; private set; }
    public event Action<bool>? EditingChanged;
    /// <summary>Raised synchronously while a widget is being resized, so the window can re-fit at once.</summary>
    public event Action? LengthChanging;
    /// <summary>Widget order or sizes changed and should be saved.</summary>
    public event Action? WidgetsArranged;

    private WidgetSlot? _gestureSlot;
    private bool _gestureResize;
    private bool _gestureMoved;
    private Point _gestureStart;      // _widgets coordinates
    private double _grabLeading;      // pointer distance from the slot's leading edge (dock px)
    private double _grabTrailing;     // pointer distance from the slot's trailing edge (dock px)
    private Border? _doneButton;

    public void SetEditing(bool editing)
    {
        if (Editing == editing) return;
        EndEditGesture();
        Editing = editing;
        foreach (var slot in _slots)
        {
            slot.SetEditing(editing);
            slot.Refresh();   // hidden widgets show (dimmed) while editing so they can be arranged too
        }
        SyncDoneButton();
        UpdateLayout();
        LayoutChanged?.Invoke();
        EditingChanged?.Invoke(editing);
    }

    private void SyncDoneButton()
    {
        if (!Editing)
        {
            if (_doneButton != null) _items.Children.Remove(_doneButton);
            _doneButton = null;
            return;
        }
        if (_doneButton == null)
        {
            _doneButton = new Border
            {
                Background = Theme.Brush("Eb.Accent"),
                Cursor = Cursors.Hand,
                ToolTip = "Lock widgets",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = "Done",
                    Foreground = Brushes.White,
                    FontFamily = Ui.TxtFont,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            _doneButton.MouseLeftButtonDown += (_, e) => e.Handled = true;   // not a dock drag
            _doneButton.MouseLeftButtonUp += (_, e) => { e.Handled = true; SetEditing(false); };
            _items.Children.Add(_doneButton);
        }
        bool vertical = _settings.IsVertical;
        _doneButton.Width = vertical ? _tileH - 4 : double.NaN;
        _doneButton.Height = vertical ? 26 : _tileH * 0.62;
        _doneButton.Padding = vertical ? new Thickness(0) : new Thickness(13, 0, 13, 0);
        _doneButton.CornerRadius = new CornerRadius(vertical ? 9 : _tileH * 0.31);
        _doneButton.Margin = StackMargin(0.5);
    }

    /// <summary>The slot under the pointer, counting half of the gap on either side.</summary>
    private WidgetSlot? SlotAt(MouseEventArgs e)
    {
        bool vertical = _settings.IsVertical;
        double slack = _settings.Spacing * 0.5;
        foreach (var slot in _slots)
        {
            if (slot.Visibility != Visibility.Visible) continue;
            var p = e.GetPosition(slot);
            double along = vertical ? p.Y : p.X, across = vertical ? p.X : p.Y;
            double length = vertical ? slot.ActualHeight : slot.ActualWidth;
            double thick = vertical ? slot.ActualWidth : slot.ActualHeight;
            if (along >= -slack && along <= length + slack && across >= 0 && across <= thick) return slot;
        }
        return null;
    }

    private void OnEditPress(object sender, MouseButtonEventArgs e)
    {
        if (!Editing || e.Handled) return;
        var slot = SlotAt(e);
        if (slot == null) return;
        e.Handled = true;
        bool vertical = _settings.IsVertical;
        var p = e.GetPosition(slot);
        if (slot.InGrip(p))
        {
            if (e.ClickCount == 2)
            {
                slot.SetLength(null);   // back to the widget's own size
                UpdateLayout();
                LengthChanging?.Invoke();
                LayoutChanged?.Invoke();
                WidgetsArranged?.Invoke();
                return;
            }
            _gestureResize = true;
            _grabTrailing = vertical ? slot.ActualHeight - p.Y : slot.ActualWidth - p.X;
        }
        else
        {
            _gestureResize = false;
            _grabLeading = vertical ? p.Y : p.X;
        }
        _gestureSlot = slot;
        _gestureMoved = false;
        _gestureStart = e.GetPosition(_widgets);
        // the captured bar decides the cursor until release
        Cursor = _gestureResize ? (vertical ? Cursors.SizeNS : Cursors.SizeWE) : Cursors.SizeAll;
        CaptureMouse();
    }

    private void OnEditMove(object sender, MouseEventArgs e)
    {
        var slot = _gestureSlot;
        if (slot == null || e.Handled) return;
        if (e.LeftButton != MouseButtonState.Pressed) { EndEditGesture(); return; }
        e.Handled = true;
        var now = e.GetPosition(_widgets);
        if (!_gestureMoved)
        {
            if (Math.Abs(now.X - _gestureStart.X) < 3 && Math.Abs(now.Y - _gestureStart.Y) < 3) return;
            _gestureMoved = true;
            if (!_gestureResize) LiftSlot(slot, true);
        }
        // pointer in screen pixels as of this event; resizing moves the dock under it
        if (_gestureResize) ResizeSlotTo(slot, PointToScreen(e.GetPosition(this)));
        else DragSlotTo(slot, now);
    }

    private void OnEditRelease(object sender, MouseButtonEventArgs e)
    {
        if (_gestureSlot == null) return;
        e.Handled = true;
        EndEditGesture();
    }

    private void EndEditGesture()
    {
        var slot = _gestureSlot;
        if (slot == null) return;
        _gestureSlot = null;          // first: releasing capture re-enters through LostMouseCapture
        bool moved = _gestureMoved;
        bool resize = _gestureResize;
        _gestureMoved = false;
        _gestureResize = false;
        if (!resize) LiftSlot(slot, false);
        Cursor = Cursors.Arrow;
        if (IsMouseCaptured) ReleaseMouseCapture();
        if (!moved) return;
        if (!resize) SyncInstanceOrder();
        LayoutChanged?.Invoke();
        WidgetsArranged?.Invoke();
    }

    /// <summary>Resize so the slot's trailing edge (plus the grab offset) lands on <paramref name="pointer"/> (screen px).</summary>
    private void ResizeSlotTo(WidgetSlot slot, Point pointer)
    {
        bool vertical = _settings.IsVertical;
        var dpi = VisualTreeHelper.GetDpi(this);
        double perDip = vertical ? dpi.DpiScaleY : dpi.DpiScaleX;
        // The dock re-centres as a widget grows, which moves the widget's leading edge as well;
        // a few steps settle the trailing edge under the pointer.
        for (int i = 0; i < 5; i++)
        {
            var lead = slot.PointToScreen(new Point(0, 0));
            double along = (vertical ? pointer.Y - lead.Y : pointer.X - lead.X) / perDip + _grabTrailing;
            double before = slot.Length;
            slot.SetLength(along / slot.Scale);
            if (Math.Abs(slot.Length - before) < 0.1) break;
            UpdateLayout();
            LengthChanging?.Invoke();
        }
    }

    private void DragSlotTo(WidgetSlot slot, Point pointer)
    {
        bool vertical = _settings.IsVertical;
        double along = vertical ? pointer.Y : pointer.X;
        double length = vertical ? slot.ActualHeight : slot.ActualWidth;
        double centre = along - _grabLeading + length / 2;

        // first neighbour whose centre lies past the dragged widget's centre
        WidgetSlot? before = null;
        foreach (var other in _slots)
        {
            if (other == slot || other.Visibility != Visibility.Visible) continue;
            var o = VisualTreeHelper.GetOffset(other);
            double otherCentre = vertical ? o.Y + other.ActualHeight / 2 : o.X + other.ActualWidth / 2;
            if (centre < otherCentre) { before = other; break; }
        }
        var rest = _slots.Where(s => s != slot).ToList();
        int to = before != null ? rest.IndexOf(before) : rest.Count;
        int from = _slots.IndexOf(slot);
        if (to != from)
        {
            _slots.RemoveAt(from);
            _slots.Insert(to, slot);
            _widgets.Children.Remove(slot);
            _widgets.Children.Insert(to, slot);
            _widgets.UpdateLayout();
        }

        // keep the lifted widget under the pointer (GetOffset is its layout spot, transform excluded)
        var spot = VisualTreeHelper.GetOffset(slot);
        double offset = along - _grabLeading - (vertical ? spot.Y : spot.X);
        if (slot.RenderTransform is TranslateTransform t)
        {
            t.X = vertical ? 0 : offset;
            t.Y = vertical ? offset : 0;
        }
    }

    /// <summary>
    /// Self-test entry (--selftest-edit): runs a press on <paramref name="grabInSlot"/>, one move to
    /// <paramref name="toInWidgets"/> and the release, through the same code a real mouse drives.
    /// </summary>
    internal void TestGesture(WidgetSlot slot, Point grabInSlot, Point toInWidgets)
    {
        bool vertical = _settings.IsVertical;
        _gestureSlot = slot;
        _gestureResize = slot.InGrip(grabInSlot);
        _gestureMoved = true;
        if (_gestureResize)
        {
            _grabTrailing = vertical ? slot.ActualHeight - grabInSlot.Y : slot.ActualWidth - grabInSlot.X;
            ResizeSlotTo(slot, _widgets.PointToScreen(toInWidgets));
        }
        else
        {
            _grabLeading = vertical ? grabInSlot.Y : grabInSlot.X;
            LiftSlot(slot, true);
            DragSlotTo(slot, toInWidgets);
        }
        EndEditGesture();
    }

    private static void LiftSlot(WidgetSlot slot, bool lifted)
    {
        Panel.SetZIndex(slot, lifted ? 10 : 0);
        slot.RenderTransform = lifted ? new TranslateTransform() : Transform.Identity;
        slot.Effect = lifted
            ? new DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Direction = 270, Opacity = 0.6, Color = Colors.Black }
            : null;
    }

    /// <summary>
    /// Write the dock order back to the settings. Instances that could not be built (unknown ids)
    /// keep their positions; the built ones fill their own positions in dock order.
    /// </summary>
    private void SyncInstanceOrder()
    {
        var list = _settings.Widgets;
        var placed = _slots.Select(s => s.Instance).ToList();
        var positions = new List<int>();
        for (int i = 0; i < list.Count; i++)
            if (placed.Any(p => ReferenceEquals(p, list[i]))) positions.Add(i);
        for (int i = 0; i < positions.Count && i < placed.Count; i++) list[positions[i]] = placed[i];
    }

    public void SetGlassImage(BitmapSource? image)
    {
        if (image == null) return;
        _glass.Background = new ImageBrush(image) { Stretch = Stretch.Fill };
    }

    /// <summary>Space between neighbours on the bar; the axis follows the dock edge.</summary>
    private Thickness StackMargin(double factor) => _settings.IsVertical
        ? new Thickness(0, _settings.Spacing * factor, 0, _settings.Spacing * factor)
        : new Thickness(_settings.Spacing * factor, 0, _settings.Spacing * factor, 0);

    private void ApplyDividerStyle(Border divider)
    {
        divider.Width = _settings.IsVertical ? _tileH * 0.42 : 1;
        divider.Height = _settings.IsVertical ? 1 : _tileH * 0.42;
        divider.Margin = _settings.IsVertical
            ? new Thickness(0, _settings.Spacing * 0.9, 0, _settings.Spacing * 0.9)
            : new Thickness(_settings.Spacing * 0.9, 0, _settings.Spacing * 0.9, 0);
    }

    private Border CreateDivider()
    {
        var divider = new Border
        {
            Background = (Brush)Application.Current.FindResource("Eb.Line"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        ApplyDividerStyle(divider);
        return divider;
    }

    /// <summary>
    /// Mirrors the bar for its current edge: rows for Top/Bottom, columns for Left/Right.
    /// Called on every geometry pass so switching edges needs no dock restart.
    /// </summary>
    public void SyncEdge()
    {
        bool vertical = _settings.IsVertical;
        var orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        _items.Orientation = orientation;
        _leftApps.Orientation = orientation;
        _widgets.Orientation = orientation;

        _scroller.HorizontalScrollBarVisibility = vertical ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden;
        _scroller.VerticalScrollBarVisibility = vertical ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled;
        _scroller.PanningMode = vertical ? PanningMode.VerticalOnly : PanningMode.HorizontalOnly;

        _highlight.BorderBrush = vertical
            ? new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0x3D, 0xFF, 0xFF, 0xFF), 0),
                    new GradientStop(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF), 0.45),
                    new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1)
                }, new Point(0, 0.5), new Point(1, 0.5))
            : new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0x3D, 0xFF, 0xFF, 0xFF), 0),
                    new GradientStop(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF), 0.45),
                    new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1)
                }, new Point(0.5, 0), new Point(0.5, 1));

        if (_glass.Effect is DropShadowEffect shadow)
        {
            // cast away from the screen edge the dock hugs
            shadow.Direction = _settings.Edge switch
            {
                DockEdge.Left => 0,
                DockEdge.Right => 180,
                _ => 270
            };
        }

        foreach (var tile in _appTiles) tile.Margin = StackMargin(0.25);
        foreach (var slot in _slots)
        {
            slot.Margin = StackMargin(0.5);
            slot.SetVertical(vertical, _tileH);
        }
        if (_divider != null) ApplyDividerStyle(_divider);
        if (_doneButton != null) SyncDoneButton();
    }

    public void ApplyStyle()
    {
        var style = _settings.Style;
        var isGlass = style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear;
        if (isGlass)
        {
            if (_glass.Background is not ImageBrush) _glass.Background = Brushes.Transparent;
            _tint.Background = new SolidColorBrush(Theme.ColorOf("Eb.Dock"));
        }
        else
        {
            _tint.Background = null;
            _glass.Background = new SolidColorBrush(Theme.ColorOf("Eb.Dock"));
        }
        _glass.BorderBrush = (Brush)Application.Current.FindResource("Eb.DockBorder");
    }

    public void Build()
    {
        SyncEdge();
        _leftApps.Children.Clear();
        _widgets.Children.Clear();
        _appTiles.Clear();
        _slots.Clear();
        _divider = null;

        AppsService.I.Scan();
        AppsService.I.ReloadIcons();

        // Endbar complements the Windows taskbar: no Start button or app icons unless asked for
        var pinned = _settings.ShowAppIcons ? BuildPinnedList() : new List<StartApp>();
        if (_settings.ShowAppIcons)
        {
            var start = new StartTile(_tileH);
            start.MouseLeftButtonUp += (_, _) => StartClicked?.Invoke();
            if (_settings.Locked) start.Cursor = Cursors.Arrow;
            _leftApps.Children.Add(start);
        }

        foreach (var app in pinned)
        {
            var tile = new AppTile(app, _tileH);
            tile.Margin = StackMargin(0.25);
            tile.Cursor = Cursors.Hand;
            tile.MouseLeftButtonUp += (_, _) => AppClicked?.Invoke(tile.App);
            tile.MouseRightButtonUp += (_, e) =>
            {
                AppRightClicked?.Invoke(tile.App, tile.PointToScreen(new Point(tile.ActualWidth / 2, 0)));
                e.Handled = true;
            };
            _leftApps.Children.Add(tile);
            _appTiles.Add(tile);
        }

        if (_settings.ShowAppIcons && _settings.Widgets.Count > 0)
        {
            _divider = CreateDivider();
            _leftApps.Children.Add(_divider);
        }

        foreach (var instance in _settings.Widgets)
        {
            WidgetBase? widget = null;
            try { widget = WidgetCatalog.Registry.Create(instance.Id); } catch { }
            if (widget == null) continue;
            WidgetSlot slot;
            try { slot = new WidgetSlot(instance, widget, _tileH); } catch { continue; }
            slot.Margin = StackMargin(0.5);
            slot.Clicked += s => WidgetClicked?.Invoke(s);
            slot.SetEditing(Editing);
            _widgets.Children.Add(slot);
            _slots.Add(slot);
        }

        UpdateLayout();
        App.Log($"dock built: apps={_appTiles.Count} widgets={_slots.Count} registered={WidgetCatalog.Registry.All.Count}");
    }

    private List<StartApp> BuildPinnedList()
    {
        if (_settings.Pinned.Count > 0)
        {
            return _settings.Pinned.Select(p => new StartApp
            {
                Id = p.Id,
                Name = p.Name,
                Path = p.Path,
                Args = p.Args,
                Icon = IconUtil.FromFile(p.Path, 64),
                Kind = p.Kind
            }).ToList();
        }
        return AppsService.I.PinnedSnapshot().Take(8).Select(p => new StartApp
        {
            Id = p.Id,
            Name = p.Name,
            Path = p.Path,
            Icon = IconUtil.FromFile(p.Path, 64),
            Kind = p.Kind
        }).ToList();
    }

    public IReadOnlyList<WidgetSlot> Slots => _slots;
    public IReadOnlyList<AppTile> AppTiles => _appTiles;

    /// <summary>Raised when a widget appears/disappears so the dock can resize itself.</summary>
    public event Action? LayoutChanged;

    public void OnTick()
    {
        bool changed = false;
        for (int i = 0; i < _slots.Count; i++) changed |= _slots[i].Refresh();
        if (changed) LayoutChanged?.Invoke();

        try
        {
            var all = WindowService.Snapshot();
            foreach (var tile in _appTiles)
                tile.SetRunning(WindowService.For(all, tile.App.Path).Count);
        }
        catch { }
    }

    private void OnBarMouseMove(object sender, MouseEventArgs e)
    {
        HasCursor = true;
        if (_appTiles.Count > 0 && !_magnifyTimer.IsEnabled) _magnifyTimer.Start();
        bool vertical = _settings.IsVertical;
        var pointer = e.GetPosition(this);
        _mousePos = vertical ? pointer.Y : pointer.X;
        if (!_settings.Magnification) return;
        foreach (var tile in _appTiles)
        {
            var centre = tile.TranslatePoint(new Point(tile.ActualWidth / 2, tile.ActualHeight / 2), this);
            double dist = Math.Abs((vertical ? centre.Y : centre.X) - _mousePos);
            double range = _tileH * 1.7;
            double target = dist > range
                ? 1.0
                : 1.0 + (_settings.MagnifyScale - 1.0) * Math.Pow(Math.Cos(dist / range * Math.PI / 2), 1.6);
            _targets[tile] = target;
            if (!_scales.ContainsKey(tile)) _scales[tile] = 1.0;
        }
    }

    private void StepMagnification()
    {
        // idle: pointer gone and every icon back at 1x -> stop ticking (no 60 Hz work at rest)
        if (!HasCursor && _appTiles.All(t => !_scales.TryGetValue(t, out var c) || Math.Abs(c - 1) < 0.002))
        {
            foreach (var tile in _appTiles) { tile.SetScale(1); _scales[tile] = 1; }
            _magnifyTimer.Stop();
            return;
        }
        foreach (var tile in _appTiles)
        {
            double target = _targets.TryGetValue(tile, out var t) ? t : 1.0;
            double current = _scales.TryGetValue(tile, out var c) ? c : 1.0;
            if (!HasCursor) target = 1.0;
            if (Math.Abs(target - current) < 0.002)
            {
                if (Math.Abs(current - 1) > 0.002) tile.SetScale(current);
                continue;
            }
            double next = current + (target - current) * 0.3;
            _scales[tile] = next;
            tile.SetScale(next);
        }
    }

    public double Height2 => _settings.DockHeight;
    public double TileHeight => _tileH;
}

/// <summary>The endbar / Start tile: rounded picture that opens the Start menu.</summary>
public sealed class StartTile : Grid
{
    public StartTile(double size)
    {
        Width = size;
        Height = size;
        Cursor = Cursors.Hand;
        var logo = new Border
        {
            CornerRadius = new CornerRadius(size * 0.5),
            Width = size,
            Height = size,
            ClipToBounds = true,
            BorderBrush = (Brush)Application.Current.FindResource("Eb.Line"),
            BorderThickness = new Thickness(1)
        };
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri("pack://application:,,,/resources/logo-128.png", UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            logo.Background = new ImageBrush(bmp) { Stretch = Stretch.Uniform };
            logo.SizeChanged += (_, _) =>
            {
                logo.Clip = new EllipseGeometry(new Point(logo.ActualWidth / 2, logo.ActualHeight / 2),
                    logo.ActualWidth / 2, logo.ActualHeight / 2);
            };
        }
        catch
        {
            logo.Background = new SolidColorBrush(Color.FromRgb(0x19, 0x19, 0x1D));
            logo.Child = new TextBlock
            {
                Text = "Endbar",
                Foreground = Brushes.White,
                FontSize = size * 0.24,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        Children.Add(logo);
        MouseEnter += (_, _) => logo.Opacity = 0.86;
        MouseLeave += (_, _) => logo.Opacity = 1;
    }
}





