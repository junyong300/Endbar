using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Clock: large readable time with seconds and the date.</summary>
public sealed class DockClockTile : WidgetBase
{
    private readonly TextBlock _time;
    private readonly TextBlock _date;

    public override string Id => "clock";
    public override string Category => "clocks";
    public override string DisplayName => "Clock";
    public override double Aspect => 2.24;
    public override double VerticalAspect => 0.75;
    public override bool HasVerticalLayout => true;
    private bool _vertical;

    public DockClockTile()
    {
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5.5, 0, 6, 0) };
        _time = new TextBlock
        {
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            LineHeight = 24,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        _date = ProdKit.T("Sun 11 Oct", 6.6, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _date.Margin = new Thickness(0, 0.6, 0, 0);
        col.Children.Add(_time);
        col.Children.Add(_date);
        Content = col;
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }
    public override void OnDockOrientationChanged(bool vertical)
    {
        _vertical = vertical;
        _time.TextAlignment = vertical ? TextAlignment.Center : TextAlignment.Left;
        _date.TextAlignment = vertical ? TextAlignment.Center : TextAlignment.Left;
    }


    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = rt.Settings;
            var now = rt.Now;
            var white = Theme.Brush("Lb.Text");
            var dim = Ui.A(Theme.ColorOf("Lb.Text"), 0.45);
            double mainSize = _vertical ? 13.5 : 22;
            double detailSize = _vertical ? 8 : 11.5;
            _time.Inlines.Clear();
            string main = s.Hour12 ? now.ToString("h:mm", CultureInfo.InvariantCulture) : now.ToString("HH:mm", CultureInfo.InvariantCulture);
            _time.Inlines.Add(new System.Windows.Documents.Run(main)
            {
                FontSize = mainSize,
                Foreground = white
            });
            if (_vertical && (s.ShowSeconds || s.Hour12))
                _time.Inlines.Add(new System.Windows.Documents.LineBreak());
            if (s.ShowSeconds)
            {
                _time.Inlines.Add(new System.Windows.Documents.Run(now.ToString(":ss", CultureInfo.InvariantCulture))
                {
                    FontSize = _vertical ? 8 : mainSize,
                    Foreground = dim
                });
            }
            if (s.Hour12)
            {
                _time.Inlines.Add(new System.Windows.Documents.Run(" " + Fmt.AmPm(now))
                {
                    FontSize = detailSize,
                    Foreground = white,
                    FontWeight = FontWeights.SemiBold
                });
            }
            _date.Text = now.ToString(_vertical ? "ddd d" : "ddd d MMM", CultureInfo.InvariantCulture);
        }
        catch { }
    }
}

/// <summary>Date: the full date, set large.</summary>
public sealed class DockDateTile : WidgetBase
{
    private readonly TextBlock _dayName;
    private readonly TextBlock _date;

    public override string Id => "date";
    public override string Category => "clocks";
    public override string DisplayName => "Date";
    public override double Aspect => 3.04;
    public override double VerticalAspect => 0.8;
    public override bool HasVerticalLayout => true;
    private bool _vertical;

    public DockDateTile()
    {
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10.5, 0, 8, 0) };
        _dayName = ProdKit.T("Thursday", 7.8, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _date = ProdKit.T("October 1", 12.0, Theme.Brush("Lb.Text"), FontWeights.Bold);
        _date.Margin = new Thickness(0, -0.5, 0, 0);
        col.Children.Add(_dayName);
        col.Children.Add(_date);
        Content = col;
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical)
    {
        _vertical = vertical;
        _dayName.TextAlignment = vertical ? TextAlignment.Center : TextAlignment.Left;
        _date.TextAlignment = vertical ? TextAlignment.Center : TextAlignment.Left;
        if (Content is StackPanel col)
            col.Margin = vertical ? new Thickness(1) : new Thickness(10.5, 0, 8, 0);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _dayName.Text = rt.Now.ToString(_vertical ? "ddd" : "dddd", CultureInfo.InvariantCulture);
            _date.Text = rt.Now.ToString(_vertical ? "MMM d" : "MMMM d", CultureInfo.InvariantCulture);
        }
        catch { }
    }
}

/// <summary>Today: weekday, date, time and the weather, split by a hairline.</summary>
public sealed class DockTodayTile : WidgetBase
{
    private readonly TextBlock _weekday;
    private readonly TextBlock _date;
    private readonly TextBlock _time;
    private readonly TextBlock _ampm;
    private readonly TextBlock _weather;
    private readonly Grid _horizontalRoot = new();
    private readonly StackPanel _verticalRoot = new();
    private readonly StackPanel _left;
    private readonly StackPanel _right;
    private readonly Border _divider;

    public override string Id => "today";
    public override string Category => "clocks";
    public override string DisplayName => "Today";
    public override double Aspect => 3.09;
    public override double VerticalAspect => 0.65;
    public override bool HasVerticalLayout => true;
    private bool _vertical;

    public DockTodayTile()
    {
        _horizontalRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _horizontalRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _horizontalRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 4, 0) };
        _weekday = ProdKit.T("THURSDAY", 8.2, Theme.Brush("Lb.Red"), FontWeights.Bold);
        _date = ProdKit.T("Oct 1", 10.4, Theme.Brush("Lb.Text"), FontWeights.Bold);
        _date.Margin = new Thickness(0, 0.6, 0, 0);
        _left.Children.Add(_weekday);
        _left.Children.Add(_date);

        _divider = new Border { Width = 0.8, Background = Theme.Brush("Lb.Line"), Margin = new Thickness(0, 9, 0, 9) };

        _right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 12, 0) };
        var timeRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        _time = ProdKit.Num("5:04", 12.4, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        _ampm = ProdKit.T("PM", 6.8, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        _ampm.Margin = new Thickness(2.5, 3.2, 0, 0);
        timeRow.Children.Add(_time);
        timeRow.Children.Add(_ampm);
        var weatherRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        var sun = ProdKit.Sun(8.4, Color.FromRgb(0xFF, 0xC8, 0x3C));
        sun.Margin = new Thickness(0, 0, 3, 0);
        _weather = ProdKit.T("36°", 7.8, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        weatherRow.Children.Add(sun);
        weatherRow.Children.Add(_weather);
        _right.Children.Add(timeRow);
        _right.Children.Add(weatherRow);

        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnDockOrientationChanged(bool vertical)
    {
        _vertical = vertical;
        _horizontalRoot.Children.Clear();
        _verticalRoot.Children.Clear();
        if (vertical)
        {
            _left.Margin = new Thickness(0);
            _right.Margin = new Thickness(0);
            _right.HorizontalAlignment = HorizontalAlignment.Center;
            _divider.Width = 26;
            _divider.Height = 0.8;
            _divider.Margin = new Thickness(0, 3, 0, 3);
            _verticalRoot.Children.Add(_left);
            _verticalRoot.Children.Add(_divider);
            _verticalRoot.Children.Add(_right);
            Content = _verticalRoot;
        }
        else
        {
            _left.Margin = new Thickness(9, 0, 4, 0);
            _right.Margin = new Thickness(8, 0, 12, 0);
            _right.HorizontalAlignment = HorizontalAlignment.Stretch;
            _divider.Width = 0.8;
            _divider.Height = double.NaN;
            _divider.Margin = new Thickness(0, 9, 0, 9);
            Grid.SetColumn(_left, 0);
            Grid.SetColumn(_divider, 1);
            Grid.SetColumn(_right, 2);
            _horizontalRoot.Children.Add(_left);
            _horizontalRoot.Children.Add(_divider);
            _horizontalRoot.Children.Add(_right);
            Content = _horizontalRoot;
        }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var now = rt.Now;
            _weekday.Text = now.ToString(_vertical ? "ddd" : "dddd", CultureInfo.InvariantCulture).ToUpperInvariant();
            _date.Text = now.ToString("MMM d", CultureInfo.InvariantCulture);
            var s = rt.Settings;
            _time.Text = s.Hour12 ? now.ToString("h:mm", CultureInfo.InvariantCulture) : now.ToString("HH:mm", CultureInfo.InvariantCulture);
            _ampm.Text = s.Hour12 ? Fmt.AmPm(now) : "";
            _ampm.Visibility = s.Hour12 ? Visibility.Visible : Visibility.Collapsed;
            _weather.Text = WeatherStore.I.TempText;
        }
        catch { }
    }
}

/// <summary>Day Number: today's date as a little calendar page.</summary>
public sealed class DayNumberTile : WidgetBase
{
    private readonly TextBlock _dow;
    private readonly TextBlock _day;

    public override string Id => "day-number";
    public override string Category => "clocks";
    public override string DisplayName => "Day Number";
    public override double Aspect => 1.0;

    public DayNumberTile()
    {
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        _dow = ProdKit.T("THU", 5.6, Theme.Brush("Lb.Red"), FontWeights.Bold, TextAlignment.Center);
        _dow.HorizontalAlignment = HorizontalAlignment.Center;
        _day = ProdKit.T("1", 16.5, Theme.Brush("Lb.Text"), FontWeights.SemiBold, TextAlignment.Center);
        _day.FontFamily = Ui.NumFont;
        _day.HorizontalAlignment = HorizontalAlignment.Center;
        _day.Margin = new Thickness(0, -2.5, 0, 0);
        col.Children.Add(_dow);
        col.Children.Add(_day);
        Content = col;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            _dow.Text = rt.Now.ToString("ddd", CultureInfo.InvariantCulture).ToUpperInvariant();
            _day.Text = rt.Now.Day.ToString();
        }
        catch { }
    }
}

/// <summary>World Time: one city, its time and how far it is from here.</summary>
public sealed class WorldTimeTile : WidgetBase
{
    private readonly TextBlock _city;
    private readonly TextBlock _sub;
    private readonly TextBlock _time;
    private readonly TextBlock _ampm;
    private readonly Border _dot;

    public override string Id => "world-time";
    public override string Category => "clocks";
    public override string DisplayName => "World Time";
    public override double Aspect => 3.57;

    private static readonly (string City, string Zone, string Dot)[] Cities =
    {
        ("Paris", "Romance Standard Time", "Lb.Yellow"),
        ("New York", "Eastern Standard Time", "Lb.Blue"),
        ("London", "GMT Standard Time", "Lb.Green"),
        ("Tokyo", "Tokyo Standard Time", "Lb.Pink"),
        ("Sydney", "AUS Eastern Standard Time", "Lb.Purple")
    };

    private static int _cityIndex;
    private DateTime _lastSwitch = DateTime.MinValue;

    public WorldTimeTile()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12.3, 0, 4, 0) };
        var cityRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _dot = new Border
        {
            Width = 6,
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = Theme.Brush("Lb.Yellow"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5.5, 0)
        };
        _city = ProdKit.T("Paris", 8.8, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        cityRow.Children.Add(_dot);
        cityRow.Children.Add(_city);
        _sub = ProdKit.T("Today, −3h", 7.2, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _sub.Margin = new Thickness(0, 1, 0, 0);
        left.Children.Add(cityRow);
        left.Children.Add(_sub);
        Grid.SetColumn(left, 1);
        root.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        _time = ProdKit.Num("2:04", 18, Theme.Brush("Lb.Text"));
        _time.FontFamily = Ui.NumFont;
        _time.Margin = new Thickness(0, -1.5, 0, 0);
        _ampm = ProdKit.T("PM", 8, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        _ampm.Margin = new Thickness(2.5, 4, 0, 0);
        right.Children.Add(_time);
        right.Children.Add(_ampm);
        Grid.SetColumn(right, 2);
        root.Children.Add(right);

        ProdKit.Tap(root, CycleCity, hover: false);
        Content = root;
    }

    private static void CycleCity() => _cityIndex = (_cityIndex + 1) % Cities.Length;

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var now = rt.Now;
            var info = Cities[_cityIndex];
            _city.Text = info.City;
            _dot.Background = Theme.Brush(info.Dot);
            DateTime cityTime;
            try
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById(info.Zone);
                cityTime = TimeZoneInfo.ConvertTime(now, zone);
            }
            catch { cityTime = now; }
            double diff = Math.Round((cityTime - now).TotalHours);
            string diffText = diff == 0 ? "same time" : diff > 0 ? $"Today, +{diff}h" : $"Today, −{Math.Abs(diff)}h";
            var dayDiff = (cityTime.Date - now.Date).Days;
            if (dayDiff > 0) diffText = diffText.Replace("Today", "Tomorrow");
            else if (dayDiff < 0) diffText = diffText.Replace("Today", "Yesterday");
            _sub.Text = cityTime.Date == now.Date ? diffText : diffText;
            var s = rt.Settings;
            _time.Text = s.Hour12 ? cityTime.ToString("h:mm", CultureInfo.InvariantCulture) : cityTime.ToString("HH:mm", CultureInfo.InvariantCulture);
            _ampm.Text = s.Hour12 ? cityTime.ToString("tt", CultureInfo.InvariantCulture).ToUpperInvariant() : "";
            _ampm.Visibility = s.Hour12 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch { }
    }
}
