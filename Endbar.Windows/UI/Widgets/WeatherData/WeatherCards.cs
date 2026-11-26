using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>Real app-sized panels opened by clicking the weather tiles.</summary>
public static class WeatherCard
{
    private static StackPanel Panel() => new() { Margin = new Thickness(14) };

    private static Rectangle Line(double top = 10, double bottom = 10) => new()
    {
        Height = 1,
        Fill = Theme.Brush("Lb.Line"),
        Margin = new Thickness(0, top, 0, bottom)
    };

    private static TextBlock Label(string text, double size = 6.6) =>
        Ui.Text(text, size, Theme.Brush("Lb.Text2"), FontWeights.Medium);

    // ------------------------------------------------------------------ main weather card

    public static FrameworkElement Build()
    {
        var w = WeatherService.I;
        var root = Panel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var glyph = new WxIcon(WxKind.Sun, 52) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        Grid.SetColumn(glyph, 0);
        header.Children.Add(glyph);

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var temp = new TextBlock
        {
            Text = w.TempText,
            FontSize = 30,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text")
        };
        left.Children.Add(temp);
        left.Children.Add(Ui.Text(w.Condition, 12, Theme.Brush("Lb.Text2"), FontWeights.Medium));
        left.Children.Add(new TextBlock
        {
            Text = w.City,
            FontSize = 10.5,
            Foreground = Theme.Brush("Lb.Text3"),
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(left, 1);
        header.Children.Add(left);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(new TextBlock
        {
            Text = w.HighText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text"),
            HorizontalAlignment = HorizontalAlignment.Right
        });
        right.Children.Add(new TextBlock
        {
            Text = w.LowText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text2"),
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(right, 2);
        header.Children.Add(right);
        root.Children.Add(header);

        root.Children.Add(Line());

        root.Children.Add(Label("Next 24 hours", 7.4));
        var strip = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        int cols = Math.Min(12, Math.Max(1, w.Hours.Count));
        for (int i = 0; i < cols; i++)
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < cols; i++)
        {
            var hour = w.Hours[i];
            var cell = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            cell.Children.Add(new TextBlock
            {
                Text = w.HourLabel(i, hour.Time),
                FontSize = 9.5,
                Foreground = Theme.Brush("Lb.Text2"),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            var icon = new WxIcon(WxUi.KindAt(w, hour), 22)
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 6)
            };
            cell.Children.Add(icon);
            cell.Children.Add(new TextBlock
            {
                Text = w.Deg(hour.TempC),
                FontFamily = Ui.NumFont,
                FontWeight = FontWeights.SemiBold,
                FontSize = 11,
                Foreground = Theme.Brush("Lb.Text"),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            Grid.SetColumn(cell, i);
            strip.Children.Add(cell);
        }
        root.Children.Add(strip);

        root.Children.Add(Line());

        root.Children.Add(Label("7-day forecast", 7.4));
        var list = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        for (int i = 0; i < w.Days.Count && i < 7; i++)
        {
            var day = w.Days[i];
            var row = new Grid { Height = 26 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var name = new TextBlock
            {
                Text = i == 0 ? "Today" : day.Date.ToString("dddd", CultureInfo.InvariantCulture),
                FontSize = 11,
                Foreground = Theme.Brush("Lb.Text"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(name, 0);
            row.Children.Add(name);

            var icon = new WxIcon(WxUi.KindFor(day.Code, false), 17) { VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(icon, 1);
            row.Children.Add(icon);

            var range = new TextBlock
            {
                Text = $"{w.Deg(day.HighC)}   {w.Deg(day.LowC)}",
                FontSize = 11,
                FontFamily = Ui.NumFont,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Brush("Lb.Text2"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(range, 2);
            row.Children.Add(range);

            list.Children.Add(row);
        }
        root.Children.Add(list);
        return root;
    }

    // ------------------------------------------------------------------ details card

    public static FrameworkElement BuildDetails()
    {
        var w = WeatherService.I;
        var root = Panel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var glyph = new WxIcon(WxUi.KindFor(w.Code, !w.CurrentIsDay), 46)
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 14, 0)
        };
        Grid.SetColumn(glyph, 0);
        header.Children.Add(glyph);

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock
        {
            Text = w.TempText,
            FontSize = 28,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text")
        });
        left.Children.Add(Ui.Text(w.Condition + "  ·  " + w.City, 11.5, Theme.Brush("Lb.Text2"), FontWeights.Medium));
        Grid.SetColumn(left, 1);
        header.Children.Add(left);
        root.Children.Add(header);

        root.Children.Add(Line());

        root.Children.Add(Row(WxKind.Wind, "Wind", w.WindText));
        root.Children.Add(Row(WxKind.Droplet, "Rain", w.RainText));
        root.Children.Add(Row(null, "Pressure", w.PressureText));
        root.Children.Add(Row(null, "UV index", w.UvText));
        root.Children.Add(Row(null, "High / low", $"{w.Deg(w.HighC)} / {w.Deg(w.LowC)}"));

        root.Children.Add(Line());
        root.Children.Add(Label("Sunrise  " + WeatherService.ClockText(w.Sunrise) + "     Sunset  " + WeatherService.ClockText(w.Sunset), 10));
        return root;
    }

    private static FrameworkElement Row(WxKind? kind, string label, string value)
    {
        var grid = new Grid { Height = 30 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        if (kind is { } k)
        {
            var icon = new WxIcon(k, k is WxKind.Wind ? 18 : 14)
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            if (k is WxKind.Wind) icon.Height = 13;
            Grid.SetColumn(icon, 0);
            grid.Children.Add(icon);
        }
        else
        {
            var dot = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = new SolidColorBrush(WxPaint.HlOrange),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(4, 0, 0, 0)
            };
            Grid.SetColumn(dot, 0);
            grid.Children.Add(dot);
        }

        var name = new TextBlock
        {
            Text = label,
            FontSize = 11.5,
            Foreground = Theme.Brush("Lb.Text2"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(name, 1);
        grid.Children.Add(name);

        var val = new TextBlock
        {
            Text = value,
            FontSize = 12.5,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(val, 2);
        grid.Children.Add(val);
        return grid;
    }

    // ------------------------------------------------------------------ hourly card

    public static FrameworkElement BuildHourly()
    {
        var w = WeatherService.I;
        var root = Panel();
        root.Children.Add(Label("Hourly forecast  ·  " + w.City, 10));
        root.Children.Add(Line(8, 6));

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < 6; i++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        int count = Math.Min(12, w.Hours.Count);
        for (int i = 0; i < count; i++)
        {
            var hour = w.Hours[i];
            var cell = new Grid { Height = 32, Margin = new Thickness(0, 0, 12, 0) };
            cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cell.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var label = new TextBlock
            {
                Text = w.HourLabel(i, hour.Time),
                FontSize = 11.5,
                Foreground = Theme.Brush("Lb.Text2"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);
            cell.Children.Add(label);

            var icon = new WxIcon(WxUi.KindAt(w, hour), 20) { VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(icon, 1);
            cell.Children.Add(icon);

            var temp = new TextBlock
            {
                Text = w.Deg(hour.TempC),
                FontSize = 12.5,
                FontFamily = Ui.NumFont,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Brush("Lb.Text"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(temp, 3);
            cell.Children.Add(temp);

            Grid.SetColumn(cell, i % 2);
            Grid.SetRow(cell, i / 2);
            grid.Children.Add(cell);
        }
        root.Children.Add(grid);
        return root;
    }

    // ------------------------------------------------------------------ sunrise card

    public static FrameworkElement BuildSunrise()
    {
        var w = WeatherService.I;
        var root = Panel();
        root.Children.Add(Label("Sunrise & sunset  ·  " + w.City, 10));
        root.Children.Add(Line(8, 4));

        var arc = new WxSunArc { Height = 78, Margin = new Thickness(0, 6, 0, 0) };
        arc.Progress = w.DayProgress;
        root.Children.Add(arc);

        var times = new Grid { Height = 30 };
        times.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        times.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        times.Children.Add(new TextBlock
        {
            Text = WeatherService.ClockText(w.Sunrise),
            FontSize = 12.5,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text"),
            VerticalAlignment = VerticalAlignment.Center
        });
        var set = new TextBlock
        {
            Text = WeatherService.ClockText(w.Sunset),
            FontSize = 12.5,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(set, 1);
        times.Children.Add(set);
        root.Children.Add(times);

        root.Children.Add(Line(6, 6));
        var length = w.Sunset - w.Sunrise;
        root.Children.Add(SunRow("Day length", $"{(int)length.TotalHours}h {length.Minutes:00}m"));
        root.Children.Add(SunRow("Daylight passed", $"{w.DayProgress * 100:0}%"));
        root.Children.Add(SunRow("Condition", w.Condition));
        root.Children.Add(SunRow("High / low", $"{w.Deg(w.HighC)} / {w.Deg(w.LowC)}"));
        return root;
    }

    private static FrameworkElement SunRow(string label, string value)
    {
        var grid = new Grid { Height = 30 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11.5,
            Foreground = Theme.Brush("Lb.Text2"),
            VerticalAlignment = VerticalAlignment.Center
        });
        var val = new TextBlock
        {
            Text = value,
            FontSize = 12,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(val, 1);
        grid.Children.Add(val);
        return grid;
    }
}
