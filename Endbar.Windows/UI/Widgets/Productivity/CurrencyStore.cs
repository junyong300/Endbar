using System.Globalization;

namespace Endbar.UI.Widgets;

/// <summary>
/// Fixed exchange-rate table for the Currency tile. Rates are units per 1 USD and
/// are only refreshed with app releases – no network calls anywhere.
/// </summary>
public sealed class CurrencyStore
{
    private static CurrencyStore? _i;
    public static CurrencyStore I => _i ??= new CurrencyStore();

    public sealed record Currency(string Code, string Name, string Symbol, double PerUsd, int Decimals);

    public static readonly Currency[] Currencies =
    {
        new("USD", "US Dollar", "$", 1.0, 2),
        new("EUR", "Euro", "€", 0.922, 2),
        new("GBP", "British Pound", "£", 0.789, 2),
        new("CNY", "Chinese Yuan", "¥", 6.72, 2),
        new("JPY", "Japanese Yen", "¥", 151.4, 0),
        new("KRW", "South Korean Won", "₩", 1342, 0),
        new("INR", "Indian Rupee", "₹", 83.2, 2),
        new("CAD", "Canadian Dollar", "C$", 1.36, 2),
        new("AUD", "Australian Dollar", "A$", 1.51, 2),
        new("CHF", "Swiss Franc", "Fr", 0.897, 2),
        new("HKD", "Hong Kong Dollar", "HK$", 7.82, 2),
        new("SGD", "Singapore Dollar", "S$", 1.34, 2),
        new("SEK", "Swedish Krona", "kr", 10.42, 2),
        new("NOK", "Norwegian Krone", "kr", 10.61, 2),
        new("DKK", "Danish Krone", "kr", 6.87, 2),
        new("PLN", "Polish Zloty", "zł", 3.97, 2),
        new("TRY", "Turkish Lira", "₺", 32.3, 2),
        new("BRL", "Brazilian Real", "R$", 5.03, 2),
        new("MXN", "Mexican Peso", "MX$", 16.78, 2),
        new("ZAR", "South African Rand", "R", 18.6, 2),
        new("AED", "UAE Dirham", "AED", 3.67, 2),
        new("SAR", "Saudi Riyal", "SAR", 3.75, 2),
        new("THB", "Thai Baht", "฿", 36.1, 2),
        new("IDR", "Indonesian Rupiah", "Rp", 15720, 0),
        new("MYR", "Malaysian Ringgit", "RM", 4.72, 2),
        new("PHP", "Philippine Peso", "₱", 56.3, 2),
        new("VND", "Vietnamese Dong", "₫", 24850, 0),
        new("NZD", "New Zealand Dollar", "NZ$", 1.64, 2),
        new("CZK", "Czech Koruna", "Kč", 22.9, 2),
        new("HUF", "Hungarian Forint", "Ft", 358, 0),
        new("ILS", "Israeli Shekel", "₪", 3.68, 2),
        new("TWD", "Taiwan Dollar", "NT$", 31.8, 2)
    };

    public string From { get; private set; } = "CNY";
    public string To { get; private set; } = "USD";
    public double Amount { get; private set; } = 500;

    public event Action? Changed;

    public static Currency? Find(string code)
    {
        foreach (var c in Currencies) if (string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase)) return c;
        return null;
    }

    public Currency FromCurrency => Find(From) ?? Currencies[0];
    public Currency ToCurrency => Find(To) ?? Currencies[0];

    public double Rate(string from, string to)
    {
        var f = Find(from); var t = Find(to);
        if (f == null || t == null || f.PerUsd <= 0) return 0;
        return t.PerUsd / f.PerUsd;
    }

    public double Converted => Amount * Rate(From, To);

    public string Format(string code, double value)
    {
        var c = Find(code) ?? Currencies[0];
        return value.ToString(c.Decimals == 0 ? "#,##0" : "#,##0.00", CultureInfo.InvariantCulture);
    }

    public string ResultText => Format(To, Converted);

    public void Set(string from, string to, double amount)
    {
        if (Find(from) != null) From = from;
        if (Find(to) != null) To = to;
        Amount = Math.Max(0, amount);
        Changed?.Invoke();
    }

    public void Swap()
    {
        (From, To) = (To, From);
        Changed?.Invoke();
    }

    /// <summary>Currencies matching a search string, best matches first.</summary>
    public static IEnumerable<Currency> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return Currencies;
        var q = query.Trim().ToUpperInvariant();
        return Currencies.Where(c =>
            c.Code.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            c.Name.ToUpperInvariant().Contains(q, StringComparison.OrdinalIgnoreCase));
    }
}
