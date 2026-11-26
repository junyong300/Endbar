using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------------------
//  Analytics tiles: Search Console, DataFast Chart, Plausible, Dub
// ---------------------------------------------------------------------------

internal sealed class SearchConsoleWidget : WidgetBase
{
    public override string Id => "search-console";
    public override string Category => "analytics";
    public override string DisplayName => "Search Console";
    public override double Aspect => 2.62;
    public override Color? Tint => Color.FromRgb(0x42, 0x85, 0xF4);
    public override bool HasBadge => false;

    private readonly TextBlock _value;
    private readonly TextBlock _delta;

    public SearchConsoleWidget()
    {
        var mark = new Grid();
        mark.Children.Add(WebIcons.SearchConsole(15.4));
        var brand = WebKit.Brand(Brushes.White, mark, 33, 7.8, WebKit.W(0.10), 0.6);

        _value = WebKit.Num("834", WebKit.ValueSize, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;

        var clicks = WebKit.Label("clicks", 7.0);
        var delta = WebKit.Delta("19%", true, 7.6);
        _delta = (TextBlock)((StackPanel)delta).Children[1];
        delta.Margin = new Thickness(5.0, 0, 0, 0.2);

        var second = WebKit.Inline(clicks, delta);
        var text = WebKit.Lines(_value, second);

        Content = WebKit.StatRow(brand, text);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.SearchClicksText;
            _delta.Text = s.SearchClicksDelta + "%";
        }
        catch { }
    }

    public override double CardWidth => 362;
    public override FrameworkElement? CreateCard() => new SearchConsoleCard();
}

internal sealed class DatafastChartWidget : WidgetBase
{
    public override string Id => "datafast-chart";
    public override string Category => "analytics";
    public override string DisplayName => "DataFast Chart";
    public override double Aspect => 3.12;
    public override Color? Tint => Color.FromRgb(0xFF, 0x6A, 0x20);

    private readonly TextBlock _value;
    private readonly Sparkline _spark;

    public DatafastChartWidget()
    {
        var orange = WebKit.HexB("#FF6A20");

        var circle = WebIcons.DataFast(9.4);
        var visitors = WebKit.T("Visitors", 7.7, WebKit.B("Lb.Text"), FontWeights.Bold);
        visitors.Margin = new Thickness(4.4, 0, 0, 0);

        _value = WebKit.Num("4,049", 10.7, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.HorizontalAlignment = HorizontalAlignment.Right;
        _value.TextAlignment = TextAlignment.Right;
        _value.LineHeight = 11.2;
        _value.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        var delta = WebKit.Delta("32%", true, 7.4);
        delta.HorizontalAlignment = HorizontalAlignment.Right;
        delta.Margin = new Thickness(0, 0, 0, 0);
        var valueCol = new StackPanel
        {
            Orientation = Orientation.Vertical,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 3.2, 11.9, 0)
        };
        valueCol.Children.Add(_value);
        valueCol.Children.Add(delta);

        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(11.7, 4.9, 0, 0)
        };
        header.Children.Add(circle);
        header.Children.Add(visitors);

        _spark = new Sparkline
        {
            Values = WebStatsStore.DataFastVisitors,
            Stroke = orange,
            Fill = WebKit.Area(orange, 0.34, 0.02),
            Thickness = 1.28,
            Smooth = true,
            ShowDot = true,
            Height = 19.8,
            Margin = new Thickness(12.0, 0, 12.0, 0.4),
            VerticalAlignment = VerticalAlignment.Bottom,
            IsHitTestVisible = false
        };

        var root = new Grid();
        root.Children.Add(header);
        root.Children.Add(valueCol);
        root.Children.Add(_spark);
        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.DataFastText;
            _spark.Values = WebStatsStore.DataFastVisitors;
        }
        catch { }
    }

    public override double CardWidth => 382;
    public override FrameworkElement? CreateCard() => new DatafastCard();
}

internal sealed class PlausibleWidget : WidgetBase
{
    public override string Id => "plausible";
    public override string Category => "analytics";
    public override string DisplayName => "Plausible";
    public override double Aspect => 3.69;
    public override Color? Tint => Color.FromRgb(0x57, 0x50, 0xEB);

    private readonly TextBlock _value;
    private readonly TextBlock _delta;

    public PlausibleWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#5750EB"), WebIcons.Plausible(19.1), 33, 7.8);

        _value = WebKit.Num("8,214", WebKit.ValueSize, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        var delta = WebKit.Delta("16%", true, 7.0);
        _delta = (TextBlock)((StackPanel)delta).Children[1];
        var first = WebKit.ValueRow(_value, delta, 5.4);
        var second = WebKit.Label("visitors · 7 days", 6.6);
        var text = WebKit.Lines(first, second);

        var spark = WebKit.Spark(WebStatsStore.PlausibleVisitors, WebKit.B("Lb.Green"));
        Content = WebKit.StatRow(tile, text, spark);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.PlausibleText;
            _delta.Text = s.PlausibleDelta + "%";
        }
        catch { }
    }

    public override double CardWidth => 360;
    public override FrameworkElement? CreateCard() => new PlausibleCard();
}

internal sealed class DubWidget : WidgetBase
{
    public override string Id => "dub";
    public override string Category => "analytics";
    public override string DisplayName => "Dub";
    public override double Aspect => 3.69;

    private readonly TextBlock _value;
    private readonly TextBlock _delta;

    public DubWidget()
    {
        var tile = WebKit.Brand(WebKit.HexB("#0A0A0A"), WebIcons.Dub(19.1), 33, 7.8);

        _value = WebKit.Num("3,906", WebKit.ValueSize, WebKit.B("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        var delta = WebKit.Delta("9%", true, 7.0);
        _delta = (TextBlock)((StackPanel)delta).Children[1];
        var first = WebKit.ValueRow(_value, delta, 5.4);
        var second = WebKit.Label("clicks · 7 days", 6.6);
        var text = WebKit.Lines(first, second);

        var spark = WebKit.Spark(WebStatsStore.DubClicks, WebKit.B("Lb.Green"));
        Content = WebKit.StatRow(tile, text, spark);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var s = WebStatsStore.I;
            _value.Text = s.DubText;
            _delta.Text = s.DubDelta + "%";
        }
        catch { }
    }

    public override double CardWidth => 360;
    public override FrameworkElement? CreateCard() => new DubCard();
}

// ---------------------------------------------------------------------------
//  Analytics cards
// ---------------------------------------------------------------------------

internal sealed class SearchConsoleCard : Border
{
    public SearchConsoleCard()
    {
        var s = WebStatsStore.I;
        var col = new StackPanel();

        col.Children.Add(WebKit.Header("Search Console", WebKit.Pill("Last 7 days")));
        col.Children.Add(WebKit.Line(12, 12));

        var big = WebKit.Num(s.SearchClicksText, 26, WebKit.B("Lb.Text"));
        big.FontFamily = Ui.NumFont;
        var stats = new Grid();
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(big);
        var sub = WebKit.Inline(WebKit.T("Clicks", 10.5, WebKit.B("Lb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta(s.SearchClicksDelta + "%", true, 10.5), 7));
        left.Children.Add(sub);
        Grid.SetColumn(left, 0);
        stats.Children.Add(left);

        var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var impr = WebKit.Inline(
            WebKit.Num(s.SearchImpressionsText, 15, WebKit.B("Lb.Text")),
            WebKit.Gap(WebKit.Label("impressions", 10.5), 6));
        impr.HorizontalAlignment = HorizontalAlignment.Right;
        var ctr = WebKit.Inline(
            WebKit.Num(s.SearchCtr.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%", 11.5, WebKit.B("Lb.Text2")),
            WebKit.Gap(WebKit.Label("CTR", 10.5), 5));
        ctr.HorizontalAlignment = HorizontalAlignment.Right;
        ctr.Margin = new Thickness(0, 2, 0, 0);
        right.Children.Add(impr);
        right.Children.Add(ctr);
        Grid.SetColumn(right, 1);
        stats.Children.Add(right);
        col.Children.Add(stats);

        var chart = WebKit.Chart(WebStatsStore.SearchClicks, Color.FromRgb(0x42, 0x85, 0xF4), 86,
            WebStatsStore.SearchImpressions, Color.FromArgb(0x66, 0xA1, 0xA1, 0xA8),
            true, WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        var legend = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        legend.Children.Add(LegendDot(Color.FromRgb(0x42, 0x85, 0xF4), "Clicks"));
        var imp = LegendDot(Color.FromArgb(0x66, 0xA1, 0xA1, 0xA8), "Impressions");
        imp.Margin = new Thickness(14, 0, 0, 0);
        legend.Children.Add(imp);
        col.Children.Add(legend);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Top queries"));
        foreach (var q in s.TopQueries)
        {
            var row = new Grid { Height = 25 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            var name = WebKit.T(q.Query, 11.5, WebKit.B("Lb.Text"), FontWeights.Medium);
            var clicks = WebKit.T(WebStatsStore.Comma(q.Clicks), 11.5, WebKit.B("Lb.Text"), FontWeights.Medium, TextAlignment.Right);
            var pos = WebKit.T(q.Position.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " pos", 10, WebKit.B("Lb.Text3"), null, TextAlignment.Right);
            Grid.SetColumn(name, 0);
            Grid.SetColumn(clicks, 1);
            Grid.SetColumn(pos, 2);
            row.Children.Add(name);
            row.Children.Add(clicks);
            row.Children.Add(pos);
            col.Children.Add(row);
        }

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Top pages"));
        foreach (var p in s.TopPages)
        {
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x42, 0x85, 0xF4), "g", 18, 0.42),
                p.Page, "", WebStatsStore.Comma(p.Value), (p.Share * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%",
                30));
        }

        Child = col;
        Width = 362;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }

    private static FrameworkElement LegendDot(Color c, string label)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new System.Windows.Shapes.Ellipse
        {
            Width = 6,
            Height = 6,
            Fill = new SolidColorBrush(c),
            Margin = new Thickness(0, 0, 5, 0)
        });
        sp.Children.Add(WebKit.Label(label, 10));
        return sp;
    }
}

internal sealed class DatafastCard : Border
{
    public DatafastCard()
    {
        var s = WebStatsStore.I;
        var orange = WebKit.HexB("#FF6A20");
        var col = new StackPanel();

        col.Children.Add(WebKit.Header("DataFast", WebKit.Pill("14 days")));
        col.Children.Add(WebKit.Line(12, 12));

        var big = WebKit.Num(s.DataFastText, 26, WebKit.B("Lb.Text"));
        big.FontFamily = Ui.NumFont;
        var stats = new Grid();
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(big);
        var sub = WebKit.Inline(WebKit.T("Visitors", 10.5, WebKit.B("Lb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta(s.DataFastDelta + "%", true, 10.5), 7));
        left.Children.Add(sub);
        Grid.SetColumn(left, 0);
        stats.Children.Add(left);

        var bounce = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        bounce.Children.Add(WebKit.Num("38.2%", 15, WebKit.B("Lb.Text")));
        var bl = WebKit.Label("bounce rate", 10.5);
        bl.HorizontalAlignment = HorizontalAlignment.Right;
        bounce.Children.Add(bl);
        Grid.SetColumn(bounce, 1);
        stats.Children.Add(bounce);
        col.Children.Add(stats);

        var chart = WebKit.Chart(WebStatsStore.DataFastVisitors, Color.FromRgb(0xFF, 0x6A, 0x20), 88, null, null, true,
            WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Top pages"));
        foreach (var p in s.DataFastPages)
        {
            var row = new Grid { Height = 30 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(WebKit.T(p.Page, 11.5, WebKit.B("Lb.Text"), FontWeights.Medium));
            var bar = new Border
            {
                Height = 2.6,
                CornerRadius = new CornerRadius(2),
                Background = WebKit.W(0.10),
                Margin = new Thickness(0, 4, 10, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var fill = new Border
            {
                Height = 2.6,
                CornerRadius = new CornerRadius(2),
                Background = orange,
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = Math.Max(2, 122 * p.Share / 0.4)
            };
            var barHost = new Grid { Height = 2.6, VerticalAlignment = VerticalAlignment.Center };
            barHost.Children.Add(bar);
            barHost.Children.Add(fill);
            stack.Children.Add(barHost);
            Grid.SetColumn(stack, 0);
            var val = WebKit.T(WebStatsStore.Comma(p.Value), 11.5, WebKit.B("Lb.Text"), FontWeights.Medium, TextAlignment.Right);
            Grid.SetColumn(val, 2);
            var share = WebKit.T((p.Share * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%", 10, WebKit.B("Lb.Text3"), null, TextAlignment.Right);
            Grid.SetColumn(share, 3);
            row.Children.Add(stack);
            row.Children.Add(val);
            row.Children.Add(share);
            col.Children.Add(row);
        }

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Sources"));
        foreach (var src in new (string Name, string Value, double Share)[]
                 {
                     ("Direct", "1,842", 0.455), ("Google", "1,318", 0.326), ("X / Twitter", "604", 0.149), ("GitHub", "285", 0.070)
                 })
        {
            var row = new Grid { Height = 22 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(WebKit.T(src.Name, 11, WebKit.B("Lb.Text2"), FontWeights.Medium));
            Grid.SetColumn(row.Children[0], 0);
            var v = WebKit.T(src.Value, 11, WebKit.B("Lb.Text"), FontWeights.Medium, TextAlignment.Right);
            Grid.SetColumn(v, 1);
            row.Children.Add(v);
            col.Children.Add(row);
        }

        Child = col;
        Width = 382;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

internal sealed class PlausibleCard : Border
{
    public PlausibleCard()
    {
        var s = WebStatsStore.I;
        var purple = WebKit.HexB("#5750EB");
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("Plausible", WebKit.Pill("Last 7 days")));
        col.Children.Add(WebKit.Line(12, 12));

        var big = WebKit.Num(s.PlausibleText, 26, WebKit.B("Lb.Text"));
        big.FontFamily = Ui.NumFont;
        col.Children.Add(big);
        col.Children.Add(WebKit.Inline(WebKit.T("Visitors", 10.5, WebKit.B("Lb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta(s.PlausibleDelta + "%", true, 10.5), 7)));

        var chart = WebKit.Chart(WebStatsStore.PlausibleVisitors, Color.FromRgb(0x57, 0x50, 0xEB), 86, null, null, true,
            WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Top sources"));
        foreach (var src in new (string Name, string Value, string Pct)[]
                 {
                     ("Direct / None", "3,112", "37.9%"), ("Google", "2,846", "34.6%"),
                     ("X / Twitter", "1,204", "14.7%"), ("GitHub", "612", "7.4%"), ("Product Hunt", "440", "5.4%")
                 })
        {
            var row = new Grid { Height = 24 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            row.Children.Add(WebKit.T(src.Name, 11.5, WebKit.B("Lb.Text"), FontWeights.Medium));
            Grid.SetColumn(row.Children[0], 0);
            var v = WebKit.T(src.Value, 11.5, WebKit.B("Lb.Text"), FontWeights.Medium, TextAlignment.Right);
            Grid.SetColumn(v, 1);
            row.Children.Add(v);
            col.Children.Add(row);
        }

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Top pages"));
        foreach (var p in s.TopPages)
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x57, 0x50, 0xEB), "p", 18, 0.44),
                p.Page, "", WebStatsStore.Comma((int)(p.Value * 1.9)), null, 24));

        Child = col;
        Width = 360;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

internal sealed class DubCard : Border
{
    public DubCard()
    {
        var s = WebStatsStore.I;
        var col = new StackPanel();
        col.Children.Add(WebKit.Header("Dub", WebKit.Pill("Last 7 days")));
        col.Children.Add(WebKit.Line(12, 12));

        var big = WebKit.Num(s.DubText, 26, WebKit.B("Lb.Text"));
        big.FontFamily = Ui.NumFont;
        col.Children.Add(big);
        col.Children.Add(WebKit.Inline(WebKit.T("Clicks", 10.5, WebKit.B("Lb.Text2"), FontWeights.Medium),
            WebKit.DeltaGap(WebKit.Delta(s.DubDelta + "%", true, 10.5), 7)));

        var chart = WebKit.Chart(WebStatsStore.DubClicks, Color.FromRgb(0x30, 0xD1, 0x58), 84, null, null, true,
            WebStatsStore.MonthLabel(13), WebStatsStore.MonthLabel(7), WebStatsStore.MonthLabel(0));
        chart.Margin = new Thickness(0, 12, 0, 0);
        col.Children.Add(chart);

        col.Children.Add(WebKit.Line(12, 10));
        col.Children.Add(WebKit.SectionLabel("Top links"));
        foreach (var l in new (string Link, string Clicks, string Ctr)[]
                 {
                     ("endbar.xyz", "1,284", "42%"), ("endbar.xyz/widgets", "842", "28%"),
                     ("endbar.xyz/docs", "516", "17%"), ("endbar.xyz/pricing", "402", "13%")
                 })
        {
            col.Children.Add(WebKit.Row3(WebKit.IconSquare(Color.FromRgb(0x11, 0x11, 0x11), "d", 18, 0.5),
                l.Link, "", l.Clicks, l.Ctr, 26));
        }

        Child = col;
        Width = 360;
        Padding = new Thickness(14);
        UseLayoutRounding = true;
    }
}

public static partial class WidgetCatalog
{
    static partial void RegisterAnalytics(WidgetRegistry r)
    {
        r.Register(() => new SearchConsoleWidget());
        r.Register(() => new DatafastChartWidget());
        r.Register(() => new PlausibleWidget());
        r.Register(() => new DubWidget());
    }
}

