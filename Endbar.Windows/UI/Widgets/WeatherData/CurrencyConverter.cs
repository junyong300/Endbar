using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI;

namespace Endbar.UI.Widgets;

/// <summary>
/// Shared currency-converter helper (rates are seeded sample values, refreshed by whoever
/// owns the currency tile). The productivity family registers the "currency" widget itself;
/// this class only supplies the maths and a ready-made card so that work is not duplicated.
/// </summary>
public static class CurrencyConverter
{
    /// <summary>Value of one unit of the currency in USD.</summary>
    public static readonly (string Code, string Name, string Symbol, double Usd)[] Currencies =
    {
        ("USD", "US Dollar", "$", 1.0),
        ("EUR", "Euro", "€", 1.0850),
        ("GBP", "British Pound", "£", 1.2720),
        ("JPY", "Japanese Yen", "¥", 0.0064),
        ("CHF", "Swiss Franc", "Fr", 1.1290),
        ("CAD", "Canadian Dollar", "C$", 0.7360),
        ("AUD", "Australian Dollar", "A$", 0.6570),
        ("CNY", "Chinese Yuan", "¥", 0.1380),
        ("INR", "Indian Rupee", "₹", 0.0119),
        ("BRL", "Brazilian Real", "R$", 0.1730),
        ("KRW", "South Korean Won", "₩", 0.00072)
    };

    public static (string Code, string Name, string Symbol, double Usd) Find(string code)
    {
        foreach (var c in Currencies)
            if (string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase)) return c;
        return Currencies[0];
    }

    public static double Convert(double amount, string from, string to) =>
        amount * Find(from).Usd / Find(to).Usd;

    /// <summary>"1,250.00" with the unit tick, e.g. "$1,250.00" / "1 250,00 €".</summary>
    public static string Format(double amount, string code, bool symbolFirst = true)
    {
        var c = Find(code);
        int decimals = code is "JPY" or "KRW" ? 0 : 2;
        string number = amount.ToString("#,##0." + new string('0', decimals), CultureInfo.InvariantCulture);
        return symbolFirst ? c.Symbol + number : number + " " + c.Symbol;
    }

    /// <summary>Rate line for a card: "1 USD = 0.92 EUR".</summary>
    public static string RateLine(string from, string to) =>
        $"1 {from} = {Convert(1, from, to).ToString(from is "JPY" or "KRW" ? "0.0000" : "0.0000", CultureInfo.InvariantCulture)} {to}";

    /// <summary>
    /// A complete converter card (two amount rows + rate line) styled like the other widget
    /// cards: no background, 14 px padding, the host paints the panel. Reuse freely.
    /// </summary>
    public static FrameworkElement BuildCard(string from = "USD", string to = "EUR", double amount = 100)
    {
        var root = new StackPanel { Margin = new Thickness(14) };
        root.Children.Add(new TextBlock
        {
            Text = "Currency",
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Brush("Lb.Text2")
        });

        root.Children.Add(new Rectangle
        {
            Height = 1,
            Fill = Theme.Brush("Lb.Line"),
            Margin = new Thickness(0, 10, 0, 10)
        });

        root.Children.Add(AmountRow(from, amount, true));
        root.Children.Add(AmountRow(to, Convert(amount, from, to), false));

        root.Children.Add(new TextBlock
        {
            Text = RateLine(from, to),
            FontSize = 10.5,
            Foreground = Theme.Brush("Lb.Text3"),
            Margin = new Thickness(0, 10, 0, 0)
        });
        return root;
    }

    private static FrameworkElement AmountRow(string code, double amount, bool primary)
    {
        var c = Find(code);
        var grid = new Grid { Height = 46 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tag = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = Theme.Brush("Lb.Track"),
            Padding = new Thickness(9, 5, 9, 5),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = code,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Brush("Lb.Text")
            }
        };
        Grid.SetColumn(tag, 0);
        grid.Children.Add(tag);

        var value = new TextBlock
        {
            Text = Format(amount, code),
            FontSize = primary ? 20 : 17,
            FontFamily = Ui.NumFont,
            FontWeight = FontWeights.SemiBold,
            Foreground = primary ? Theme.Brush("Lb.Text") : Theme.Brush("Lb.Text2"),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        Grid.SetColumn(value, 2);
        grid.Children.Add(value);

        var line = new Rectangle
        {
            Height = 1,
            Fill = Theme.Brush("Lb.Line"),
            VerticalAlignment = VerticalAlignment.Bottom
        };
        Grid.SetColumn(line, 1);
        grid.Children.Add(line);
        return grid;
    }
}
