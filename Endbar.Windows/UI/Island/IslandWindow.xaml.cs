using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI.Island;

/// <summary>
/// The host window for the island: a transparent, always-on-top, click-through-outside strip at the
/// top of the active display. It never takes focus on hover or click (so it can peek over a game or
/// a call); a page that needs typing explicitly asks for it.
/// </summary>
public partial class IslandWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private const int WM_HOTKEY = 0x0312;
    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int MA_NOACTIVATE = 3;

    private const int HotkeyPalette = 0xB01;
    private const int HotkeyToggle = 0xB02;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);

    private readonly IslandShell _shell;
    private IntPtr _hwnd;
    private IntPtr _hotkeySource;
    private HwndSource? _source;
    private bool _inputMode;
    private Rect _lastRegion;
    private double _lastRadius = -1;

    /// <summary>Set while the process is shutting down so timers do not touch disposed handles.</summary>
    public bool IsShuttingDown { get; private set; }

    public IslandShell Shell => _shell;

    /// <summary>Glass styles photograph the desktop behind the island; that grab only skips the island
    /// itself when the window is a layered one.</summary>
    public static bool NeedsLayered(DockStyle style) => style is DockStyle.Liquid or DockStyle.Ios or DockStyle.Clear;

    /// <summary>Fixed for the life of the window, so a style change can require a new one.</summary>
    public bool IsLayered { get; }

    public IslandWindow()
    {
        InitializeComponent();
        IsLayered = NeedsLayered(SettingsStore.Current.Style);
        if (IsLayered) AllowsTransparency = true;
        else UseDwmTransparency();
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = IslandMetrics.ExpandedWidth + IslandMetrics.Pad * 2;
        Height = IslandMetrics.ExpandedHeight + IslandMetrics.Pad * 2;

        _shell = new IslandShell { Margin = new Thickness(IslandMetrics.Pad) };
        Host.Children.Add(_shell);
        _shell.GeometryChanged += OnShellGeometry;

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            var ex = GetWindowLong(_hwnd, GWL_EXSTYLE);
            SetWindowLong(_hwnd, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
            Win32.SetRoundedCorners(_hwnd, false);
            _source = HwndSource.FromHwnd(_hwnd);
            _source?.AddHook(WndProc);
            RegisterHotkeys();
            PositionWindow();
        };
        Loaded += (_, _) =>
        {
            PositionWindow();
            // Layout is only final once the window is loaded; publish the region again so the
            // click-through halo always matches the pill instead of a zero-width pre-layout rect.
            Dispatcher.BeginInvoke(new Action(() => _shell.Reapply()), DispatcherPriority.Loaded);
        };
        Closing += (_, _) => IsShuttingDown = true;
        Closed += (_, _) =>
        {
            if (_source != null) _source.RemoveHook(WndProc);
            UnregisterHotkeys();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        };

        // A resolution, work-area or DPI change moves the top edge the island is pinned to, so it
        // has to be placed and sized again instead of staying where the old display put it.
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
        DpiChanged += (_, _) => Relayout();

    }

    /// <summary>Per-pixel transparency from DWM instead of a layered window. WPF copies every frame of
    /// a layered window back from the GPU, which dropped frames once the panel was nearly open.</summary>
    private void UseDwmTransparency()
    {
        System.Windows.Shell.WindowChrome.SetWindowChrome(this, new System.Windows.Shell.WindowChrome
        {
            GlassFrameThickness = new Thickness(-1),
            CaptionHeight = 0,
            ResizeBorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        });
        SourceInitialized += (_, _) =>
        {
            if (PresentationSource.FromVisual(this) is HwndSource { CompositionTarget: { } target })
                target.BackgroundColor = Colors.Transparent;
        };
    }

    // ------------------------------------------------------------------ hotkeys

    private void RegisterHotkeys()
    {
        if (_hwnd == IntPtr.Zero) return;
        const uint MOD_CONTROL = 0x0002, MOD_ALT = 0x0001;
        try
        {
            RegisterHotKey(_hwnd, HotkeyPalette, MOD_CONTROL | MOD_ALT, 0x4B);   // Ctrl+Alt+K
            RegisterHotKey(_hwnd, HotkeyToggle, MOD_CONTROL | MOD_ALT, 0x20);   // Ctrl+Alt+Space
        }
        catch { }
    }

    private void UnregisterHotkeys()
    {
        if (_hwnd == IntPtr.Zero) return;
        try
        {
            UnregisterHotKey(_hwnd, HotkeyPalette);
            UnregisterHotKey(_hwnd, HotkeyToggle);
        }
        catch { }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            switch (wParam.ToInt32())
            {
                case HotkeyPalette:
                    QuickPalette.ShowSingleton();
                    handled = true;
                    break;
                case HotkeyToggle:
                    _shell.ToggleExpanded();
                    handled = true;
                    break;
            }
        }
        else if (msg == WM_MOUSEACTIVATE)
        {
            // Hovering must never pull focus away from what the user is doing.
            handled = true;
            return new IntPtr(MA_NOACTIVATE);
        }
        return IntPtr.Zero;
    }

    /// <summary>Let a page (clipboard search, notes, palette) take real keyboard focus.</summary>
    public void ActivateForInput()
    {
        if (_hwnd == IntPtr.Zero) return;
        try
        {
            int ex = GetWindowLong(_hwnd, GWL_EXSTYLE);
            SetWindowLong(_hwnd, GWL_EXSTYLE, ex & ~WS_EX_NOACTIVATE);
            _inputMode = true;
            Show();
            Topmost = true;
            Activate();
            Focus();
        }
        catch { }
    }

    public void ReleaseInputFocus()
    {
        if (!_inputMode || _hwnd == IntPtr.Zero) return;
        _inputMode = false;
        try
        {
            int ex = GetWindowLong(_hwnd, GWL_EXSTYLE);
            SetWindowLong(_hwnd, GWL_EXSTYLE, ex | WS_EX_NOACTIVATE);
        }
        catch { }
    }

    // ------------------------------------------------------------------ geometry

    /// <summary>Centre the island on the display the pointer is on, hugging the top edge.</summary>
    public void PositionWindow()
    {
        try
        {
            var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
            var bounds = screen.Bounds;
            var work = screen.WorkingArea;
            double dpi = DpiScale();
            double waW = work.Width / dpi, waH = work.Height / dpi;
            double waLeft = work.Left / dpi, waTop = work.Top / dpi;

            double winW = Math.Min(Width, waW);
            double winH = Math.Min(Height, waH);
            Width = winW;
            Height = winH;

            double gap = SettingsStore.Current.IslandGap;
            Left = Math.Round(waLeft + (waW - winW) / 2);
            Top = Math.Round(waTop + gap - IslandMetrics.Pad);
            App.Log($"island pos: wa={waLeft:0.#},{waTop:0.#} {waW:0.#}x{waH:0.#} dpi={dpi:0.##} win={winW:0.#}x{winH:0.#} -> {Left:0.#},{Top:0.#} screen={screen.Bounds}");
        }
        catch { }
    }

    private double DpiScale()
    {
        try
        {
            if (_hwnd != IntPtr.Zero)
            {
                uint dpi = Win32.GetDpiForWindow(_hwnd);
                if (dpi > 0) return dpi / 96.0;
            }
        }
        catch { }
        try { return VisualTreeHelper.GetDpi(this).DpiScaleX; } catch { return 1.0; }
    }

    private void OnShellGeometry(Rect rect, double radius)
    {
        if (IsShuttingDown) return;
        if (_hwnd == IntPtr.Zero) return;
        if (Math.Abs(rect.Width - _lastRegion.Width) < 0.4 && Math.Abs(rect.Height - _lastRegion.Height) < 0.4 &&
            Math.Abs(rect.X - _lastRegion.X) < 0.4 && Math.Abs(radius - _lastRadius) < 0.4) return;
        _lastRegion = rect;
        _lastRadius = radius;

        double dpi = DpiScale();
        int pad = 2;
        int x = (int)Math.Round((IslandMetrics.Pad + rect.X - pad) * dpi);
        int y = (int)Math.Round((IslandMetrics.Pad + rect.Y - pad) * dpi);
        int w = (int)Math.Max(2, Math.Round((rect.Width + pad * 2) * dpi));
        int h = (int)Math.Max(2, Math.Round((rect.Height + pad * 2) * dpi));
        Win32.SetRoundedRegion(_hwnd, x, y, w, h, (int)Math.Round((radius + pad) * dpi));
    }

    public void FitToScreen() => Relayout();

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // Raised on a system thread.
        Dispatcher.BeginInvoke(new Action(Relayout));
    }

    private void OnSystemParametersChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(SystemParameters.WorkArea):
            case nameof(SystemParameters.PrimaryScreenWidth):
            case nameof(SystemParameters.PrimaryScreenHeight):
            case nameof(SystemParameters.VirtualScreenWidth):
            case nameof(SystemParameters.VirtualScreenHeight):
            case nameof(SystemParameters.VirtualScreenLeft):
            case nameof(SystemParameters.VirtualScreenTop):
                Dispatcher.BeginInvoke(new Action(Relayout));
                break;
        }
    }

    /// <summary>Re-place the island for the current display geometry and republish its shape.</summary>
    private void Relayout()
    {
        if (!IsLoaded) return;
        PositionWindow();
        _shell.Reapply();
        App.Log($"display changed: repositioned to {Left:0.#},{Top:0.#}");
    }
}
