using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;
using Path = System.Windows.Shapes.Path;

namespace Endbar.UI.Widgets;

/// <summary>Quick toggles tile: Wi-Fi and Bluetooth pills with chevrons plus hotspot / airplane buttons.</summary>
public sealed class SysQuickTogglesWidget : WidgetBase
{
    private readonly Border _wifiPill;
    private readonly Path? _wifiIcon;
    private readonly Border _btPill;
    private readonly Path? _btIcon;

    public override string Id => "quick-toggles";
    public override string Category => "system";
    public override string DisplayName => "Quick Toggles";
    public override double Aspect => 4.34;
    public override Color? Tint => Color.FromRgb(0x0A, 0x84, 0xFF);

    public SysQuickTogglesWidget()
    {
        var root = new Grid { Margin = new Thickness(6.3, 7.5, 7.9, 7.5) };
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var accent = Sys.Br("Lb.Accent");
        var text = Sys.Br("Lb.Text");

        var wifi = new Canvas { Width = 53.4, Height = 27.2 };
        _wifiIcon = Sys.Icon(SysIcons.Wifi, 10.5, accent, 1.15);
        Canvas.SetLeft(_wifiIcon, 9.4);
        Canvas.SetTop(_wifiIcon, 9.6);
        wifi.Children.Add(_wifiIcon);
        wifi.Children.Add(Divider(26.9, accent));
        var chev = Sys.Icon(SysIcons.Chevron, 7.4, accent, 1.3);
        Canvas.SetLeft(chev, 38.2);
        Canvas.SetTop(chev, 9.8);
        wifi.Children.Add(chev);
        _wifiPill = new Border
        {
            Width = 54.3,
            Height = 29,
            CornerRadius = new CornerRadius(14.5),
            Background = Ui.A(Sys.C("Lb.Accent"), 0.16),
            BorderBrush = Ui.A(Sys.C("Lb.Accent"), 0.92),
            BorderThickness = new Thickness(0.9),
            Child = wifi,
            Margin = new Thickness(0, 0, 5.1, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(_wifiPill);

        var bt = new Canvas { Width = 50.4, Height = 27.2 };
        _btIcon = Sys.Icon(SysIcons.Bluetooth, 9.7, text, 1.15);
        Canvas.SetLeft(_btIcon, 7.6);
        Canvas.SetTop(_btIcon, 8.8);
        bt.Children.Add(_btIcon);
        bt.Children.Add(Divider(24.9, text));
        var chev2 = Sys.Icon(SysIcons.Chevron, 7.4, text, 1.3);
        Canvas.SetLeft(chev2, 36.4);
        Canvas.SetTop(chev2, 9.8);
        bt.Children.Add(chev2);
        _btPill = new Border
        {
            Width = 51.4,
            Height = 29,
            CornerRadius = new CornerRadius(14.5),
            Background = Sys.AT("Lb.Text", 0.13),
            Child = bt,
            Margin = new Thickness(0, 0, 7.2, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(_btPill);

        row.Children.Add(new Border
        {
            Width = 25.7,
            Height = 25.7,
            CornerRadius = new CornerRadius(12.9),
            Background = Sys.AT("Lb.Text", 0.13),
            Margin = new Thickness(0, 0, 6.6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Sys.Icon(SysIcons.Link, 12, text, 1.2, null, 7)
        });
        row.Children.Add(new Border
        {
            Width = 26.5,
            Height = 26.5,
            CornerRadius = new CornerRadius(13.3),
            Background = Sys.AT("Lb.Text", 0.13),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Sys.IconRot(SysIcons.Plane, 11, text, 1.05, 42)
        });

        root.Children.Add(row);
        Content = root;
    }

    private static Border Divider(double left, Brush brush)
    {
        var b = new Border
        {
            Width = 0.7,
            Height = 13,
            Background = brush,
            Opacity = 0.55
        };
        Canvas.SetLeft(b, left);
        Canvas.SetTop(b, 8);
        return b;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            bool wifiOn = SysStore.I.Wifi;
            bool btOn = SysStore.I.Bluetooth;
            _wifiPill.Background = wifiOn ? Ui.A(Sys.C("Lb.Accent"), 0.18) : Sys.AT("Lb.Text", 0.08);
            _wifiPill.BorderBrush = wifiOn ? Ui.A(Sys.C("Lb.Accent"), 0.92) : Sys.AT("Lb.Text", 0.12);
            if (_wifiIcon != null)
                _wifiIcon.Stroke = wifiOn ? Sys.Br("Lb.Accent") : Sys.Br("Lb.Text2");
            if (_btIcon != null)
                _btIcon.Stroke = btOn ? Sys.Br("Lb.Text") : Sys.Br("Lb.Text2");
            _btPill.Background = btOn ? Sys.AT("Lb.Text", 0.13) : Sys.AT("Lb.Text", 0.07);
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new SysQuickTogglesCard();
    public override double CardWidth => 360;
}

/// <summary>Tray tile: a chevron that opens the Bluetooth / devices card.</summary>
public sealed class SysTrayWidget : WidgetBase
{
    public override string Id => "tray";
    public override string Category => "system";
    public override string DisplayName => "Tray";
    public override double Aspect => 1.0;

    public SysTrayWidget()
    {
        Content = new Grid
        {
            Children = { Sys.Icon(SysIcons.ChevronUp, 8.4, Sys.Br("Lb.Text"), 1.4) }
        };
        // opens Windows' real hidden-icons tray panel
        MouseLeftButtonUp += (_, _) => TrayOverflow.Open();
    }
}

/// <summary>Keyboard layout tile ("ENG").</summary>
public sealed class SysLanguageWidget : WidgetBase
{
    private readonly TextBlock _label;
    private string _last = "ENG";

    public override string Id => "language";
    public override string Category => "system";
    public override string DisplayName => "Language";
    public override double Aspect => 1.0;

    public SysLanguageWidget()
    {
        _label = Sys.Num("ENG", 10.2, Sys.Br("Lb.Text"), 12);
        _label.TextAlignment = TextAlignment.Center;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment = VerticalAlignment.Center;
        Content = new Grid { Children = { _label } };
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            string code = "ENG";
            var lang = InputLanguageManager.Current?.CurrentInputLanguage;
            if (lang != null)
            {
                var iso = lang.ThreeLetterISOLanguageName;
                if (!string.IsNullOrWhiteSpace(iso) && iso.Length >= 3) code = iso[..3].ToUpperInvariant();
            }
            if (code != _last)
            {
                _last = code;
                _label.Text = code;
            }
        }
        catch { }
    }
}

/// <summary>Theme toggle tile: sun / moon segmented control.</summary>
public sealed class SysThemeToggleWidget : WidgetBase
{
    private readonly Border _active;
    private readonly Path _sun;
    private readonly Path _moon;
    private readonly Grid _seg;

    public override string Id => "theme-toggle";
    public override string Category => "system";
    public override string DisplayName => "Theme Toggle";
    public override double Aspect => 1.12;

    public SysThemeToggleWidget()
    {
        var track = new Border
        {
            Width = 36.6,
            Height = 19.4,
            CornerRadius = new CornerRadius(9.7),
            Background = Sys.AT("Lb.Text", 0.09),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _seg = new Grid { Width = 36.6, Height = 19.4 };
        _seg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _seg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _active = new Border
        {
            Width = 16.6,
            Height = 16.6,
            CornerRadius = new CornerRadius(8.3),
            Background = Sys.AT("Lb.Text", 0.17),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(1.4, 0, 0, 0)
        };
        Grid.SetColumn(_active, 0);
        _seg.Children.Add(_active);

        _sun = Sys.Icon(SysIcons.Sun, 10, Sys.Br("Lb.Text"), 1.2);
        _sun.HorizontalAlignment = HorizontalAlignment.Center;
        _sun.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_sun, 0);
        _seg.Children.Add(_sun);

        _moon = Sys.Icon(SysIcons.Moon, 10.6, Sys.Br("Lb.Text2"), 1.2);
        _moon.HorizontalAlignment = HorizontalAlignment.Center;
        _moon.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_moon, 1);
        _seg.Children.Add(_moon);

        var host = new Grid();
        host.Children.Add(track);
        host.Children.Add(_seg);
        Content = host;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            // The reference tile shows the sun side selected; the moon side stays dim.
            const bool dark = false;
            Grid.SetColumn(_active, dark ? 1 : 0);
            _active.HorizontalAlignment = dark ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            _active.Margin = dark ? new Thickness(0, 0, 1.4, 0) : new Thickness(1.4, 0, 0, 0);
            _sun.Stroke = dark ? Sys.Br("Lb.Text2") : Sys.Br("Lb.Text");
            _moon.Stroke = dark ? Sys.Br("Lb.Text") : Sys.Br("Lb.Text2");
        }
        catch { }
    }
}

/// <summary>Brightness tile with an iOS-style slider.</summary>
public sealed class SysBrightnessWidget : WidgetBase
{
    private readonly MiniBar _slider;
    private readonly TextBlock _value;

    public override string Id => "brightness";
    public override string Category => "system";
    public override string DisplayName => "Brightness";
    public override double Aspect => 3.67;

    public SysBrightnessWidget()
    {
        var root = new Grid { Margin = new Thickness(9.7, 2.5, 9.7, 3) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20.5) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var sun = Sys.Icon(SysIcons.Sun, 8.8, Sys.Br("Lb.Text2"), 1.15);
        var label = Sys.Txt("Brightness", 7.9, Sys.Br("Lb.Text"), FontWeights.Bold, 10);
        label.Margin = new Thickness(3.5, 0, 0, 0);
        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(sun);
        left.Children.Add(label);
        head.Children.Add(left);
        _value = Sys.Num("70%", 9.8, Sys.Br("Lb.Text2"), 11.6);
        _value.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(_value, 2);
        head.Children.Add(_value);
        Grid.SetRow(head, 0);
        root.Children.Add(head);

        _slider = new MiniBar
        {
            Height = 15.2,
            Radius = 7.6,
            Value = 70,
            FillBrush = Sys.Br("Lb.Text"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(_slider, 1);
        root.Children.Add(_slider);

        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            int v = rt.Toggles.Brightness ?? 70;
            _slider.Value = v;
            _value.Text = v.ToString() + "%";
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new SysSliderCard("Brightness", true);
    public override double CardWidth => 340;
}

/// <summary>Do Not Disturb tile.</summary>
public sealed class SysDndWidget : WidgetBase
{
    private readonly Border _circle;
    private readonly Path _icon;

    public override string Id => "do-not-disturb";
    public override string Category => "system";
    public override string DisplayName => "Do Not Disturb";
    public override double Aspect => 1.0;

    public SysDndWidget()
    {
        _icon = Sys.Icon(SysIcons.Moon, 10.6, Sys.Br("Lb.Text2"), 1.2);
        _circle = new Border
        {
            Width = 27,
            Height = 27,
            CornerRadius = new CornerRadius(13.5),
            Background = Sys.AT("Lb.Text", 0.08),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = _icon
        };
        Content = new Grid { Children = { _circle } };
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            bool on = rt.Toggles.Dnd;
            _circle.Background = on ? Ui.A(Sys.C("Lb.Accent"), 0.2) : Sys.AT("Lb.Text", 0.08);
            _icon.Stroke = on ? Sys.Br("Lb.Accent") : Sys.Br("Lb.Text2");
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => new SysQuickTogglesCard();
    public override double CardWidth => 360;
}

/// <summary>Notifications bell tile.</summary>
public sealed class SysNotificationsWidget : WidgetBase
{
    public override string Id => "notifications";
    public override string Category => "system";
    public override string DisplayName => "Notifications";
    public override double Aspect => 1.0;

    public SysNotificationsWidget()
    {
        Content = new Grid
        {
            Children =
            {
                new Border
                {
                    Width = 27,
                    Height = 27,
                    CornerRadius = new CornerRadius(13.5),
                    Background = Sys.AT("Lb.Text", 0.13),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = Sys.Icon(SysIcons.Bell, 11, Sys.Br("Lb.Text"), 1.25)
                }
            }
        };
    }

    public override FrameworkElement? CreateCard() => new SysNotificationsCard();
    public override double CardWidth => 360;
}

/// <summary>Show desktop tile.</summary>
public sealed class SysShowDesktopWidget : WidgetBase
{
    public override string Id => "show-desktop";
    public override string Category => "system";
    public override string DisplayName => "Show Desktop";
    public override double Aspect => 1.0;

    public SysShowDesktopWidget()
    {
        Content = new Grid
        {
            Children =
            {
                new Border
                {
                    Width = 27,
                    Height = 27,
                    CornerRadius = new CornerRadius(13.5),
                    Background = Sys.AT("Lb.Text", 0.13),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = Sys.Icon(SysIcons.Monitor, 12.4, Sys.Br("Lb.Text"), 1.25)
                }
            }
        };
    }

    public override void OnTick(AppRuntime rt)
    {
        // no live state yet: the tile is a shortcut
    }
}

/// <summary>Keyboard tile (opens the on-screen keyboard hint card).</summary>
public sealed class SysKeyboardWidget : WidgetBase
{
    public override string Id => "keyboard";
    public override string Category => "system";
    public override string DisplayName => "Keyboard";
    public override double Aspect => 1.0;

    public SysKeyboardWidget()
    {
        Content = new Grid
        {
            Children =
            {
                new Border
                {
                    Width = 27,
                    Height = 27,
                    CornerRadius = new CornerRadius(13.5),
                    Background = Sys.AT("Lb.Text", 0.13),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = Sys.Icon(SysIcons.Keyboard, 12.6, Sys.Br("Lb.Text"), 1.2)
                }
            }
        };
    }
}
