namespace Endbar.UI.Widgets;

/// <summary>Registers the weather and stocks / crypto widget families.</summary>
public static partial class WidgetCatalog
{
    static partial void RegisterWeather(WidgetRegistry r)
    {
        r.Register(() => new WeatherTile());
        r.Register(() => new WeatherDetailsTile());
        r.Register(() => new TodayForecastTile());
        r.Register(() => new WeatherStatusTile());
        r.Register(() => new HourlyTile());
        r.Register(() => new SunriseTile());
        r.Register(() => new SevenDaysTile());
    }

    static partial void RegisterStocks(WidgetRegistry r)
    {
        r.Register(() => new StockTile());
        r.Register(() => new StockChartTile());
        r.Register(() => new StockWatchlistTile());
        r.Register(() => new CryptoTile());
        r.Register(() => new MetricTile());
        // NB: the "currency" tile belongs to the productivity family - the converter below is a
        // shared helper, not a registered widget.
    }
}
