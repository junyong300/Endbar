using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI;

public partial class DockWindow : Window
{
    private readonly DockBar _bar;
    private DispatcherTimer? _backdropTimer;
    private DispatcherTimer? _fsTimer;
    private DispatcherTimer? _hideTimer;
    private DispatcherTimer? _showTimer;
    private bool _autoHidden;
    private bool _fullscreenHidden;
    private const double ShadowMargin = 26;
    private AppBar? _appBar;
    private bool _applying;

    /// <summary>Reserve screen space unless the dock auto-hides (like the taskbar's own auto-hide).</summary>
    private static bool WantsReservation => SettingsStore.Current is { ReserveSpace: true, AutoHide: false };

    private IntPtr AppBarHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_appBar == null) return IntPtr.Zero;
        if (msg == (int)_appBar.CallbackMessage)
        {
            // another bar (e.g. the taskbar) moved or resized: find our strip again
            if (wParam.ToInt32() == AppBar.ABN_POSCHANGED)
                Dispatcher.BeginInvoke(new Action(ApplyGeometry));
            handled = true;
        }
        else if (msg is AppBar.WM_ACTIVATE or AppBar.WM_WINDOWPOSCHANGED)
        {
            _appBar.OnWindowMessage(msg);
        }
        return IntPtr.Zero;
    }

    public DockBar Bar => _bar;

    public DockWindow()
    {
        InitializeComponent();
        var settings = SettingsStore.Current;
        _bar = new DockBar(settings);
        Host.Children.Add(_bar);
        _bar.WidgetClicked += OnWidgetClicked;
        _bar.AppClicked += app => StartAppLauncher.Launch(app);
        _bar.AppRightClicked += OnAppRightClicked;
        _bar.BarRightClicked += OnBarRightClicked;
        _bar.StartClicked += () => AppCommands.OpenStart();
        _bar.BarDragRequested += StartDockDrag;
        _bar.LayoutChanged += () => Dispatcher.BeginInvoke(new Action(ApplyGeometry));
        _bar.LengthChanging += () => ApplyGeometry(reserve: false);
        _bar.WidgetsArranged += () => SettingsStore.Save();
        _bar.EditingChanged += editing =>
        {
            // an auto-hidden dock stays out while widgets are being arranged
            if (editing && _autoHidden) SetDockVisible(true, animate: true);
            else if (!editing && SettingsStore.Current.AutoHide && !IsMouseOver) SetDockVisible(false, animate: true);
        };
        _bar.ResizeDrag += (screenAxis, done) =>
        {
            // Keep the dock centred while the pointer moves either long-axis end.
            var s = SettingsStore.Current;
            var sc = ScreenInfo();
            double center = s.IsVertical ? Top + Height / 2 : Left + Width / 2;
            double length = Math.Abs(screenAxis / DpiScale - center) * 2;
            double maxLength = (s.IsVertical ? sc.Height : sc.Width) - 8;
            s.DockWidth = Math.Clamp(length, 200, Math.Max(200, maxLength));
            ApplyGeometry();
            if (done) SettingsStore.Save();
        };
        _bar.ResizeReset += () =>
        {
            SettingsStore.Current.DockWidth = null;
            ApplyGeometry();
            SettingsStore.Save();
        };

        SourceInitialized += (_, _) =>
        {
            Win32.MakeToolWindow(this);
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            Win32.SetRoundedCorners(handle, false);
            _appBar = new AppBar(handle);
            System.Windows.Interop.HwndSource.FromHwnd(handle)?.AddHook(AppBarHook);
        };
        Closed += (_, _) => _appBar?.Remove();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => _appBar?.Remove();
        Loaded += (_, _) =>
        {
            ApplyGeometry();
            StartBackdrop();
            StartWatchers();
        };
        AppRuntime.I.Tick += () => _bar.OnTick();
        AppRuntime.I.SettingsChanged += () => Dispatcher.BeginInvoke(new Action(() =>
        {
            ApplyGeometry();
            _bar.ApplyStyle();
        }));
        SizeChanged += (_, _) => UpdateRegion();
    }

    private double Scale => DpiScale;

    /// <summary>Real device pixels per DIP for this window's monitor.</summary>
    public double DpiScale
    {
        get
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    uint dpi = Win32.GetDpiForWindow(hwnd);
                    if (dpi > 0) return dpi / 96.0;
                }
            }
            catch { }
            return 1.0;
        }
    }

    /// <summary>Work area of this window's monitor, in DIPs (WPF window coordinates).</summary>
    public ScreenInfo ScreenInfo()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var r = Win32.MonitorWorkArea(hwnd);
        double s = DpiScale;
        return new ScreenInfo(r.Left / s, r.Top / s, r.Width / s, r.Height / s);
    }

    public void ApplyGeometry() => ApplyGeometry(reserve: true);

    /// <param name="reserve">
    /// false while a widget is being resized: reuse the strip reserved last time instead of asking
    /// the shell again on every mouse move.
    /// </param>
    public void ApplyGeometry(bool reserve)
    {
        if (_applying) return;
        _applying = true;
        try { ApplyGeometryCore(reserve); }
        finally { _applying = false; }
    }

    private Win32.RECT? _lastBand;

    private void ApplyGeometryCore(bool reserve)
    {
        var s = SettingsStore.Current;
        bool vertical = s.IsVertical;
        _bar.SyncEdge();

        // Give portrait docks extra thickness so their vertical widget layouts stay legible.
        double dockD = s.DockHeight;
        _bar.Width = double.NaN;
        _bar.Height = double.NaN;

        // Reserve (or release) the dock's strip first: the work area read below depends on it.
        Win32.RECT? band = null;
        if (!reserve)
        {
            band = _lastBand;
        }
        else if (_appBar != null)
        {
            if (WantsReservation)
            {
                double thickness = dockD + s.DistanceFromEdge * 2;
                band = _appBar.Reserve(s.Edge, (int)Math.Ceiling(thickness * DpiScale));
            }
            else if (_appBar.Registered)
            {
                _appBar.Remove();
                // the shell grows the work area back asynchronously; settle once it has
                var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
                settle.Tick += (_, _) => { settle.Stop(); ApplyGeometry(); };
                settle.Start();
            }
        }
        _lastBand = band;

        var sc = ScreenInfo();
        double maxLen = Math.Max(160, (vertical ? sc.Height : sc.Width) - 8);
        double length;

        // Pass 2: give the bar room so it can measure its content length along the axis
        // (clear the explicit size from the last pass, or it would just echo it back).
        _bar.Width = double.NaN;
        _bar.Height = double.NaN;
        if (vertical)
        {
            _bar.Measure(new Size(dockD, s.FullWidth ? sc.Height : maxLen));
            length = Math.Min(Math.Ceiling(_bar.DesiredSize.Height), maxLen);
        }
        else
        {
            _bar.Measure(new Size(s.FullWidth ? sc.Width : maxLen, dockD));
            length = Math.Min(Math.Ceiling(_bar.DesiredSize.Width), maxLen);
        }
        if (s.FullWidth) length = vertical ? sc.Height : sc.Width;
        // A dragged length wins over the content length; shorter bars scroll.
        else if (s.DockWidth is > 0) length = Math.Clamp(s.DockWidth.Value, 200, maxLen);
        length = Math.Max(80, length);

        double scale = DpiScale;
        double shadow = ShadowMargin;
        double cross = dockD + shadow * 2;
        if (vertical)
        {
            Height = Math.Min(length + shadow * 2, sc.Height);
            Width = Math.Min(cross, sc.Width);
            Top = sc.Y + (sc.Height - Height) / 2;
            if (s.Edge == DockEdge.Left)
            {
                Left = band is { } b
                    ? b.Left / scale + s.DistanceFromEdge - shadow
                    : sc.X + s.DistanceFromEdge - shadow;
            }
            else
            {
                Left = band is { } b
                    ? b.Right / scale - s.DistanceFromEdge - dockD - shadow
                    : sc.X + sc.Width - Width + shadow - s.DistanceFromEdge;
            }
        }
        else
        {
            Width = Math.Min(length + shadow * 2, sc.Width);
            Height = Math.Min(cross, sc.Height);
            Left = sc.X + (sc.Width - Width) / 2;
            if (s.Edge == DockEdge.Top)
            {
                Top = band is { } b
                    ? b.Top / scale + s.DistanceFromEdge - shadow
                    : sc.Y + s.DistanceFromEdge - shadow;
            }
            else
            {
                Top = band is { } b
                    ? b.Bottom / scale - s.DistanceFromEdge - dockD - shadow
                    : sc.Y + sc.Height - Height + shadow - s.DistanceFromEdge;
            }
        }

        _bar.Width = vertical ? dockD : length;
        _bar.Height = vertical ? length : dockD;
        _bar.HorizontalAlignment = HorizontalAlignment.Center;
        _bar.VerticalAlignment = VerticalAlignment.Center;
        _bar.Margin = new Thickness(0);
        _bar.ApplyStyle();
        UpdateLayout();
        UpdateRegion();
        if (_autoHidden) SetDockVisible(false, animate: false);
        if (!reserve) return;   // mid-drag: no log line per mouse move
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            App.Log($"geom edge={s.Edge} appbar={(band is { } ab ? $"{ab.Left},{ab.Top},{ab.Right},{ab.Bottom}" : "off")} scale={scale:0.##} dpi={Win32.GetDpiForWindow(hwnd)} sc={sc.X},{sc.Y},{sc.Width},{sc.Height} bar={_bar.Width:0.#}x{_bar.Height:0.#} win={Width:0.#}x{Height:0.#} at={Left:0.#},{Top:0.#}");
        }
        catch { }
    }

    /// <summary>Clip the window to the dock bar so the transparent shadow area never eats clicks.</summary>
    private void UpdateRegion()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        double scale = Scale;
        var edge = SettingsStore.Current.Edge;
        bool vertical = SettingsStore.Current.IsVertical;
        if (_autoHidden || _fullscreenHidden)
        {
            // only the 3 px hot strip stays clickable
            const double strip = 3;
            if (vertical)
            {
                double stripX = edge == DockEdge.Right ? Width - strip - ShadowMargin + 1 : ShadowMargin;
                Win32.SetRoundedRegion(hwnd, (int)(stripX * scale), (int)(ShadowMargin * scale),
                    (int)(strip * scale), (int)((Height - ShadowMargin * 2) * scale), 0);
            }
            else
            {
                double y = edge == DockEdge.Bottom ? Height - strip - ShadowMargin + 1 : ShadowMargin;
                Win32.SetRoundedRegion(hwnd, (int)(ShadowMargin * scale), (int)(y * scale),
                    (int)((Width - ShadowMargin * 2) * scale), (int)(strip * scale), 0);
            }
            return;
        }
        double barW = _bar.Width;
        double barH = _bar.Height;
        double x = (Width - barW) / 2;
        double by = (Height - barH) / 2;
        int radius = (int)Math.Round(SettingsStore.Current.DockHeight * 0.4 * scale);
        Win32.SetRoundedRegion(hwnd, (int)(x * scale), (int)(by * scale),
            (int)(barW * scale), (int)(barH * scale), radius);
    }

    private void StartWatchers()
    {
        if (AppRuntime.I.Settings.AutoHide)
        {
            _autoHidden = true;
            SetDockVisible(false, animate: false);
        }

        _fsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
        _fsTimer.Tick += (_, _) =>
        {
            bool fs = Environment.GetEnvironmentVariable("LB_NO_FULLSCREEN_HIDE") != "1" && Win32.IsFullscreenAppForeground();
            if (fs != _fullscreenHidden)
            {
                _fullscreenHidden = fs;
                UpdateRegion();
                _bar.Visibility = fs ? Visibility.Hidden : Visibility.Visible;
            }
        };
        _fsTimer.Start();

        MouseEnter += (_, _) =>
        {
            if (_fullscreenHidden) return;
            _hideTimer?.Stop();
            if (_autoHidden)
            {
                _showTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
                _showTimer.Tick += (_, _) =>
                {
                    _showTimer?.Stop();
                    if (_autoHidden) SetDockVisible(true, animate: true);
                };
                _showTimer.Start();
            }
        };
        MouseLeave += (_, _) =>
        {
            if (!_autoHidden) return;
            _hideTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
            _hideTimer.Tick += (_, _) =>
            {
                _hideTimer?.Stop();
                if (_autoHidden && !_bar.IsMouseOver && !_bar.Editing) SetDockVisible(false, animate: true);
            };
            _hideTimer.Start();
        };
    }

    public void SetDockVisible(bool visible, bool animate = true)
    {
        _autoHidden = !visible;
        var s = SettingsStore.Current;
        double cross = s.IsVertical ? _bar.Width : _bar.Height;
        if (double.IsNaN(cross) || cross <= 0) cross = s.DockHeight;
        double distance = cross + ShadowMargin;
        double x = 0, y = 0;
        if (!visible)
        {
            if (s.IsVertical) x = s.Edge == DockEdge.Left ? -distance : distance;
            else y = s.Edge == DockEdge.Bottom ? distance : -distance;
        }
        var transform = _bar.RenderTransform as TranslateTransform ?? new TranslateTransform();
        _bar.RenderTransform = transform;
        if (animate && !s.ReduceMotion)
        {
            var time = TimeSpan.FromMilliseconds(visible ? 190 : 160);
            var mode = visible ? EasingMode.EaseOut : EasingMode.EaseIn;
            transform.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(x, time) { EasingFunction = new CubicEase { EasingMode = mode } });
            transform.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(y, time) { EasingFunction = new CubicEase { EasingMode = mode } });
        }
        else
        {
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            transform.BeginAnimation(TranslateTransform.YProperty, null);
            transform.X = x;
            transform.Y = y;
        }
        UpdateRegion();
    }

    public void RefreshAutoHide()
    {
        var s = SettingsStore.Current;
        ApplyGeometry();   // auto-hide releases the reserved strip, turning it off takes it back
        if (!s.AutoHide)
        {
            _autoHidden = false;
            SetDockVisible(true, animate: false);
        }
        else if (!_autoHidden)
        {
            _autoHidden = true;
            SetDockVisible(false, animate: true);
        }
    }

    private void StartBackdrop()
    {
        _backdropTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _backdropTimer.Tick += (_, _) => CaptureBackdrop();
        _backdropTimer.Start();
        CaptureBackdrop();
    }

    private void CaptureBackdrop()
    {
        var s = SettingsStore.Current;
        if (s.Style is not (DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear)) return;
        if (!IsVisible || _fullscreenHidden) return;
        try
        {
            var topLeft = _bar.PointToScreen(new Point(0, 0));
            double scale = Scale;
            int w = (int)Math.Max(1, _bar.ActualWidth * scale);
            int h = (int)Math.Max(1, _bar.ActualHeight * scale);
            var bmp = DesktopBackdrop.CaptureScreenRegion((int)topLeft.X, (int)topLeft.Y, w, h);
            if (bmp == null) return;
            var blurred = DesktopBackdrop.Blur(bmp, 7, 0.5);
            _bar.SetGlassImage(DesktopBackdrop.ToBitmapSource(blurred));
            _bar.ApplyStyle();
            bmp.Dispose();
            blurred.Dispose();
        }
        catch { }
    }

    private void StartDockDrag()
    {
        if (SettingsStore.Current.Locked) return;
        try { DragMove(); } catch { }
        var s = SettingsStore.Current;
        var sc = ScreenInfo();
        double cx = Left + Width / 2;
        double cy = Top + Height / 2;
        double left = cx - sc.X, right = sc.X + sc.Width - cx;
        double top = cy - sc.Y, bottom = sc.Y + sc.Height - cy;
        double nearest = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
        var edge = nearest == left ? DockEdge.Left
            : nearest == right ? DockEdge.Right
            : nearest == top ? DockEdge.Top
            : DockEdge.Bottom;
        if (edge != s.Edge)
        {
            s.Edge = edge;
            SettingsStore.Save();
            ApplyGeometry();
            AppCommands.RefreshAction?.Invoke();
        }
    }

    private void OnWidgetClicked(WidgetSlot slot)
    {
        try { PanelHost.OpenFor(slot); } catch { }
    }

    private void OnAppRightClicked(StartApp app, Point at)
    {
        var menu = new ContextMenuBuilder();
        menu.Item("Open", () => StartAppLauncher.Launch(app));
        menu.Separator();
        menu.Item("Pin to dock", () => AppCommands.PinApp(app));
        menu.Item("Widgets…", () => AppCommands.OpenPicker());
        menu.Item("Settings…", () => AppCommands.OpenSettings());
        menu.Separator();
        menu.Item("Close", () => StartAppLauncher.Close(app));
        menu.ShowScreen(at);
    }

    private void OnBarRightClicked(Point at)
    {
        var s = SettingsStore.Current;
        var menu = new ContextMenuBuilder();
        menu.Item("Widgets…", () => AppCommands.OpenPicker());
        menu.Item("Settings…", () => AppCommands.OpenSettings());
        menu.Separator();
        menu.Item("Unlock widgets (move & resize)", () => _bar.SetEditing(!_bar.Editing), isChecked: _bar.Editing);
        menu.Item("Auto-hide", () => { s.AutoHide = !s.AutoHide; SettingsStore.Save(); RefreshAutoHide(); }, isChecked: s.AutoHide);
        menu.Item("Keep windows above the dock", () => { s.ReserveSpace = !s.ReserveSpace; SettingsStore.Save(); ApplyGeometry(); }, isChecked: s.ReserveSpace);
        menu.Item("Lock dock",() => { s.Locked = !s.Locked; SettingsStore.Save(); }, isChecked: s.Locked);
        menu.Item("Hide the Windows taskbar", () =>
        {
            s.Taskbar = s.Taskbar == TaskbarMode.Off ? TaskbarMode.Hidden : TaskbarMode.Off;
            SettingsStore.Save();
            if (s.Taskbar == TaskbarMode.Off) Win32.ShowTaskbar(); else Win32.HideTaskbar();
        }, isChecked: s.Taskbar != TaskbarMode.Off);
        menu.Separator();
        menu.Item("Quit Endbar", () => (Application.Current as App)?.QuitApp());
        menu.ShowScreen(at);
    }
}

public readonly record struct ScreenInfo(double X, double Y, double Width, double Height);




