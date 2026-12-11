using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>App-sized panels opened by clicking the stocks / crypto tiles.</summary>
public static class MarketCards
{
    private static StackPanel Panel() => new() { Margin = new Thickness(14) };

    private static Rectangle Line(double top = 10, double bottom = 10) => new()
    {
        Height = 1,
        Fill = Theme.Brush("Eb.Line"),
        Margin = new Thickness(0, top, 0, bottom)
    };

    private static MarketChart Chart(MarketQuote q, double height = 74) => new()
    {
        Height = height,
        Margin = new Thickness(0, 8, 0, 4),
        LineBrush = WxUi.Change(q.ChangePct),
        LineThickness = 2.4
    };

    public static FrameworkElement BuildStock(string symbol)
    {
        var store = MarketStore.I;
        var q = store.Get(symbol);
        var root = Panel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel();
        left.Children.Add(new TextBlock
        {
            Text = q.Symbol,
            FontSize = 16,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Eb.Text")
        });
        left.Children.Add(new TextBlock
        {
            Text = q.Name,
            FontSize = 11,
            Foreground = Theme.Brush("Eb.Text2"),
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(left, 0);
        header.Children.Add(left);

        var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(new TextBlock
        {
            Text = q.PriceText,
            FontSize = 20,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Eb.Text"),
            HorizontalAlignment = HorizontalAlignment.Right
        });
        right.Children.Add(new TextBlock
        {
            Text = q.ChangeText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = WxUi.Change(q.ChangePct),
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(right, 1);
        header.Children.Add(right);
        root.Children.Add(header);

        var chart = Chart(q);
        chart.SetValues(q.Series);
        root.Children.Add(chart);

        root.Children.Add(Line(6, 6));

        double min = q.Series.Count > 0 ? q.Series.Min() : q.Price;
        double max = q.Series.Count > 0 ? q.Series.Max() : q.Price;
        root.Children.Add(Stat("Open", q.Open.ToString("#,##0.00", CultureInfo.InvariantCulture)));
        root.Children.Add(Stat("Intraday high", max.ToString("#,##0.00", CultureInfo.InvariantCulture)));
        root.Children.Add(Stat("Intraday low", min.ToString("#,##0.00", CultureInfo.InvariantCulture)));
        root.Children.Add(Stat("Day change", q.ChangeText, WxUi.Change(q.ChangePct)));
        return root;
    }

    public static FrameworkElement BuildCrypto()
    {
        var store = MarketStore.I;
        var q = store.FeaturedCrypto;
        var root = Panel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var badge = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromRgb(0xF8, 0x93, 0x1A)),
            Margin = new Thickness(0, 0, 10, 0),
            Child = new TextBlock
            {
                Text = "₿",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Grid.SetColumn(badge, 0);
        header.Children.Add(badge);

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock
        {
            Text = q.Label,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Eb.Text")
        });
        left.Children.Add(new TextBlock
        {
            Text = q.PriceText,
            FontSize = 22,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Eb.Text"),
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(left, 1);
        header.Children.Add(left);
        root.Children.Add(header);

        var change = new TextBlock
        {
            Text = q.ChangeText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = WxUi.Change(q.ChangePct),
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 6, 0, 0)
        };
        root.Children.Add(change);

        var chart = Chart(q, 86);
        chart.SetValues(q.Series);
        root.Children.Add(chart);

        root.Children.Add(Line(6, 6));
        double min = q.Series.Count > 0 ? q.Series.Min() : q.Price;
        double max = q.Series.Count > 0 ? q.Series.Max() : q.Price;
        root.Children.Add(Stat("24h high", max.ToString("#,##0.00", CultureInfo.InvariantCulture)));
        root.Children.Add(Stat("24h low", min.ToString("#,##0.00", CultureInfo.InvariantCulture)));
        root.Children.Add(Stat("24h change", q.ChangeText, WxUi.Change(q.ChangePct)));
        root.Children.Add(Stat("Pair", q.Label));
        return root;
    }

    public static FrameworkElement BuildWatchlist()
    {
        var store = MarketStore.I;
        var root = Panel();
        root.Children.Add(new TextBlock
        {
            Text = "Watchlist",
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Eb.Text2")
        });
        root.Children.Add(Line(8, 4));

        foreach (var q in store.All)
        {
            var row = new Grid { Height = 34, Margin = new Thickness(0, 0, 0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = q.Symbol,
                FontSize = 12,
                FontFamily = Ui.NumFont,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Brush("Eb.Text")
            });
            left.Children.Add(new TextBlock
            {
                Text = q.Name,
                FontSize = 10,
                Foreground = Theme.Brush("Eb.Text3")
            });
            Grid.SetColumn(left, 0);
            row.Children.Add(left);

            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            right.Children.Add(new TextBlock
            {
                Text = q.PriceText,
                FontSize = 12.5,
                FontFamily = Ui.NumFont,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Brush("Eb.Text"),
                HorizontalAlignment = HorizontalAlignment.Right
            });
            right.Children.Add(new TextBlock
            {
                Text = q.ChangeText,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = WxUi.Change(q.ChangePct),
                HorizontalAlignment = HorizontalAlignment.Right
            });
            Grid.SetColumn(right, 1);
            row.Children.Add(right);

            root.Children.Add(row);
        }
        return root;
    }

    private static FrameworkElement Stat(string label, string value, Brush? valueBrush = null)
    {
        var grid = new Grid { Height = 28 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = Theme.Brush("Eb.Text2"),
            VerticalAlignment = VerticalAlignment.Center
        });
        var val = new TextBlock
        {
            Text = value,
            FontSize = 11.5,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = valueBrush ?? Theme.Brush("Eb.Text"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(val, 1);
        grid.Children.Add(val);
        return grid;
    }
}
