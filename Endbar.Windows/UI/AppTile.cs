using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI;

/// <summary>One app icon on the dock: rounded icon, running dot, hover name.</summary>
public sealed class AppTile : Grid
{
    private readonly Border _iconHost;
    private readonly Ellipse _dot;
    private readonly ScaleTransform _scale = new(1, 1);
    private readonly TranslateTransform _translate = new(0, 0);
    private System.Windows.Controls.Primitives.Popup? _namePopup;
    private StartApp _app;

    public StartApp App => _app;
    public Grid Root => this;

    public AppTile(StartApp app, double tileSize)
    {
        _app = app;
        Width = tileSize;
        Height = tileSize;
        SnapsToDevicePixels = true;
        RenderTransformOrigin = new Point(0.5, 1);

        var group = new TransformGroup();
        group.Children.Add(_translate);
        group.Children.Add(_scale);
        RenderTransform = group;

        _iconHost = new Border
        {
            CornerRadius = new CornerRadius(tileSize * 0.235),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Width = tileSize,
            Height = tileSize,
            ClipToBounds = true
        };

        if (app.Icon is ImageSource img)
        {
            // ImageBrush is clipped by the border's rounded corners (a child Image is not).
            _iconHost.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill };
        }
        else
        {
            _iconHost.Background = new SolidColorBrush(Color.FromArgb(0x22, 255, 255, 255));
            _iconHost.Child = new TextBlock
            {
                Text = string.IsNullOrEmpty(app.Name) ? "?" : app.Name[..1].ToUpperInvariant(),
                Foreground = Theme.Brush("Lb.Text"),
                FontSize = tileSize * 0.42,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        Children.Add(_iconHost);

        _dot = new Ellipse
        {
            Width = Math.Max(3, tileSize * 0.075),
            Height = Math.Max(3, tileSize * 0.075),
            Fill = Theme.Brush("Lb.Text"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, Math.Max(1, tileSize * 0.02)),
            Visibility = app.Running ? Visibility.Visible : Visibility.Collapsed,
            Opacity = 0.85
        };
        Children.Add(_dot);

        MouseEnter += (_, _) =>
        {
            // running apps get the Windows-style window preview; others just show their name
            if (!WindowPreview.OnEnter(this)) ShowName();
        };
        MouseLeave += (_, _) =>
        {
            HideName();
            WindowPreview.OnLeave(this);
        };
        MouseLeftButtonDown += (_, _) => AnimatePress(true);
        MouseLeftButtonUp += (_, _) => AnimatePress(false);
    }

    public void UpdateApp(StartApp app)
    {
        _app = app;
        _dot.Visibility = app.Running ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Updates the running dot from the current window list.</summary>
    public void SetRunning(int windows)
    {
        _app.Running = windows > 0;
        _app.WindowCount = windows;
        _dot.Visibility = windows > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void SetScale(double s)
    {
        if (Math.Abs(_scale.ScaleX - s) < 0.001) return;
        _scale.ScaleX = s;
        _scale.ScaleY = s;
        _translate.Y = (s - 1) * -ActualHeight * 0.35;
    }

    private void AnimatePress(bool down)
    {
        var anim = new DoubleAnimation(down ? 0.9 : 1.0, TimeSpan.FromMilliseconds(down ? 90 : 160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        _iconHost.RenderTransformOrigin = new Point(0.5, 1);
        var t = _iconHost.RenderTransform as ScaleTransform ?? new ScaleTransform(1, 1);
        _iconHost.RenderTransform = t;
        t.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        t.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }

    private void ShowName()
    {
        if (!SettingsStore.Current.ShowAppNames) return;
        _namePopup ??= BuildNamePopup();
        if (((TextBlock)((Border)_namePopup.Child).Child).Text != _app.Name)
            ((TextBlock)((Border)_namePopup.Child).Child).Text = _app.Name;
        _namePopup.IsOpen = true;
    }

    private void HideName()
    {
        if (_namePopup != null) _namePopup.IsOpen = false;
    }

    private System.Windows.Controls.Primitives.Popup BuildNamePopup()
    {
        var text = new TextBlock
        {
            Text = _app.Name,
            Foreground = Theme.Brush("Lb.Text"),
            FontSize = 12.5,
            FontWeight = FontWeights.Medium
        };
        var border = new Border
        {
            Background = Theme.Brush("Lb.Menu"),
            BorderBrush = Theme.Brush("Lb.Line"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(9, 4, 9, 5),
            Child = text,
            Effect = new DropShadowEffect
            {
                BlurRadius = 18,
                ShadowDepth = 3,
                Opacity = 0.4,
                Color = Colors.Black
            }
        };
        return new System.Windows.Controls.Primitives.Popup
        {
            Child = border,
            PlacementTarget = this,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Top,
            VerticalOffset = -6,
            AllowsTransparency = true,
            StaysOpen = false,
            IsHitTestVisible = false
        };
    }

    public Border IconHost => _iconHost;
}






