using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Endbar.Core;
using Endbar.UI.Controls;

namespace Endbar.UI.Widgets;

/// <summary>Total revenue: goal ring on the left, month to date on the right.</summary>
public sealed class TotalRevenueTile : WidgetBase
{
    private readonly Ring _ring;
    private readonly TextBlock _ringValue;
    private readonly TextBlock _value;
    private readonly TextBlock _sub;

    public override double Radius => 8.5;
    public override string Id => "total-revenue";
    public override string Category => "finance";
    public override string DisplayName => "Total Revenue";
    public override double Aspect => 2.65;
    public override double CardWidth => FinanceCards.Width;
    public override FrameworkElement? CreateCard() => FinanceCards.TotalRevenue();

    public TotalRevenueTile()
    {
        var grid = new Grid { Margin = new Thickness(6.5, 0, 6, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var ringBox = new Grid { Width = 30, Height = 30, VerticalAlignment = VerticalAlignment.Center };
        _ring = new Ring
        {
            Value = 57,
            Thickness = 2.8,
            RingBrush = Theme.Brush("Lb.Green"),
            TrackBrush = Theme.Brush("Lb.Track")
        };
        ringBox.Children.Add(_ring);
        _ringValue = Ui.Num("57%", 9.6, Theme.Brush("Lb.Text"));
        _ringValue.FontFamily = Ui.NumFont;
        _ringValue.HorizontalAlignment = HorizontalAlignment.Center;
        _ringValue.VerticalAlignment = VerticalAlignment.Center;
        _ringValue.TextAlignment = TextAlignment.Center;
        ringBox.Children.Add(_ringValue);
        // small white tick on the ring, like the reference render
        var tick = new System.Windows.Shapes.Rectangle
        {
            Width = 4.6,
            Height = 1.5,
            RadiusX = 0.75,
            RadiusY = 0.75,
            Fill = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(2.6, 23.2, 0, 0),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(40)
        };
        ringBox.Children.Add(tick);
        ringBox.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(ringBox, 0);
        grid.Children.Add(ringBox);

        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 3) };
        _value = Ui.Num("$8,551", 13.0, Theme.Brush("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.LineHeight = 17;
        _value.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _sub = Ui.Text("", 6.8, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        _sub.FontFamily = Ui.TxtFont;
        _sub.LineHeight = 9;
        _sub.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        _sub.Margin = new Thickness(0, 1, 0, 0);
        col.Children.Add(_value);
        col.Children.Add(_sub);
        Grid.SetColumn(col, 1);
        grid.Children.Add(col);

        Content = grid;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var revenue = RevenueStore.I;
            double pct = Math.Round(revenue.GoalPercent);
            _ring.Value = pct;
            _ringValue.Text = pct.ToString("0") + "%";
            _value.Text = Fmt.Money(Math.Round(revenue.MonthRevenue));
            _sub.Text = $"of {Fmt.Money(revenue.Goal)} · {revenue.MonthLabel} {revenue.MonthProgress:0}%";
        }
        catch { }
    }
}

/// <summary>Plain provider tile: big net revenue for the last 30 days plus the brand badge.</summary>
public class BrandRevenueTile : WidgetBase
{
    private readonly TextBlock _value;
    private readonly string _key;

    public override string Category => "finance";
    public override double Radius => 8.5;
    public override string Id { get; }
    public override string DisplayName { get; }
    public override double Aspect { get; }
    public override double CardWidth => FinanceCards.Width;
    public override FrameworkElement? CreateCard() => FinanceCards.Brand(_key);

    protected BrandRevenueTile(string id, string name, double aspect, string brandKey)
    {
        Id = id;
        DisplayName = name;
        Aspect = aspect;
        _key = brandKey;

        var root = new Grid();
        var col = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(7, 0, 0, 5)
        };
        _value = Ui.Num("$0", 15.4, Theme.Brush("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.LineHeight = 17;
        _value.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        var sub = Ui.Text("net revenue - 30 days", 6.6, Theme.Brush("Lb.Text2"), FontWeights.Medium);
        sub.FontFamily = Ui.TxtFont;
        sub.LineHeight = 9.5;
        sub.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        sub.Margin = new Thickness(0, 1, 0, 0);
        col.Children.Add(_value);
        col.Children.Add(sub);
        root.Children.Add(col);

        var badge = FinanceBrands.Badge(brandKey, 15);
        badge.HorizontalAlignment = HorizontalAlignment.Right;
        badge.VerticalAlignment = VerticalAlignment.Top;
        badge.Margin = new Thickness(0, 6.4, 6.5, 0);
        root.Children.Add(badge);

        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var brand = RevenueStore.I.Find(_key);
            if (brand != null) _value.Text = Fmt.Money(Math.Round(brand.Net30));
        }
        catch { }
    }
}

/// <summary>Chart provider tile: net revenue, delta and the filled 14 day sparkline.</summary>
public class BrandChartTile : WidgetBase
{
    private readonly TextBlock _value;
    private readonly TextBlock _delta;
    private readonly RevenueSpark _chart;
    private readonly string _key;

    public override string Category => "finance";
    public override double Radius => 8.5;
    public override string Id { get; }
    public override string DisplayName { get; }
    public override double Aspect { get; }
    public override double CardWidth => FinanceCards.Width;
    public override FrameworkElement? CreateCard() => FinanceCards.Brand(_key);

    protected BrandChartTile(string id, string name, double aspect, string brandKey)
    {
        Id = id;
        DisplayName = name;
        Aspect = aspect;
        _key = brandKey;

        var root = new Grid { Margin = new Thickness(6, 4.5, 6, 0) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var badge = FinanceBrands.Badge(brandKey, 10);
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(0, 0, 5.5, 0);
        Grid.SetColumn(badge, 0);
        head.Children.Add(badge);

        var label = Ui.Text("Net revenue", 8.8, Theme.Brush("Lb.Text"), FontWeights.SemiBold);
        label.FontFamily = Ui.TxtFont;
        label.VerticalAlignment = VerticalAlignment.Top;
        label.Margin = new Thickness(0, 0.5, 0, 0);
        Grid.SetColumn(label, 1);
        head.Children.Add(label);

        var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        _value = Ui.Num("$0", 10.6, Theme.Brush("Lb.Text"));
        _value.FontFamily = Ui.NumFont;
        _value.HorizontalAlignment = HorizontalAlignment.Right;
        _value.TextAlignment = TextAlignment.Right;
        _delta = Ui.Num("", 7.0, Theme.Brush("Lb.Green"));
        _delta.FontFamily = Ui.NumFont;
        _delta.HorizontalAlignment = HorizontalAlignment.Right;
        _delta.TextAlignment = TextAlignment.Right;
        right.Children.Add(_value);
        right.Children.Add(_delta);
        Grid.SetColumn(right, 2);
        head.Children.Add(right);
        Grid.SetRow(head, 0);
        root.Children.Add(head);

        _chart = new RevenueSpark
        {
            Stroke = Theme.Brush("Lb.Green"),
            Fill = Ui.Grad(FinanceBrands.Alpha(Col("Lb.Green"), 0.30), FinanceBrands.Alpha(Col("Lb.Green"), 0.02)),
            Thickness = 1.6,
            Amplitude = 0.40,
            Margin = new Thickness(0, 1, 0, 0)
        };
        Grid.SetRow(_chart, 1);
        root.Children.Add(_chart);

        Content = root;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var brand = RevenueStore.I.Find(_key);
            if (brand == null) return;
            _value.Text = Fmt.Money(Math.Round(brand.Net14));
            _delta.Text = (brand.Delta < 0 ? "▼ " : "▲ ") + Math.Abs(brand.Delta).ToString("0") + "%";
            _delta.Foreground = brand.Delta < 0 ? Theme.Brush("Lb.Red") : Theme.Brush("Lb.Green");
            _chart.Values = brand.Series;
        }
        catch { }
    }
}

public sealed class DodoPaymentsTile : BrandRevenueTile
{
    public DodoPaymentsTile() : base("dodo-payments", "Dodo Payments", 2.35, "dodo") { }
}

public sealed class DodoChartTile : BrandChartTile
{
    public DodoChartTile() : base("dodo-chart", "Dodo Chart", 3.12, "dodo") { }
}

public sealed class LemonSqueezyTile : BrandRevenueTile
{
    public LemonSqueezyTile() : base("lemon-squeezy", "Lemon Squeezy", 2.34, "lemon-squeezy") { }
}

public sealed class LemonSqueezyChartTile : BrandChartTile
{
    public LemonSqueezyChartTile() : base("lemon-squeezy-chart", "Lemon Squeezy Chart", 3.12, "lemon-squeezy") { }
}

public sealed class PaddleTile : BrandRevenueTile
{
    public PaddleTile() : base("paddle", "Paddle", 2.34, "paddle") { }
}

public sealed class PaddleChartTile : BrandChartTile
{
    public PaddleChartTile() : base("paddle-chart", "Paddle Chart", 3.12, "paddle") { }
}

public sealed class GumroadTile : BrandRevenueTile
{
    public GumroadTile() : base("gumroad", "Gumroad", 2.34, "gumroad") { }
}

public sealed class GumroadChartTile : BrandChartTile
{
    public GumroadChartTile() : base("gumroad-chart", "Gumroad Chart", 3.12, "gumroad") { }
}

public static partial class WidgetCatalog
{
    static partial void RegisterFinance(WidgetRegistry r)
    {
        r.Register(() => new TotalRevenueTile());
        r.Register(() => new DodoPaymentsTile());
        r.Register(() => new DodoChartTile());
        r.Register(() => new LemonSqueezyTile());
        r.Register(() => new LemonSqueezyChartTile());
        r.Register(() => new PaddleTile());
        r.Register(() => new PaddleChartTile());
        r.Register(() => new GumroadTile());
        r.Register(() => new GumroadChartTile());
    }
}
