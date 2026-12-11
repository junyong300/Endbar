using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Endbar.Core;
using Endbar.UI.Widgets;

namespace Endbar.UI;

/// <summary>Opens a widget's card as a floating panel right above the dock.</summary>
public static class PanelHost
{
    private static PanelWindow? _window;

    public static bool IsOpen => _window is { IsVisible: true };
    public static string? OpenWidgetId { get; private set; }

    public static void OpenFor(WidgetSlot slot)
    {
        var card = slot.Widget.CreateCard();
        if (card == null) return;

        Close();

        var width = slot.Widget.CardWidth;
        var screen = slot.PointToScreen(new Point(0, 0));
        var dockWin = Application.Current.MainWindow as DockWindow;
        double dpiScale = dockWin?.DpiScale ?? 1.0;
        double waLeft = 0, waTop = 0, waWidth = 1920, waHeight = 1080;
        {
            var r = Core.Native.Win32.MonitorWorkArea(IntPtr.Zero);
            waLeft = r.Left / dpiScale; waTop = r.Top / dpiScale;
            waWidth = r.Width / dpiScale; waHeight = r.Height / dpiScale;
        }
        var wa = new Rect(waLeft, waTop, waWidth, waHeight);
        var settings = SettingsStore.Current;
        var edge = settings.Edge;

        card.Measure(new Size(width, double.PositiveInfinity));
        double height = Math.Ceiling(card.DesiredSize.Height);

        _window = new PanelWindow(card, width, height);
        double x, y;
        if (settings.IsVertical)
        {
            // vertical dock: centre the card on the widget and open it toward the screen interior
            double anchorY = screen.Y / dpiScale + slot.ActualHeight / 2;
            y = Math.Clamp(anchorY - height / 2, wa.Top + 8, Math.Max(wa.Top + 8, wa.Bottom - height - 8));
            // a vertical dock widens to fit its widgets, so measure the real bar instead of DockHeight
            double thickness = settings.DockHeight;
            double barLeft = wa.Left;
            if (dockWin?.Bar is { ActualWidth: > 0 } bar)
            {
                thickness = bar.ActualWidth;
                barLeft = bar.PointToScreen(new Point(0, 0)).X / dpiScale;
            }
            x = edge == DockEdge.Left ? barLeft + thickness + 8 : barLeft - width - 8;
            x = Math.Clamp(x, wa.Left + 8, Math.Max(wa.Left + 8, wa.Right - width - 8));
        }
        else
        {
            double anchorX = screen.X / dpiScale + slot.ActualWidth / 2;
            x = Math.Clamp(anchorX - width / 2, wa.Left + 8, wa.Right - width - 8);
            y = edge == DockEdge.Bottom ? wa.Bottom - height - settings.DockHeight - 8 : wa.Top + settings.DockHeight + 8;
        }
        _window.Left = x;
        _window.Top = y;
        _window.Show();
        _window.Activate();
        OpenWidgetId = slot.Widget.Id;
    }

    public static void OpenCustom(string id, FrameworkElement card, double width, double height)
    {
        Close();
        var wa = SystemParameters.WorkArea;
        _window = new PanelWindow(card, width, height);
        _window.Left = wa.Left + (wa.Width - width) / 2;
        _window.Top = wa.Top + 120;
        _window.Show();
        _window.Activate();
        OpenWidgetId = id;
    }

    public static void Close()
    {
        if (_window == null) return;
        var w = _window;
        _window = null;
        OpenWidgetId = null;
        try { w.Close(); } catch { }
    }
}

public sealed class PanelWindow : Window
{
    public PanelWindow(FrameworkElement content, double width, double height)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        Width = width + 2;
        Height = height + 2;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        // close when you click anywhere else, or after the mouse has been away for a few seconds
        Deactivated += (_, _) => PanelHost.Close();
        var lastUsed = DateTime.UtcNow;
        var idle = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        idle.Tick += (_, _) =>
        {
            if (IsMouseOver || IsKeyboardFocusWithin && System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.TextBox) lastUsed = DateTime.UtcNow;
            else if (DateTime.UtcNow - lastUsed > TimeSpan.FromSeconds(4)) { idle.Stop(); PanelHost.Close(); }
        };
        Loaded += (_, _) => idle.Start();
        Closed += (_, _) => idle.Stop();

        var border = new Border
        {
            CornerRadius = new CornerRadius(16),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(0),
            Width = width,
            Height = height,
            Effect = new DropShadowEffect { BlurRadius = 40, ShadowDepth = 12, Opacity = 0.5, Color = Colors.Black },
            Child = content,
            Opacity = 0,
            RenderTransform = new TranslateTransform(0, 10)
        };
        border.SetResourceReference(Border.BackgroundProperty, "Eb.Panel");
        border.SetResourceReference(Border.BorderBrushProperty, "Eb.DockBorder");
        Content = border;

        Loaded += (_, _) =>
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            border.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease });
            ((TranslateTransform)border.RenderTransform).BeginAnimation(
                TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
        };
    }
}





