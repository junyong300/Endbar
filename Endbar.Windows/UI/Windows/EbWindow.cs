using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Endbar.Core;

namespace Endbar.UI.Windows;

/// <summary>
/// A borderless, translucent, rounded panel window (14 px radius, soft shadow) with a slim
/// draggable title bar carrying a centred title and a close button. No default WPF chrome.
/// </summary>
public abstract class EbWindow : Window
{
    /// <summary>Transparent margin kept around the panel so the drop shadow has room.</summary>
    protected const double Shadow = 16;
    protected const double Radius = 14;

    private readonly string _titleText;
    protected readonly double PanelWidth;
    protected readonly double PanelHeight;
    private readonly Grid _root = new();
    private readonly Grid _body = new();

    protected EbWindow(string title, double panelWidth, double panelHeight, bool reserveDock = false)
    {
        _titleText = title;

        // Fit the panel to the screen's working area (high-DPI laptops have surprisingly
        // little room in device-independent pixels).
        double screenW = 1280, screenH = 720;
        try
        {
            var wa = SystemParameters.WorkArea;
            if (wa.Width > 320) screenW = wa.Width;
            if (wa.Height > 240) screenH = wa.Height;
        }
        catch { }

        double dockReserve = 8;
        if (reserveDock)
        {
            try { dockReserve = SettingsStore.Current.DockHeight + 46; } catch { dockReserve = 96; }
        }

        PanelWidth = Math.Max(560, Math.Min(panelWidth, screenW - 32));
        PanelHeight = Math.Max(320, Math.Min(panelHeight, screenH - dockReserve - 16));

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = PanelWidth + Shadow * 2;
        Height = PanelHeight + Shadow * 2;
        MinWidth = Width;
        MinHeight = Height;
        MaxWidth = Width;
        MaxHeight = Height;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        FontSize = Eb.FontSize;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        Title = title;

        TryInstallScrollBarStyle();

        var shell = new Border
        {
            Margin = new Thickness(Shadow),
            CornerRadius = new CornerRadius(Radius),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect
            {
                BlurRadius = 36,
                ShadowDepth = 12,
                Direction = 270,
                Opacity = 0.40,
                Color = Colors.Black
            }
        };
        Eb.Bg(shell, "Eb.Panel");
        Eb.Stroke(shell, "Eb.DockBorder");

        var inner = new Grid();
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Eb.Clip(inner, Radius);

        Grid.SetRow(_body, 1);
        inner.Children.Add(_body);
        var bar = BuildTitleBar();
        Grid.SetRow(bar, 0);
        inner.Children.Add(bar);

        shell.Child = inner;
        _root.Children.Add(shell);
        Content = _root;

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };
    }

    /// <summary>The content host: a Grid below the title bar.</summary>
    protected Grid Body => _body;

    protected void SetContent(UIElement content)
    {
        _body.Children.Clear();
        _body.Children.Add(content);
    }

    /// <summary>Thin overlay scrollbars so no default WPF chrome shows up.</summary>
    private void TryInstallScrollBarStyle()
    {
        try
        {
            const string xaml = """
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
       xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
       TargetType="{x:Type ScrollBar}">
  <Setter Property="Width" Value="10"/>
  <Setter Property="MinWidth" Value="10"/>
  <Setter Property="Background" Value="Transparent"/>
  <Setter Property="Template">
    <Setter.Value>
      <ControlTemplate TargetType="{x:Type ScrollBar}">
        <Grid Background="Transparent">
          <Track x:Name="PART_Track" IsDirectionReversed="True">
            <Track.DecreaseRepeatButton>
              <RepeatButton Command="ScrollBar.PageUpCommand" Focusable="False" IsTabStop="False">
                <RepeatButton.Template>
                  <ControlTemplate TargetType="RepeatButton"><Grid Background="Transparent"/></ControlTemplate>
                </RepeatButton.Template>
              </RepeatButton>
            </Track.DecreaseRepeatButton>
            <Track.Thumb>
              <Thumb HorizontalAlignment="Center" Width="6">
                <Thumb.Template>
                  <ControlTemplate TargetType="Thumb">
                    <Border CornerRadius="3" Margin="0,2" Background="{DynamicResource Eb.Track}"/>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command="ScrollBar.PageDownCommand" Focusable="False" IsTabStop="False">
                <RepeatButton.Template>
                  <ControlTemplate TargetType="RepeatButton"><Grid Background="Transparent"/></ControlTemplate>
                </RepeatButton.Template>
              </RepeatButton>
            </Track.IncreaseRepeatButton>
          </Track>
        </Grid>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
""";
            var style = (Style)XamlReader.Parse(xaml);
            Resources[typeof(ScrollBar)] = style;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("scrollbar style failed: " + ex.Message);
        }
    }

    private FrameworkElement BuildTitleBar()
    {
        var bar = new Grid { Height = 40, Background = Brushes.Transparent };

        var title = Eb.Text(_titleText, 13, "Eb.Text2", FontWeights.SemiBold, TextAlignment.Center);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.VerticalAlignment = VerticalAlignment.Center;
        bar.Children.Add(title);

        var close = Eb.CloseButton(Close);
        close.HorizontalAlignment = HorizontalAlignment.Right;
        close.VerticalAlignment = VerticalAlignment.Center;
        close.Margin = new Thickness(0, 0, 12, 0);
        bar.Children.Add(close);

        bar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            try { DragMove(); } catch { }
        };
        return bar;
    }

    /// <summary>Places the panel centred horizontally; aboveDock keeps it clear of the dock.</summary>
    protected void PlaceOnScreen(bool aboveDock)
    {
        try
        {
            var wa = SystemParameters.WorkArea;
            var s = SettingsStore.Current;
            double x = wa.Left + (wa.Width - Width) / 2;
            double y = wa.Top + (wa.Height - Height) / 2 - 12;
            if (aboveDock && s.IsVertical && Application.Current.MainWindow is DockWindow dock)
            {
                var origin = dock.Bar.PointToScreen(new Point(0, 0));
                double barLeft = origin.X / dock.DpiScale;
                double barRight = barLeft + dock.Bar.ActualWidth;
                x = s.Edge == DockEdge.Left ? barRight + 8 : barLeft - Width - 8;
            }
            else if (aboveDock)
            {
                double gap = s.DockHeight + 46;
                y = s.Edge == DockEdge.Bottom
                    ? wa.Bottom - gap - PanelHeight - Shadow
                    : wa.Top + gap - Shadow;
            }
            Left = Math.Round(Math.Clamp(x, wa.Left + 4, Math.Max(wa.Left + 4, wa.Right - Width - 4)));
            Top = Math.Round(Math.Clamp(y, wa.Top + 4, Math.Max(wa.Top + 4, wa.Bottom - Height - 4)));
        }
        catch { }
    }

    /// <summary>Shows / raises the window, keeping it above the always-on-top dock.</summary>
    public void Present(bool aboveDock)
    {
        try
        {
            PlaceOnScreen(aboveDock);
            if (!IsVisible) Show();
            Topmost = true;
            Activate();
            Focus();
        }
        catch { }
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
    }

    // ------------------------------------------------------------------ diagnostics

    /// <summary>
    /// Renders a live window to a PNG completely off-screen. Used to verify layout without
    /// capturing the user's desktop. Safe to wrap in try/catch by callers.
    /// </summary>
    public static void RenderElement(FrameworkElement element, string path)
    {
        var dpi = VisualTreeHelper.GetDpi(element);
        double w = element.ActualWidth;
        double h = element.ActualHeight;
        if (w <= 0 || h <= 0) return;
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)Math.Ceiling(w * dpi.DpiScaleX),
            (int)Math.Ceiling(h * dpi.DpiScaleY),
            96 * dpi.DpiScaleX,
            96 * dpi.DpiScaleY,
            PixelFormats.Pbgra32);
        rtb.Render(element);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
        string full = System.IO.Path.GetFullPath(path);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        using var stream = System.IO.File.Create(full);
        encoder.Save(stream);
    }

    /// <summary>Lets the dispatcher run a few background passes so the visual tree settles.</summary>
    protected static void Pump(int rounds = 4)
    {
        for (int i = 0; i < rounds; i++)
        {
            var frame = new System.Windows.Threading.DispatcherFrame();
            System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() => frame.Continue = false));
            System.Windows.Threading.Dispatcher.PushFrame(frame);
        }
    }
}
