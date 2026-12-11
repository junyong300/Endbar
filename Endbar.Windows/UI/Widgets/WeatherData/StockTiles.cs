using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Endbar.Core;

namespace Endbar.UI.Widgets;

// ---------------------------------------------------------------------------------------------
//  stock  2.58  - ticker + name, price, day change.
// ---------------------------------------------------------------------------------------------
public sealed class StockTile : MarketTileBase
{
    public override string Id => "stock";
    public override string DisplayName => "Stock";
    public override double Aspect => 2.58;

    private string _symbol = "TSLA";
    private readonly TextBlock _sym;
    private readonly TextBlock _name;
    private readonly TextBlock _price;
    private readonly TextBlock _change;

    public StockTile()
    {
        _sym = WxText.Add(Board, "TSLA", 8.4, 12.2, 3.7, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _name = WxText.Add(Board, "Tesla Inc", 6.6, 36.1, 4.8, Theme.Brush("Eb.Text2"), FontWeights.Medium);
        _price = WxText.Add(Board, "354.81", 19.8, 12.7, 15.9, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Left, Ui.NumFont);
        _change = WxText.Add(Board, "+0.56%", 7.9, 12.5, 34.0, Theme.Brush("Eb.Green"), FontWeights.SemiBold);
    }

    public override void Configure(IReadOnlyDictionary<string, string> settings)
    {
        if (settings.TryGetValue("symbol", out var s) && !string.IsNullOrWhiteSpace(s)) _symbol = s.Trim().ToUpperInvariant();
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var store = MarketStore.I;
            store.Tick();
            var q = store.Get(_symbol);
            _sym.Text = q.Symbol;
            _name.Text = q.Name;
            _price.Text = q.PriceText;
            _change.Text = q.ChangeText;
            _change.Foreground = WxUi.Change(q.ChangePct);
            WxText.Move(_change, Board, 12.5, WxAlign.Left);
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => MarketCards.BuildStock(_symbol));
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  stock-chart  3.04  - ticker, price, change and an intraday line.
// ---------------------------------------------------------------------------------------------
public sealed class StockChartTile : MarketTileBase
{
    public override string Id => "stock-chart";
    public override string DisplayName => "Stock Chart";
    public override double Aspect => 3.04;

    private string _symbol = "TSLA";
    private readonly TextBlock _sym;
    private readonly TextBlock _price;
    private readonly TextBlock _change;
    private readonly MarketChart _chart;

    public StockChartTile()
    {
        _sym = WxText.Add(Board, "TSLA", 8.7, 12.2, 6.0, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _price = WxText.Add(Board, "354.81", 9.6, 121.7, 6.1, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Right, Ui.NumFont);
        _change = WxText.Add(Board, "+0.56%", 7.2, 121.5, 15.7, Theme.Brush("Eb.Green"), FontWeights.SemiBold,
            WxAlign.Right);

        _chart = new MarketChart { LineThickness = 2.2 };
        Place(Board, _chart, 13.0, 24.0);
        _chart.Width = 107.5;
        _chart.Height = 19.4;
    }

    public override void Configure(IReadOnlyDictionary<string, string> settings)
    {
        if (settings.TryGetValue("symbol", out var s) && !string.IsNullOrWhiteSpace(s)) _symbol = s.Trim().ToUpperInvariant();
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var store = MarketStore.I;
            store.Tick();
            var q = store.Get(_symbol);
            _sym.Text = q.Symbol;
            _price.Text = q.PriceText;
            _change.Text = q.ChangeText;
            _change.Foreground = WxUi.Change(q.ChangePct);
            WxText.Move(_price, Board, 120.3, WxAlign.Right);
            WxText.Move(_change, Board, 121.5, WxAlign.Right);
            _chart.LineBrush = WxUi.Change(q.ChangePct);
            _chart.SetValues(q.Series);
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => MarketCards.BuildStock(_symbol));
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  stock-watchlist  4.23  - three tickers with prices and day change.
// ---------------------------------------------------------------------------------------------
public sealed class StockWatchlistTile : MarketTileBase
{
    public override string Id => "stock-watchlist";
    public override string DisplayName => "Stock Watchlist";
    public override double Aspect => 4.23;

    private static readonly string[] Symbols = { "CRM", "ORCL", "AAPL" };
    private static readonly double[] Tops = { 6.9, 19.3, 32.1 };

    private readonly TextBlock[] _sym = new TextBlock[3];
    private readonly TextBlock[] _price = new TextBlock[3];
    private readonly TextBlock[] _change = new TextBlock[3];

    public StockWatchlistTile()
    {
        for (int i = 0; i < 3; i++)
        {
            _sym[i] = WxText.Add(Board, Symbols[i], 8.8, 12.3, Tops[i], Theme.Brush("Eb.Text"), FontWeights.SemiBold);
            _price[i] = WxText.Add(Board, "229.57", 8.8, 54.6, Tops[i], Theme.Brush("Eb.Text"), FontWeights.Medium,
                WxAlign.Left, Ui.NumFont);
            _change[i] = WxText.Add(Board, "+1.89%", 8.2, 173.9, Tops[i] + 0.5,
                Theme.Brush("Eb.Green"), FontWeights.SemiBold, WxAlign.Right);
        }
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var store = MarketStore.I;
            store.Tick();
            for (int i = 0; i < 3; i++)
            {
                var q = store.Get(Symbols[i]);
                _sym[i].Text = q.Symbol;
                _price[i].Text = q.PriceText;
                _change[i].Text = q.ChangeText;
                _change[i].Foreground = WxUi.Change(q.ChangePct);
                WxText.Move(_price[i], Board, 54.7, WxAlign.Left);
                WxText.Move(_change[i], Board, 173.9, WxAlign.Right);
            }
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => MarketCards.BuildWatchlist());
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  crypto  3.58  - coin badge, pair, price, ▲ change and a green intraday line.
// ---------------------------------------------------------------------------------------------
public sealed class CryptoTile : MarketTileBase
{
    public override string Id => "crypto";
    public override string DisplayName => "Crypto";
    public override double Aspect => 3.58;

    private readonly TextBlock _pair;
    private readonly TextBlock _price;
    private readonly TextBlock _change;
    private readonly WxMark _arrow;
    private readonly MarketChart _chart;

    public CryptoTile()
    {
        var badge = new Ellipse { Width = 9.8, Height = 9.8, Fill = new SolidColorBrush(Color.FromRgb(0xF8, 0x93, 0x1A)) };
        Place(Board, badge, 11.7, 3.9);
        var mark = new WxMark(WxMarkKind.Bitcoin, 9.8, 9.8, Brushes.White);
        Place(Board, mark, 11.7, 3.9);

        _pair = WxText.Add(Board, "BTC/USDT", 9.2, 25.7, 5.3, Theme.Brush("Eb.Text"), FontWeights.SemiBold);
        _price = WxText.Add(Board, "80,852.40", 11.6, 146.3, 4.8, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Right, Ui.NumFont);
        _arrow = new WxMark(WxMarkKind.TriangleUp, 6.0, 4.4, Theme.Brush("Eb.Green"));
        _arrow.Height = 4.4;
        _arrow.Width = 6.0;
        Place(Board, _arrow, 113.2, 16.6);
        _change = WxText.Add(Board, "2.41%", 8.8, 146.3, 15.0, Theme.Brush("Eb.Green"), FontWeights.SemiBold,
            WxAlign.Right);

        _chart = new MarketChart { LineThickness = 2.2 };
        Place(Board, _chart, 13.0, 24.5);
        _chart.Width = 132.5;
        _chart.Height = 19.0;
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var store = MarketStore.I;
            store.Tick();
            var q = store.FeaturedCrypto;
            _pair.Text = q.Label;
            _price.Text = q.PriceText;
            string text = Math.Abs(q.ChangePct).ToString("0.00", CultureInfo.InvariantCulture) + "%";
            _change.Text = text;
            _change.Foreground = WxUi.Change(q.ChangePct);
            _arrow.Paint = WxUi.Change(q.ChangePct);
            _arrow.SetKind(q.ChangePct < 0 ? WxMarkKind.TriangleDown : WxMarkKind.TriangleUp);
            WxText.Move(_price, Board, 146.3, WxAlign.Right);
            WxText.Move(_change, Board, 146.3, WxAlign.Right);
            double textW = WxText.Measure(text, 8.8, FontWeights.SemiBold);
            Canvas.SetLeft(_arrow, 146.3 - textW - 3.2 - _arrow.Width);
            _chart.LineBrush = WxUi.Change(q.ChangePct);
            _chart.SetValues(q.Series);
        }
        catch { }
    }

    public override FrameworkElement? CreateCard() => WxCard.Safe(() => MarketCards.BuildCrypto());
    public override double CardWidth => 340;
}

// ---------------------------------------------------------------------------------------------
//  metric  3.21  - bitcoin tile, "BTC / USD", big price and a change pill.
// ---------------------------------------------------------------------------------------------
public sealed class MetricTile : MarketTileBase
{
    public override string Id => "metric";
    public override string DisplayName => "Metric";
    public override double Aspect => 3.21;

    private readonly TextBlock _label;
    private readonly TextBlock _value;
    private readonly TextBlock _pct;
    private readonly WxMark _arrow;
    private readonly Border _pill;

    public MetricTile()
    {
        var tile = new Border
        {
            Width = 29.0,
            Height = 28.5,
            CornerRadius = new CornerRadius(7.5),
            Background = new SolidColorBrush(Color.FromRgb(0x0A, 0x0A, 0x0A))
        };
        Place(Board, tile, 8.2, 7.6);
        var mark = new WxMark(WxMarkKind.Bitcoin, 14.0, 16.6, Brushes.White);
        Place(Board, mark, 15.7, 13.6);

        _label = WxText.Add(Board, "BTC / USD", 7.2, 44.1, 11.0, Theme.Brush("Eb.Text2"), FontWeights.SemiBold);
        _value = WxText.Add(Board, "$83,951", 16.8, 44.0, 23.8, Theme.Brush("Eb.Text"), FontWeights.SemiBold,
            WxAlign.Left, Ui.NumFont);

        _pill = new Border
        {
            Width = 32.6,
            Height = 8.4,
            CornerRadius = new CornerRadius(4.2),
            Background = Ui.A(Theme.ColorOf("Eb.Green"), 0.16)
        };
        Place(Board, _pill, 97.7, 10.0);
        _arrow = new WxMark(WxMarkKind.TriangleUp, 4.6, 3.4, Theme.Brush("Eb.Green"));
        Place(Board, _arrow, 102.0, 12.5);
        _pct = WxText.Add(Board, "0.00%", 7.0, 107.6, 11.9, Theme.Brush("Eb.Green"), FontWeights.SemiBold);
    }

    public override void OnTick(AppRuntime rt)
    {
        try
        {
            var store = MarketStore.I;
            store.Tick();
            var q = store.Metric;
            _label.Text = q.Label;
            _value.Text = "$" + q.Price.ToString("#,##0", CultureInfo.InvariantCulture);
            _pct.Text = Math.Abs(q.ChangePct).ToString("0.00", CultureInfo.InvariantCulture) + "%";
            var brush = WxUi.Change(q.ChangePct);
            _pct.Foreground = brush;
            _arrow.Paint = brush;
            _arrow.SetKind(q.ChangePct < 0 ? WxMarkKind.TriangleDown : WxMarkKind.TriangleUp);
            _pill.Background = Ui.A(((SolidColorBrush)brush).Color, 0.16);
            WxText.Move(_value, Board, 44.0, WxAlign.Left);
        }
        catch { }
    }
}
