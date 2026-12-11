using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------------------------------------
//  weather  1.90  - a big sun, the temperature and today's high / low.
// ---------------------------------------------------------------------------------------------
public sealed class WeatherTile : WxTileBase
{
    public override string Id => "weather";
    public override string DisplayName => "Weather";
    public override double Aspect => 1.90;

    private readonly WxIcon _icon;
    private readonly TextBlock _temp;
    private readonly TextBlock _range;

    // portrait (vertical dock): icon over temperature over high / low
    private readonly StackPanel _portrait;
    private readonly WxIcon _vIcon;
    private readonly TextBlock _vTemp;
    private readonly TextBlock _vRange;
    public override bool HasVerticalLayout => true;
    public override double VerticalAspect => 44.0 / 60;
    public override void OnDockOrientationChanged(bool vertical) => Content = vertical ? _portrait : Board;

    public WeatherTile()
    {
        _icon = new WxIcon(WxKind.Sun, 20.9);
        Place(Board, _icon, 11.1, 11.6);
        _temp = WxText.Add(Board, "36°", 15.6, 40.5, 11.5, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Left, Ui.NumFont);
        _range = WxText.Add(Board, "H 41° L 29°", 6.7, 40.3, 28.3, Theme.Brush("Eb.Text2"), FontWeights.Medium);

        _portrait = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 4, 3, 4) };
        _vIcon = new WxIcon(WxKind.Sun, 17) { HorizontalAlignment = HorizontalAlignment.Center };
        _portrait.Children.Add(_vIcon);
        _vTemp = Ui.Num("36°", 12.5, Theme.Brush("Eb.Text"));
        _vTemp.FontFamily = Ui.NumFont;
        _vTemp.HorizontalAlignment = HorizontalAlignment.Center;
        _vTemp.Margin = new Thickness(2.5, 1, 0, 0);   // the degree sign leans the number left
        _portrait.Children.Add(_vTemp);
        _vRange = Ui.Text("H 41° L 29°", 5.6, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _vRange.FontFamily = Ui.TxtFont;
        _vRange.HorizontalAlignment = HorizontalAlignment.Center;
        _portrait.Children.Add(_vRange);
        OnDockOrientationChanged(SettingsStore.Current.IsVertical);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            _temp.Text = w.TempText;
            _range.Text = w.RangeText;
            var kind = WxUi.KindFor(w.Code, !w.CurrentIsDay);
            _icon.Set(kind);
            _vTemp.Text = w.TempText;
            _vRange.Text = w.RangeText;
            _vIcon.Set(kind);
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => WeatherCard.Build());
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  weather-details  3.34  - glyph + temperature | wind, rain, H/L rows.
// ---------------------------------------------------------------------------------------------
public sealed class WeatherDetailsTile : WxTileBase
{
    public override string Id => "weather-details";
    public override string DisplayName => "Weather Details";
    public override double Aspect => 3.34;

    private readonly WxIcon _icon;
    private readonly TextBlock _temp;
    private readonly TextBlock _cond;
    private readonly TextBlock _wind;
    private readonly TextBlock _rain;
    private readonly TextBlock _hl;

    public WeatherDetailsTile()
    {
        _icon = new WxIcon(WxKind.Sun, 18.6);
        Place(Board, _icon, 12.2, 12.8);
        _temp = WxText.Add(Board, "36°", 13.5, 37.7, 12.1, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Left, Ui.NumFont);
        _cond = WxText.Add(Board, "Clear", 6.7, 37.3, 27.7, Theme.Brush("Eb.Text2"), FontWeights.Medium);

        var divider = new Rectangle { Width = 0.9, Height = 29.5, Fill = Theme.Brush("Eb.Line") };
        Place(Board, divider, 84.0, 7.5);

        var windIcon = new WxIcon(WxKind.Wind, 9.9) { Height = 6.8 };
        Place(Board, windIcon, 92.8, 9.0);
        var drop = new WxIcon(WxKind.Droplet, 6.7) { Height = 8.6 };
        Place(Board, drop, 94.3, 18.5);

        _wind = WxText.Add(Board, "17 km/h", 7.5, 107.6, 8.9, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _rain = WxText.Add(Board, "0 mm", 7.5, 107.0, 18.8, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        WxText.Add(Board, "H/L", 7.0, 92.9, 30.6, new SolidColorBrush(WxPaint.HlOrange), FontWeights.Bold);
        _hl = WxText.Add(Board, "41° / 29°", 7.5, 107.0, 30.3, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            _temp.Text = w.TempText;
            _cond.Text = w.Condition;
            _wind.Text = w.WindText;
            _rain.Text = w.RainText;
            _hl.Text = $"{w.Deg(w.HighC)} / {w.Deg(w.LowC)}";
            _icon.Set(WxUi.KindFor(w.Code, !w.CurrentIsDay));
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => WeatherCard.BuildDetails());
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  today-and-forecast  3.99  - today's glyph, temperature and the next three days.
// ---------------------------------------------------------------------------------------------
public sealed class TodayForecastTile : WxTileBase
{
    public override string Id => "today-and-forecast";
    public override string DisplayName => "Today & Forecast";
    public override double Aspect => 3.99;

    private readonly WxIcon _icon;
    private readonly TextBlock _temp;
    private readonly TextBlock[] _labels = new TextBlock[3];
    private readonly WxIcon[] _icons = new WxIcon[3];
    private readonly TextBlock[] _high = new TextBlock[3];
    private readonly TextBlock[] _low = new TextBlock[3];

    public TodayForecastTile()
    {
        _icon = new WxIcon(WxKind.Sun, 18.6);
        Place(Board, _icon, 11.1, 12.8);
        _temp = WxText.Add(Board, "36°", 13.5, 36.3, 11.9, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Left, Ui.NumFont);
        WxText.Add(Board, "Today", 6.7, 36.0, 27.8, Theme.Brush("Eb.Text2"), FontWeights.Medium);

        var divider = new Rectangle { Width = 0.9, Height = 30.0, Fill = Theme.Brush("Eb.Line") };
        Place(Board, divider, 65.3, 7.0);

        for (int i = 0; i < 3; i++)
        {
            double cx = 83.0 + 34.9 * i;
            _labels[i] = WxText.Add(Board, "Fri", 6.8, cx, 5.7, Theme.Brush("Eb.Text2"), FontWeights.Medium, WxAlign.Center);
            _icons[i] = new WxIcon(WxKind.Sun, 12.9);
            PlaceCentered(Board, _icons[i], cx, 15.1);
            _high[i] = WxText.Add(Board, "39°", 8.2, cx - 3.0, 32.5, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
                WxAlign.Right, Ui.NumFont);
            _low[i] = WxText.Add(Board, "29°", 8.2, cx + 3.0, 32.5, Theme.Brush("Eb.Text2"), FontWeights.SemiBold,
                WxAlign.Left, Ui.NumFont);
        }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            _temp.Text = w.TempText;
            _icon.Set(WxUi.KindFor(w.Code, !w.CurrentIsDay));
            for (int i = 0; i < 3; i++)
            {
                var day = i + 1 < w.Days.Count ? w.Days[i + 1] : (w.Days.Count > 0 ? w.Days[^1] : null);
                if (day == null) continue;
                _labels[i].Text = day.Date.ToString("ddd", CultureInfo.InvariantCulture);
                _icons[i].Set(WxUi.KindFor(day.Code, false));
                _high[i].Text = w.Deg(day.HighC);
                _low[i].Text = w.Deg(day.LowC);
                double cx = 83.0 + 34.9 * i;
                WxText.Move(_labels[i], Board, cx, WxAlign.Center);
                WxText.Move(_high[i], Board, cx - 3.0, WxAlign.Right);
                WxText.Move(_low[i], Board, cx + 3.0, WxAlign.Left);
            }
        }
        catch { }
    }
}

// ---------------------------------------------------------------------------------------------
//  weather-status  3.49  - blue gradient card with condition, city and the sun/cloud art.
// ---------------------------------------------------------------------------------------------
public sealed class WeatherStatusTile : WxTileBase
{
    public override string Id => "weather-status";
    public override string DisplayName => "Weather Status";
    public override double Aspect => 3.49;
    public override bool Chrome => false;
    public override bool Opaque => true;
    public override double Radius => 10;

    private readonly TextBlock _cond;
    private readonly TextBlock _city;
    private readonly TextBlock _temp;
    private readonly WxStatusArt _art;
    private readonly Canvas _layer = new();

    public WeatherStatusTile()
    {
        // blue gradient card
        var bg = new Border
        {
            CornerRadius = new CornerRadius(Radius),
            Background = new LinearGradientBrush(
                Color.FromRgb(0x4C, 0x9A, 0xE8), Color.FromRgb(0x2C, 0x73, 0xD6), 135)
        };
        var root = new Grid();
        root.Children.Add(bg);

        _art = new WxStatusArt { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        root.Children.Add(_art);

        root.Children.Add(_layer);
        _cond = WxText.Add(_layer, "Partly cloudy", 10.6, 10.3, 10.5, Brushes.White, FontWeights.Bold);
        _city = WxText.Add(_layer, "Lisbon", 8.8, 10.5, 26.3, Ui.A(Colors.White, 0.86), FontWeights.Normal);
        _temp = WxText.Add(_layer, "17°", 26.5, 119.0, 13.2, Brushes.White, FontWeights.Light, WxAlign.Right, Ui.NumFont);

        Content = root;
        ClipToBounds = true;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            _cond.Text = w.StatusCondition;
            _city.Text = w.City;
            _temp.Text = w.Deg(w.StatusTempC);
            WxText.Move(_temp, _layer, 119.0, WxAlign.Right);
            _art.BaseKind = WxUi.KindFor(w.IsLive ? w.Code : 2, false);
            _art.ShowCloud = _art.BaseKind is WxKind.SunCloud or WxKind.Cloud or WxKind.Rain or WxKind.Snow or WxKind.Thunder;
            _art.InvalidateVisual();
        }
        catch { }
    }
}

// ---------------------------------------------------------------------------------------------
//  hourly  4.17  - Now / +1h ... six columns with a highlighted "Now" cell.
// ---------------------------------------------------------------------------------------------
public sealed class HourlyTile : WxTileBase
{
    public override string Id => "hourly";
    public override string DisplayName => "Hourly";
    public override double Aspect => 4.17;

    private const int Columns = 6;
    private const double Inset = 5.2;
    private const double Pitch = 28.77;

    private readonly TextBlock[] _labels = new TextBlock[Columns];
    private readonly WxIcon[] _icons = new WxIcon[Columns];
    private readonly TextBlock[] _temps = new TextBlock[Columns];

    public HourlyTile()
    {
        var pill = new Border
        {
            Width = 29.5,
            Height = 38.4,
            CornerRadius = new CornerRadius(9),
            Background = Ui.A(Colors.White, 0.085)
        };
        Place(Board, pill, 4.3, 2.1);

        for (int i = 0; i < Columns; i++)
        {
            double cx = Inset + Pitch / 2 + Pitch * i;
            _labels[i] = WxText.Add(Board, i == 0 ? "Now" : "5PM", 6.8, cx, 5.7,
                i == 0 ? Theme.Brush("Eb.Text") : Theme.Brush("Eb.Text2"),
                i == 0 ? FontWeights.Bold : FontWeights.Medium, WxAlign.Center);
            _icons[i] = new WxIcon(i < 3 ? WxKind.Sun : WxKind.Moon, 12.9);
            if (i >= 3) _icons[i].PaleMoon = true;
            PlaceCentered(Board, _icons[i], cx, 15.1);
            _temps[i] = WxText.Add(Board, "36°", 8.0, cx, 32.6, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
                WxAlign.Center, Ui.NumFont);
        }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            for (int i = 0; i < Columns; i++)
            {
                if (i >= w.Hours.Count) continue;
                var hour = w.Hours[i];
                _labels[i].Text = w.HourLabel(i, hour.Time);
                _icons[i].Set(WxUi.KindAt(w, hour));
                _temps[i].Text = w.Deg(hour.TempC);
                double cx = Inset + Pitch / 2 + Pitch * i;
                WxText.Move(_labels[i], Board, cx, WxAlign.Center);
                WxText.Move(_temps[i], Board, cx, WxAlign.Center);
            }
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => WeatherCard.BuildHourly());
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  sunrise-and-sunset  3.04  - the day arc with the sun, rise and set times.
// ---------------------------------------------------------------------------------------------
public sealed class SunriseTile : WxTileBase
{
    public override string Id => "sunrise-and-sunset";
    public override string DisplayName => "Sunrise & Sunset";
    public override double Aspect => 3.04;

    private readonly WxSunArc _arc;
    private readonly TextBlock _rise;
    private readonly TextBlock _set;

    public SunriseTile()
    {
        _arc = new WxSunArc { Width = 126, Height = 11 };
        Place(Board, _arc, 3.0, 12.0);

        var riseIcon = new WxIcon(WxKind.SunriseIcon, 9.8);
        Place(Board, riseIcon, 4.5, 26.4);
        var setIcon = new WxIcon(WxKind.SunsetIcon, 9.8);
        Place(Board, setIcon, 119.2, 26.4);

        _rise = WxText.Add(Board, "6:10 AM", 7.0, 17.4, 28.1, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Left, Ui.NumFont);
        _set = WxText.Add(Board, "6:05 PM", 7.0, 115.9, 28.1, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Right, Ui.NumFont);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            _rise.Text = WeatherService.ClockText(w.Sunrise);
            _set.Text = WeatherService.ClockText(w.Sunset);
            WxText.Move(_set, Board, 115.9, WxAlign.Right);
            _arc.Progress = w.DayProgress;
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => WeatherCard.BuildSunrise());
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  7-days  4.53  - month header, today's glyph and temperature, seven day columns.
// ---------------------------------------------------------------------------------------------
public sealed class SevenDaysTile : WxTileBase
{
    public override string Id => "7-days";
    public override string DisplayName => "7 Days";
    public override double Aspect => 4.53;

    private const double Pitch = 26.5;
    private const double FirstCenter = 20.2;

    private readonly TextBlock _month;
    private readonly TextBlock _temp;
    private readonly WxIcon _glyph;
    private readonly Border _todayPill;
    private readonly TextBlock[] _labels = new TextBlock[7];
    private readonly TextBlock[] _numbers = new TextBlock[7];

    public SevenDaysTile()
    {
        _month = WxText.Add(Board, "October", 8.7, 11.0, 7.7, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _glyph = new WxIcon(WxKind.SunOutline, 7.7) { Tint = Theme.Brush("Eb.Text3") };
        Place(Board, _glyph, 162.5, 5.1);
        _temp = WxText.Add(Board, "36°", 9.8, 186.3, 5.1, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Right, Ui.NumFont);

        _todayPill = new Border
        {
            Width = 24.0,
            Height = 22.2,
            CornerRadius = new CornerRadius(6.5),
            Background = Theme.Brush("Eb.Blue")
        };
        Place(Board, _todayPill, FirstCenter - 12.0, 17.9);

        for (int i = 0; i < 7; i++)
        {
            double cx = FirstCenter + Pitch * i;
            _labels[i] = WxText.Add(Board, "Mon", 5.9, cx, 21.0, Theme.Brush("Eb.Text2"), FontWeights.Medium, WxAlign.Center);
            _numbers[i] = WxText.Add(Board, "1", 8.9, cx, 29.1,
                i == 0 ? Brushes.White : Theme.Brush("Eb.Text"), FontWeights.SemiBold, WxAlign.Center, Ui.NumFont);
        }
        // today's name is white on the blue pill
        _labels[0].Foreground = Brushes.White;
        _labels[0].FontWeight = FontWeights.SemiBold;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var w = WeatherService.I;
            w.Poll();
            var today = w.Days.Count > 0 ? w.Days[0].Date : DateTime.Now.Date;
            _month.Text = today.ToString("MMMM", CultureInfo.InvariantCulture);
            _temp.Text = w.TempText;
            WxText.Move(_temp, Board, 186.3, WxAlign.Right);
            for (int i = 0; i < 7; i++)
            {
                var d = today.AddDays(i);
                double cx = FirstCenter + Pitch * i;
                _labels[i].Text = d.ToString("ddd", CultureInfo.InvariantCulture);
                _numbers[i].Text = d.Day.ToString(CultureInfo.InvariantCulture);
                _labels[i].Foreground = i == 0 ? Brushes.White : Theme.Brush("Eb.Text2");
                _numbers[i].Foreground = i == 0 ? Brushes.White : Theme.Brush("Eb.Text");
                WxText.Move(_labels[i], Board, cx, WxAlign.Center);
                WxText.Move(_numbers[i], Board, cx, WxAlign.Center);
            }
        }
        catch { }
    }
}
