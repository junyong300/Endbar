using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>One ticker / coin. Seeded with the numbers the reference renders show.</summary>
public sealed class MarketQuote
{
    public string Symbol { get; init; } = "";
    public string Name { get; init; } = "";
    public string Pair { get; init; } = "";
    public double Open { get; init; }
    public double BaseChange { get; init; }
    public bool Crypto { get; init; }
    public double Phase { get; init; }
    /// <summary>Decimals used by <see cref="PriceText"/>.</summary>
    public int Decimals { get; init; } = 2;

    public double Price { get; internal set; }
    public double ChangePct { get; internal set; }
    public List<double> Series { get; } = new();

    public string PriceText => Price.ToString(Decimals <= 0 ? "#,##0" : "#,##0." + new string('0', Decimals), CultureInfo.InvariantCulture);
    public string ChangeText => WxUi.Pct(ChangePct);
    public string Label => string.IsNullOrEmpty(Pair) ? Symbol : Pair;
}

/// <summary>
/// Seeded market data for the stocks family. No network: prices do a deterministic, smooth
/// random walk once a second so the charts breathe. All OnTick hooks are cheap and silent.
/// </summary>
public sealed class MarketStore
{
    private static readonly MarketStore _instance = new();
    public static MarketStore I => _instance;

    private readonly List<MarketQuote> _quotes = new();
    private readonly Dictionary<string, MarketQuote> _map = new(StringComparer.OrdinalIgnoreCase);
    private long _lastSecond = -1;
    private int _ticks;
    private int _version;

    public IReadOnlyList<MarketQuote> All => _quotes;
    /// <summary>Bumped on every price update (lets widgets skip work).</summary>
    public int Version => _version;

    private MarketStore()
    {
        Add(new MarketQuote { Symbol = "TSLA", Name = "Tesla Inc", Open = 354.81, BaseChange = 0.56, Phase = 0.7 });
        Add(new MarketQuote { Symbol = "CRM", Name = "Salesforce Inc", Open = 229.57, BaseChange = 1.89, Phase = 2.1 });
        Add(new MarketQuote { Symbol = "ORCL", Name = "Oracle Corp", Open = 137.30, BaseChange = -0.36, Phase = 3.4 });
        Add(new MarketQuote { Symbol = "AAPL", Name = "Apple Inc", Open = 333.02, BaseChange = 1.10, Phase = 4.8 });
        Add(new MarketQuote { Symbol = "BTC", Name = "Bitcoin", Pair = "BTC/USDT", Open = 80852.40, BaseChange = 2.41, Crypto = true, Phase = 1.3 });
        Add(new MarketQuote { Symbol = "BTCUSD", Name = "Bitcoin", Pair = "BTC / USD", Open = 83951.00, BaseChange = 0.0, Crypto = true, Phase = 5.4, Decimals = 0 });
        Add(new MarketQuote { Symbol = "ETH", Name = "Ethereum", Pair = "ETH/USDT", Open = 2654.18, BaseChange = 1.62, Crypto = true, Phase = 6.1 });
    }

    private void Add(MarketQuote q)
    {
        _quotes.Add(q);
        _map[q.Symbol] = q;
        q.Price = q.Open;
        q.ChangePct = q.BaseChange;
        SeedSeries(q);
    }

    /// <summary>Deterministic intraday shape so the chart already looks alive on first paint.</summary>
    private static void SeedSeries(MarketQuote q)
    {
        const int n = 48;
        double phase = q.Phase;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)(n - 1);
            double wobble = 0.55 * Math.Sin(i * 0.38 + phase) + 0.28 * Math.Sin(i * 0.13 + phase * 2.3) + 0.17 * Math.Sin(i * 1.05 + phase * 3.1);
            double drift = 0.0022 * t;
            double v = q.Open * (1 + 0.0016 * wobble + drift);
            q.Series.Add(v);
        }
        q.Series[^1] = q.Open;
    }

    public MarketQuote Get(string? symbol)
    {
        if (!string.IsNullOrEmpty(symbol) && _map.TryGetValue(symbol.Trim('$'), out var q)) return q;
        return _map["TSLA"];
    }

    public MarketQuote Watch(int index) => _quotes[Math.Clamp(index, 0, 3)];
    public MarketQuote Featured => _map["TSLA"];
    public MarketQuote FeaturedCrypto => _map["BTC"];
    public MarketQuote Metric => _map["BTCUSD"];

    /// <summary>Once-a-second smooth walk. Call from OnTick only.</summary>
    public void Tick()
    {
        try
        {
            long second = Environment.TickCount64 / 1000;
            if (second == _lastSecond) return;
            _lastSecond = second;
            _ticks++;

            foreach (var q in _quotes)
            {
                double t = _ticks * 0.11 + q.Phase * 7.0;
                double noise = 0.58 * Math.Sin(t) + 0.28 * Math.Sin(t * 0.37 + 1.7) + 0.14 * Math.Sin(t * 1.21 + 2.9);
                q.Price = q.Open * (1 + 0.0010 * noise);
                q.ChangePct = q.BaseChange + 0.09 * Math.Sin(t * 0.41 + q.Phase);
                if (q.Series.Count > 0) q.Series[^1] = q.Price;
                if (_ticks % 7 == 0 && q.Series.Count > 8)
                {
                    q.Series.RemoveAt(0);
                    q.Series.Add(q.Price);
                }
            }
            _version++;
        }
        catch { /* never throw from OnTick */ }
    }
}

/// <summary>Filled intraday line, the shape used by the stock-chart / crypto / metric tiles.</summary>
public sealed class MarketChart : FrameworkElement
{
    private Geometry? _line;
    private Geometry? _area;
    private Point _last;

    public IList<double>? Values { get; private set; }
    public Brush LineBrush { get; set; } = new SolidColorBrush(Color.FromRgb(0x30, 0xD1, 0x58));
    public double LineThickness { get; set; } = 2.2;
    public bool ShowEndDot { get; set; } = true;
    /// <summary>How much of the height the line may use (1 = full).</summary>
    public double Headroom { get; set; } = 0.94;

    public MarketChart()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = false;
    }

    public void SetValues(IList<double>? values)
    {
        Values = values;
        Rebuild();
    }

    public void Refresh() => Rebuild();

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Rebuild();
    }

    private void Rebuild()
    {
        var v = Values;
        _line = null;
        _area = null;
        if (v is null || v.Count < 2 || ActualWidth <= 4 || ActualHeight <= 4)
        {
            InvalidateVisual();
            return;
        }
        double min = v.Min(), max = v.Max();
        if (max - min < 0.000001) { max += 0.5; min -= 0.5; }
        double padX = LineThickness / 2 + 0.6;
        double top = LineThickness / 2 + 0.8;
        double bottomPad = LineThickness / 2 + 0.6;
        double w = ActualWidth - padX * 2;
        double h = (ActualHeight - top - bottomPad) * Math.Clamp(Headroom, 0.2, 1.0);

        var pts = new List<Point>(v.Count);
        for (int i = 0; i < v.Count; i++)
        {
            double x = padX + w * i / (v.Count - 1);
            double y = top + h - (v[i] - min) / (max - min) * h;
            pts.Add(new Point(x, y));
        }

        var fig = new PathFigure { StartPoint = pts[0], IsFilled = false, IsClosed = false };
        for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
        var line = new PathGeometry();
        line.Figures.Add(fig);
        _line = line;
        _last = pts[^1];

        var areaFig = new PathFigure { StartPoint = new Point(pts[0].X, ActualHeight), IsFilled = true, IsClosed = true };
        areaFig.Segments.Add(new LineSegment(pts[0], false));
        for (int i = 1; i < pts.Count; i++) areaFig.Segments.Add(new LineSegment(pts[i], false));
        areaFig.Segments.Add(new LineSegment(new Point(pts[^1].X, ActualHeight), false));
        var area = new PathGeometry();
        area.Figures.Add(areaFig);
        _area = area;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_line is null) return;
        var c = LineBrush is SolidColorBrush sb ? sb.Color : Color.FromRgb(0x30, 0xD1, 0x58);
        if (_area is not null)
        {
            var fill = new LinearGradientBrush(
                Color.FromArgb(0x4A, c.R, c.G, c.B),
                Color.FromArgb(0x05, c.R, c.G, c.B), 90);
            dc.DrawGeometry(fill, null, _area);
        }
        var pen = new Pen(LineBrush, LineThickness)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        dc.DrawGeometry(null, pen, _line);
        if (ShowEndDot) dc.DrawEllipse(LineBrush, null, _last, LineThickness * 0.85, LineThickness * 0.85);
    }
}
