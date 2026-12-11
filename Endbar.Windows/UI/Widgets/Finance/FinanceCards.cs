using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Cards opened by the finance tiles.</summary>
public static class FinanceCards
{
    public const double Width = 340;

    private static FrameworkElement Header(string brand, string title, string pill, double badgeSize = 26)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var badge = FinanceBrands.Badge(brand, badgeSize);
        badge.Margin = new Thickness(0, 0, 10, 0);
        Grid.SetColumn(badge, 0);
        grid.Children.Add(badge);

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var name = AiCardUi.Value(title, 14.5);
        name.Margin = new Thickness(0, 0, 8, 0);
        row.Children.Add(name);
        if (!string.IsNullOrEmpty(pill))
        {
            row.Children.Add(AiCardUi.Pill(pill));
        }
        Grid.SetColumn(row, 1);
        grid.Children.Add(row);

        var close = AiCardUi.CloseButton();
        Grid.SetColumn(close, 2);
        grid.Children.Add(close);
        return grid;
    }

    private static FrameworkElement StatCell(string label, string value)
    {
        var col = new StackPanel();
        var l = AiCardUi.Label(label, 10, Theme.Brush("Eb.Text3"), FontWeights.SemiBold);
        l.Margin = new Thickness(0, 0, 0, 3);
        col.Children.Add(l);
        col.Children.Add(AiCardUi.Value(value, 13));
        return col;
    }

    private static FrameworkElement StatsRow(params (string Label, string Value)[] cells)
    {
        var grid = new Grid();
        for (int i = 0; i < cells.Length; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < cells.Length; i++)
        {
            var cell = StatCell(cells[i].Label, cells[i].Value);
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
        return grid;
    }

    private static System.Windows.Controls.TextBox Field(string text)
    {
        return new System.Windows.Controls.TextBox
        {
            Text = text,
            Background = Theme.Brush("Eb.Card"),
            Foreground = Theme.Brush("Eb.Text"),
            BorderBrush = Theme.Brush("Eb.Line"),
            BorderThickness = new Thickness(0.8),
            CaretBrush = Theme.Brush("Eb.Text"),
            Padding = new Thickness(8, 5, 8, 5),
            FontFamily = AiCardUi.TextFont,
            FontSize = 12,
            VerticalContentAlignment = VerticalAlignment.Center,
            SelectionBrush = Theme.Brush("Eb.Accent")
        };
    }

    private static FrameworkElement SectionLabel(string text)
    {
        var label = AiCardUi.Label(text, 10, Theme.Brush("Eb.Text3"), FontWeights.SemiBold);
        return label;
    }

    /// <summary>Total revenue card: monthly goal editor plus the per store breakdown.</summary>
    public static FrameworkElement TotalRevenue()
    {
        var store = RevenueStore.I;
        var root = AiCardUi.Root(Width);
        root.Children.Add(Header("total-revenue", "Total revenue", store.MonthLabel));
        root.Children.Add(AiCardUi.Divider());

        var headline = new Grid();
        headline.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headline.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var big = AiCardUi.Value(Fmt.Money(Math.Round(store.MonthRevenue)), 26);
        big.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(big, 0);
        headline.Children.Add(big);
        var goalText = AiCardUi.Label($"of {Fmt.Money(store.Goal)} goal", 11.5, Theme.Brush("Eb.Text2"));
        goalText.VerticalAlignment = VerticalAlignment.Bottom;
        goalText.Margin = new Thickness(0, 0, 0, 5);
        Grid.SetColumn(goalText, 1);
        headline.Children.Add(goalText);
        root.Children.Add(headline);

        var meter = new AiMeter(6) { Margin = new Thickness(0, 12, 0, 6) };
        meter.Value = store.GoalPercent;
        root.Children.Add(meter);

        var pctRow = new Grid();
        pctRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        pctRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var pct = AiCardUi.Label(store.GoalPercent.ToString("0") + "% of goal", 10.5, Theme.Brush("Eb.Green"), FontWeights.SemiBold);
        Grid.SetColumn(pct, 0);
        pctRow.Children.Add(pct);
        var left = AiCardUi.Label(Fmt.Money(Math.Round(store.Remaining)) + " to go", 10.5, Theme.Brush("Eb.Text3"));
        left.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(left, 1);
        pctRow.Children.Add(left);
        root.Children.Add(pctRow);

        root.Children.Add(AiCardUi.Divider());

        root.Children.Add(SectionLabel("Monthly goal"));
        var goalRow = new Grid { Margin = new Thickness(0, 7, 0, 0) };
        goalRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        goalRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var goalField = Field(store.Goal.ToString("0", CultureInfo.InvariantCulture));
        Grid.SetColumn(goalField, 0);
        goalRow.Children.Add(goalField);

        var hint = AiCardUi.Label("", 10, Theme.Brush("Eb.Text3"));
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.Margin = new Thickness(0, 7, 0, 0);

        var save = AiCardUi.Button("Save", () =>
        {
            if (double.TryParse(goalField.Text.Replace("$", "").Replace(",", "").Trim(),
                    NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value > 0)
            {
                store.Goal = Math.Round(value);
                big.Text = Fmt.Money(Math.Round(store.MonthRevenue));
                goalText.Text = $"of {Fmt.Money(store.Goal)} goal";
                meter.Value = store.GoalPercent;
                pct.Text = store.GoalPercent.ToString("0") + "% of goal";
                left.Text = Fmt.Money(Math.Round(store.Remaining)) + " to go";
                hint.Text = "Goal updated";
            }
            else
            {
                hint.Text = "Enter a goal above 0";
            }
        }, primary: true);
        save.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(save, 1);
        goalRow.Children.Add(save);
        root.Children.Add(goalRow);
        root.Children.Add(hint);

        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(SectionLabel("By store · " + store.MonthLabel));

        foreach (var brand in store.BySize)
        {
            var row = new Grid { Margin = new Thickness(0, 9, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var badge = FinanceBrands.Badge(brand.Key, 17);
            badge.Margin = new Thickness(0, 0, 9, 0);
            Grid.SetColumn(badge, 0);
            row.Children.Add(badge);

            var name = AiCardUi.Label(brand.Name, 12, Theme.Brush("Eb.Text"), FontWeights.Medium);
            name.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(name, 1);
            row.Children.Add(name);

            var amount = AiCardUi.Value(Fmt.Money(Math.Round(brand.Month)), 12);
            amount.TextAlignment = TextAlignment.Right;
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            amount.VerticalAlignment = VerticalAlignment.Center;
            amount.MinWidth = 58;
            Grid.SetColumn(amount, 2);
            row.Children.Add(amount);
            root.Children.Add(row);

            var share = new AiMeter(2.2) { Margin = new Thickness(26, 5, 0, 0) };
            share.Value = store.MonthRevenue <= 0 ? 0 : brand.Month / store.MonthRevenue * 100;
            root.Children.Add(share);
        }

        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.Footer(
            AiCardUi.Label("Read from your payment providers.", 10.5, Theme.Brush("Eb.Text3")),
            null));
        return root;
    }

    /// <summary>Shared card for every payment provider: totals, chart and the connect key UI.</summary>
    public static FrameworkElement Brand(string key)
    {
        var brand = RevenueStore.I.Find(key);
        string name = brand?.Name ?? key;
        var root = AiCardUi.Root(Width);
        root.Children.Add(Header(key, name, "Connected"));
        root.Children.Add(AiCardUi.Divider());

        double net30 = brand?.Net30 ?? 0;
        root.Children.Add(StatsRow(
            ("Today", Fmt.Money(Math.Round(brand?.Today ?? 0))),
            ("7 days", Fmt.Money(Math.Round(brand?.Week ?? 0))),
            ("30 days", Fmt.Money(Math.Round(net30)))));

        var chartHead = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        chartHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        chartHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var chartLabel = SectionLabel("Last 14 days");
        Grid.SetColumn(chartLabel, 0);
        chartHead.Children.Add(chartLabel);
        var delta = AiCardUi.Label(
            ((brand?.Delta ?? 0) < 0 ? "▼ " : "▲ ") + Math.Abs(brand?.Delta ?? 0).ToString("0") + "%",
            10.5, (brand?.Delta ?? 0) < 0 ? Theme.Brush("Eb.Red") : Theme.Brush("Eb.Green"), FontWeights.SemiBold);
        delta.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(delta, 1);
        chartHead.Children.Add(delta);
        root.Children.Add(chartHead);

        var green = Theme.ColorOf("Eb.Green");
        var chart = new RevenueSpark
        {
            Values = brand?.Series,
            Stroke = Theme.Brush("Eb.Green"),
            Fill = Ui.Grad(FinanceBrands.Alpha(green, 0.22), FinanceBrands.Alpha(green, 0.01)),
            Thickness = 1.8,
            Amplitude = 0.55,
            Height = 96,
            Margin = new Thickness(0, 8, 0, 0)
        };
        root.Children.Add(chart);

        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(SectionLabel("Connection"));
        var keyHint = AiCardUi.Label("Paste a read-only API key to sync this account.", 10, Theme.Brush("Eb.Text3"));
        keyHint.Margin = new Thickness(0, 5, 0, 7);
        root.Children.Add(keyHint);

        var keyRow = new Grid();
        keyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        keyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var keyField = Field("");
        keyField.FontFamily = new FontFamily("Consolas, Segoe UI");
        keyField.FontSize = 11.5;
        keyField.Text = "sk_live_••••••••••••••••";
        Grid.SetColumn(keyField, 0);
        keyRow.Children.Add(keyField);

        var status = AiCardUi.Label("Demo key - nothing is sent anywhere.", 10, Theme.Brush("Eb.Text3"));
        status.Margin = new Thickness(0, 8, 0, 0);

        var save = AiCardUi.Button("Save key", () =>
        {
            status.Text = "Key stored locally · refreshed just now";
            status.Foreground = Theme.Brush("Eb.Green");
        }, primary: true);
        save.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(save, 1);
        keyRow.Children.Add(save);
        root.Children.Add(keyRow);
        root.Children.Add(status);

        root.Children.Add(AiCardUi.Divider());
        root.Children.Add(AiCardUi.Footer(
            AiCardUi.Label("Updated just now", 10.5, Theme.Brush("Eb.Text3")),
            () =>
            {
                status.Text = "Refreshed just now · " + DateTime.Now.ToString("HH:mm");
                status.Foreground = Theme.Brush("Eb.Green");
            }));
        return root;
    }
}
