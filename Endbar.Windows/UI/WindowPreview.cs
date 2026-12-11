using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Endbar.Core;
using Endbar.Core.Native;

namespace Endbar.UI;

/// <summary>
/// Windows-taskbar style hover previews: hover a running app on the dock and a panel of its open
/// windows pops up (title, close button, live DWM thumbnail). Click a card to bring that window
/// forward, X (or middle-click) to close it.
/// </summary>
internal static class WindowPreview
{
    private static PreviewWindow? _win;
    private static AppTile? _pending;
    private static readonly DispatcherTimer ShowTimer = new() { Interval = TimeSpan.FromMilliseconds(320) };
    private static readonly DispatcherTimer HideTimer = new() { Interval = TimeSpan.FromMilliseconds(260) };

    static WindowPreview()
    {
        ShowTimer.Tick += (_, _) =>
        {
            ShowTimer.Stop();
            var tile = _pending;
            if (tile != null && tile.IsMouseOver) Open(tile);
        };
        HideTimer.Tick += (_, _) =>
        {
            HideTimer.Stop();
            CloseNow();
        };
    }

    /// <summary>Called when the mouse enters an app tile. Returns true if a preview is handling the hover.</summary>
    public static bool OnEnter(AppTile tile)
    {
        try
        {
            if (!SettingsStore.Current.ShowWindowPreviews) return false;
            var wins = WindowService.For(WindowService.Snapshot(), tile.App.Path);
            if (wins.Count == 0)
            {
                ShowTimer.Stop();
                _pending = null;
                HideTimer.Stop();
                HideTimer.Start();
                return false;
            }
            HideTimer.Stop();
            _pending = tile;
            if (_win != null) Open(tile, wins);    // already showing: switch instantly, like Windows
            else { ShowTimer.Stop(); ShowTimer.Start(); }
            return true;
        }
        catch { return false; }
    }

    public static void OnLeave(AppTile tile)
    {
        if (_pending == tile) ShowTimer.Stop();
        HideTimer.Stop();
        HideTimer.Start();
    }

    internal static void WindowEnter() => HideTimer.Stop();

    internal static void WindowLeave()
    {
        HideTimer.Stop();
        HideTimer.Start();
    }

    internal static void CloseNow()
    {
        ShowTimer.Stop();
        HideTimer.Stop();
        var w = _win;
        _win = null;
        try { w?.Close(); } catch { }
    }

    private static void Open(AppTile tile, List<AppWindow>? wins = null)
    {
        wins ??= WindowService.For(WindowService.Snapshot(), tile.App.Path);
        var old = _win;
        _win = null;
        try { old?.Close(); } catch { }
        if (wins.Count == 0) return;
        _win = new PreviewWindow(wins, tile);
        _win.Closed += (s, _) => { if (ReferenceEquals(_win, s)) _win = null; };
        _win.Show();
    }
}

internal sealed class PreviewWindow : Window
{
    private const double CardW = 216, ThumbW = 200, ThumbH = 112, Pad = 8, Gap = 4;
    private const int PerRow = 6;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rc { public int L, T, R, B; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Sz { public int W, H; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ThumbProps
    {
        public int Flags;
        public Rc Dest;
        public Rc Src;
        public byte Opacity;
        [MarshalAs(UnmanagedType.Bool)] public bool Visible;
        [MarshalAs(UnmanagedType.Bool)] public bool ClientOnly;
    }

    [DllImport("dwmapi.dll")] private static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);
    [DllImport("dwmapi.dll")] private static extern int DwmUnregisterThumbnail(IntPtr thumb);
    [DllImport("dwmapi.dll")] private static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref ThumbProps p);
    [DllImport("dwmapi.dll")] private static extern int DwmQueryThumbnailSourceSize(IntPtr thumb, out Sz size);

    private readonly AppTile _tile;
    private readonly List<(AppWindow Win, Border Host)> _cards = new();
    private readonly List<IntPtr> _thumbs = new();
    private bool _light;

    public PreviewWindow(List<AppWindow> wins, AppTile tile)
    {
        _tile = tile;
        _light = Theme.IsLight(SettingsStore.Current.Style);

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        AllowsTransparency = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -10000;
        Top = -10000;
        Background = new SolidColorBrush(_light ? Color.FromRgb(0xF3, 0xF3, 0xF5) : Color.FromRgb(0x22, 0x22, 0x26));
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

        var panel = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            MaxWidth = PerRow * (CardW + Gap)
        };
        foreach (var w in wins.Take(PerRow * 2)) panel.Children.Add(BuildCard(w));

        Content = new Border
        {
            Padding = new Thickness(Pad - Gap / 2),
            BorderThickness = new Thickness(1),
            BorderBrush = Theme.Brush("Eb.Line"),
            Child = panel
        };

        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            Win32.MakeToolWindow(this);
            Win32.SetRoundedCorners(h, true);
            Win32.SetDarkMode(h, !_light);
        };
        ContentRendered += (_, _) => Dispatcher.BeginInvoke(new Action(PositionAndAttach), DispatcherPriority.Loaded);
        MouseEnter += (_, _) => WindowPreview.WindowEnter();
        MouseLeave += (_, _) => WindowPreview.WindowLeave();
        Closed += (_, _) =>
        {
            foreach (var t in _thumbs) { try { DwmUnregisterThumbnail(t); } catch { } }
            _thumbs.Clear();
        };
    }

    private FrameworkElement BuildCard(AppWindow win)
    {
        var hover = _light ? Color.FromArgb(0x22, 0, 0, 0) : Color.FromArgb(0x2A, 255, 255, 255);

        var icon = new Image
        {
            Source = _tile.App.Icon,
            Width = 16,
            Height = 16,
            VerticalAlignment = VerticalAlignment.Center
        };
        var title = new TextBlock
        {
            Text = win.Title,
            FontSize = 12,
            Foreground = Theme.Brush("Eb.Text"),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(7, 0, 4, 0)
        };
        var closeGlyph = new TextBlock
        {
            Text = "",
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = 10,
            Foreground = Theme.Brush("Eb.Text"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var close = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(5),
            Background = Brushes.Transparent,
            Child = closeGlyph,
            Opacity = 0,
            ToolTip = null
        };
        close.MouseEnter += (_, _) =>
        {
            close.Background = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C));
            closeGlyph.Foreground = Brushes.White;
        };
        close.MouseLeave += (_, _) =>
        {
            close.Background = Brushes.Transparent;
            closeGlyph.Foreground = Theme.Brush("Eb.Text");
        };

        var head = new Grid { Height = 24 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(icon);
        Grid.SetColumn(title, 1);
        head.Children.Add(title);
        Grid.SetColumn(close, 2);
        head.Children.Add(close);

        // empty well the DWM thumbnail is drawn over
        var thumbHost = new Border
        {
            Width = ThumbW,
            Height = ThumbH,
            Margin = new Thickness(0, 4, 0, 0),
            Background = Brushes.Transparent
        };

        var stack = new StackPanel { Width = ThumbW };
        stack.Children.Add(head);
        stack.Children.Add(thumbHost);

        var card = new Border
        {
            Width = CardW,
            Margin = new Thickness(Gap / 2),
            Padding = new Thickness(8),
            CornerRadius = new CornerRadius(8),
            Background = Brushes.Transparent,
            Child = stack,
            Cursor = Cursors.Hand
        };
        card.MouseEnter += (_, _) =>
        {
            card.Background = new SolidColorBrush(hover);
            close.Opacity = 1;
        };
        card.MouseLeave += (_, _) =>
        {
            card.Background = Brushes.Transparent;
            close.Opacity = 0;
        };
        card.MouseLeftButtonUp += (_, e) =>
        {
            if (e.Handled) return;
            WindowService.Activate(win.Hwnd);
            WindowPreview.CloseNow();
        };
        card.MouseDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Middle) CloseWindow(win, card);
        };
        close.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            CloseWindow(win, card);
        };

        _cards.Add((win, thumbHost));
        return card;
    }

    private void CloseWindow(AppWindow win, Border card)
    {
        WindowService.Close(win.Hwnd);
        // Drop the card; if it was the last one the whole panel goes away.
        card.Visibility = Visibility.Collapsed;
        if (_cards.All(c => !IsVisibleCard(c.Host))) WindowPreview.CloseNow();
        else Dispatcher.BeginInvoke(new Action(PositionAndAttach), DispatcherPriority.Loaded);
    }

    private static bool IsVisibleCard(FrameworkElement host)
    {
        DependencyObject? d = host;
        while (d != null)
        {
            if (d is UIElement { Visibility: Visibility.Collapsed }) return false;
            d = VisualTreeHelper.GetParent(d);
        }
        return true;
    }

    private void PositionAndAttach()
    {
        try
        {
            UpdateLayout();
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            // place the preview away from the dock and centre it on the hovered tile
            var src = PresentationSource.FromVisual(_tile);
            double s = src?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
            var centre = _tile.PointToScreen(new Point(_tile.ActualWidth / 2, _tile.ActualHeight / 2));
            double cx = centre.X * s, cy = centre.Y * s;
            double barTop = centre.Y * s, barBottom = barTop;
            double barLeft = centre.X * s, barRight = barLeft;
            if (Application.Current.MainWindow is DockWindow dock)
            {
                var origin = dock.Bar.PointToScreen(new Point(0, 0));
                barLeft = origin.X * s;
                barTop = origin.Y * s;
                barRight = barLeft + dock.Bar.ActualWidth;
                barBottom = barTop + dock.Bar.ActualHeight;
            }
            var wa = SystemParameters.WorkArea;
            double w = ActualWidth, h = ActualHeight;
            double left = SettingsStore.Current.Edge switch
            {
                DockEdge.Left => barRight + 10,
                DockEdge.Right => barLeft - w - 10,
                _ => cx - w / 2
            };
            double top = SettingsStore.Current.Edge switch
            {
                DockEdge.Top => barBottom + 10,
                DockEdge.Bottom => barTop - h - 10,
                _ => cy - h / 2
            };
            Left = Math.Clamp(left, wa.Left + 4, Math.Max(wa.Left + 4, wa.Right - w - 4));
            Top = Math.Clamp(top, wa.Top + 4, Math.Max(wa.Top + 4, wa.Bottom - h - 4));

            // ---- live DWM thumbnails
            foreach (var t in _thumbs) { try { DwmUnregisterThumbnail(t); } catch { } }
            _thumbs.Clear();
            double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
            foreach (var (win, host) in _cards)
            {
                if (!IsVisibleCard(host)) continue;
                if (DwmRegisterThumbnail(hwnd, win.Hwnd, out var thumb) != 0 || thumb == IntPtr.Zero) continue;
                _thumbs.Add(thumb);

                var r = host.TransformToVisual(this).TransformBounds(new Rect(0, 0, host.ActualWidth, host.ActualHeight));
                double dw = r.Width, dh = r.Height;
                if (DwmQueryThumbnailSourceSize(thumb, out var sz) == 0 && sz.W > 0 && sz.H > 0)
                {
                    double ar = (double)sz.W / sz.H;
                    if (ar > dw / dh) dh = dw / ar; else dw = dh * ar;
                }
                double x = r.X + (r.Width - dw) / 2, y = r.Y + (r.Height - dh) / 2;
                var props = new ThumbProps
                {
                    Flags = 1 | 4 | 8,
                    Dest = new Rc
                    {
                        L = (int)Math.Round(x * dpi),
                        T = (int)Math.Round(y * dpi),
                        R = (int)Math.Round((x + dw) * dpi),
                        B = (int)Math.Round((y + dh) * dpi)
                    },
                    Opacity = 255,
                    Visible = true
                };
                DwmUpdateThumbnailProperties(thumb, ref props);
            }
        }
        catch (Exception ex) { App.Log("preview: " + ex); }
    }
}
