using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Endbar.Core;

namespace Endbar.Mac;

/// <summary>
/// Borderless, always-on-top dock surface. It never takes focus, so clicking a tile
/// does not pull the user out of the app they are working in.
/// </summary>
public sealed class DockWindow : Window
{
    private readonly MacDockBar _bar;
    private readonly DispatcherTimer _hideDelay;
    private readonly DispatcherTimer _slide;
    private PixelPoint _shownAt;
    private PixelPoint _hiddenAt;
    private int _slideTargetY;
    private bool _revealed = true;
    private bool _sliding;

    /// <summary>Pixels of the dock that stay on screen while auto-hidden, so it can be grabbed.</summary>
    private const int Peek = 3;

    public DockWindow()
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

        _bar = new MacDockBar(this);
        var host = new Grid();
        host.Children.Add(_bar);
        Content = host;

        _hideDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
        _hideDelay.Tick += (_, _) =>
        {
            _hideDelay.Stop();
            if (!_bar.IsPointerOver && !_bar.HasOpenCard) SlideTo(hidden: true);
        };

        _slide = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _slide.Tick += (_, _) => Step();

        Opened += (_, _) =>
        {
            _bar.Rebuild();
            Fit();
        };
        Deactivated += (_, _) => _bar.CloseCard();
        PointerEntered += (_, _) =>
        {
            _hideDelay.Stop();
            if (SettingsStore.Current.AutoHide) SlideTo(hidden: false);
        };
        PointerExited += (_, _) =>
        {
            if (!SettingsStore.Current.AutoHide) return;
            _hideDelay.Stop();
            _hideDelay.Start();
        };
        MacRuntime.I.SettingsChanged += () =>
        {
            _bar.Rebuild();
            Fit();
        };
        Screens.Changed += (_, _) => Fit();
    }

    private AppSettings Settings => SettingsStore.Current;

    /// <summary>Resize the surface to its content and place it on the configured screen edge.</summary>
    public void Fit()
    {
        var headroom = _bar.MagnifyHeadroom;
        _bar.VerticalAlignment = Settings.Edge == DockEdge.Top ? Avalonia.Layout.VerticalAlignment.Top : Avalonia.Layout.VerticalAlignment.Bottom;
        _bar.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;

        var screenForSize = Screens.Primary ?? Screens.All.FirstOrDefault();
        var scaleForSize = screenForSize?.Scaling ?? 1;
        var maxWidth = screenForSize is null ? double.MaxValue : (screenForSize.WorkingArea.Width - 24) / scaleForSize;

        Width = Math.Min(_bar.DesiredWidth, maxWidth);
        Height = _bar.DesiredHeight + headroom;

        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen is null) return;

        var wa = screen.WorkingArea;
        var scale = screen.Scaling;
        var placement = DockGeometry.Compute(Settings.Edge, wa, scale, Width, Height, Settings.DistanceFromEdge + 6);
        _shownAt = placement.Shown;
        _hiddenAt = placement.Hidden;

        // A fresh layout always starts revealed when auto-hide is off.
        _revealed = !Settings.AutoHide;
        _slide.Stop();
        _sliding = false;
        Position = _revealed ? _shownAt : _hiddenAt;
    }

    private void SlideTo(bool hidden)
    {
        if (hidden == !_revealed) return;
        _revealed = !hidden;
        _slideTargetY = hidden ? _hiddenAt.Y : _shownAt.Y;
        if (!_sliding)
        {
            _sliding = true;
            _slide.Start();
        }
    }

    private void Step()
    {
        var current = Position;
        var delta = _slideTargetY - current.Y;
        if (Math.Abs(delta) <= 2)
        {
            Position = new PixelPoint(_slideTargetY == _hiddenAt.Y ? _hiddenAt.X : _shownAt.X, _slideTargetY);
            _sliding = false;
            _slide.Stop();
            return;
        }
        var step = Math.Sign(delta) * Math.Max(2, Math.Abs(delta) / 3);
        Position = new PixelPoint(current.X, current.Y + step);
    }
}

/// <summary>Popover card anchored to a dock tile. Closes when it loses focus.</summary>
public sealed class CardWindow : Window
{
    public CardWindow(Control content)
    {
        SystemDecorations = SystemDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent, WindowTransparencyLevel.Blur };
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;

        Content = new Border
        {
            Child = content,
            CornerRadius = new CornerRadius(14),
            BoxShadow = BoxShadows.Parse("0 12 34 0 #66000000")
        };

        Deactivated += (_, _) => Close();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
    }

    public void ShowNear(Control anchor, Window? dock)
    {
        Show();
        var scale = dock?.RenderScaling ?? 1;
        var origin = anchor.PointToScreen(new Point(0, 0));
        var anchorW = (int)Math.Ceiling(anchor.Bounds.Width * scale);
        var cardW = (int)Math.Ceiling(Bounds.Width * scale);
        var cardH = (int)Math.Ceiling(Bounds.Height * scale);

        var x = origin.X + (anchorW - cardW) / 2;
        var y = origin.Y - cardH - 10;

        var screen = Screens.ScreenFromPoint(origin) ?? Screens.Primary;
        if (screen is not null)
        {
            var wa = screen.WorkingArea;
            if (y < wa.Y) y = origin.Y + (int)Math.Ceiling(anchor.Bounds.Height * scale) + 10;
            x = Math.Clamp(x, wa.X + 8, Math.Max(wa.X + 8, wa.X + wa.Width - cardW - 8));
            y = Math.Clamp(y, wa.Y + 8, Math.Max(wa.Y + 8, wa.Y + wa.Height - cardH - 8));
        }
        Position = new PixelPoint(x, y);
    }
}

