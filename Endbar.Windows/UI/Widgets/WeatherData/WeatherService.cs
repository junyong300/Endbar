using System.IO;
using System.Net.Http;
using System.Text.Json;
using Endbar.Core;

namespace Endbar.UI.Widgets;

/// <summary>One forecast hour.</summary>
public sealed class WxHour
{
    public DateTime Time;
    public double TempC;
    public int Code;
    public WxHour(DateTime time, double tempC, int code) { Time = time; TempC = tempC; Code = code; }
}

/// <summary>One forecast day.</summary>
public sealed class WxDay
{
    public DateTime Date;
    public double HighC;
    public double LowC;
    public int Code;
    public DateTime Sunrise;
    public DateTime Sunset;
}

/// <summary>
/// Weather data shared by every weather widget and card.
/// Live from Open-Meteo (background task, at most one request per 15 minutes, cached to
/// %AppData%\endbar\weather.json); until real data arrives it serves the seeded sample
/// values the reference renders show (Lisbon, 36° clear, H 41° L 29°, wind 17 km/h).
/// <see cref="Poll"/> is the only thing OnTick may call: it never blocks and never throws.
/// </summary>
public sealed class WeatherService
{
    private static readonly WeatherService _instance = new();
    public static WeatherService I => _instance;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly TimeSpan Refresh = TimeSpan.FromMinutes(15);

    private sealed class Snapshot
    {
        public double TempC, HighC, LowC, WindKmh, RainMm, PressureHpa, Uv;
        public int Code;
        public bool IsDay = true;
        public List<WxHour> Hours = new();
        public List<WxDay> Days = new();
        public DateTime Sunrise, Sunset;
    }

    private Snapshot? _pending;
    private volatile bool _fetching;
    private DateTime _nextAttemptUtc = DateTime.MinValue;
    private long _lastPollTicks = -1;
    private int _version;

    // ---- current conditions (seeded, then replaced by live data) ----
    public string City { get; private set; } = "Lisbon";
    public double TempC { get; private set; } = 36;
    public double HighC { get; private set; } = 41;
    public double LowC { get; private set; } = 29;
    public double WindKmh { get; private set; } = 17;
    public double RainMm { get; private set; }
    public double PressureHpa { get; private set; } = 1014;
    public double Uv { get; private set; } = 8;
    public int Code { get; private set; }
    public bool IsDay { get; private set; } = true;
    public DateTime Sunrise { get; private set; }
    public DateTime Sunset { get; private set; }
    public IReadOnlyList<WxHour> Hours => _hours;
    public IReadOnlyList<WxDay> Days => _days;
    public bool IsLive { get; private set; }
    /// <summary>Bumped whenever a new snapshot is applied (widgets may use it to skip work).</summary>
    public int Version => _version;

    private readonly List<WxHour> _hours = new();
    private readonly List<WxDay> _days = new();

    private WeatherService()
    {
        Seed();
    }

    // ------------------------------------------------------------------ units

    /// <summary>"c" or "f" from the weather settings.</summary>
    public string Unit
    {
        get
        {
            try { return SettingsStore.Current.Weather.Unit; } catch { return "c"; }
        }
    }

    public bool Fahrenheit => Unit == "f";
    public double ToUnit(double celsius) => Fahrenheit ? celsius * 9 / 5 + 32 : celsius;

    /// <summary>"36°"</summary>
    public string Deg(double celsius) => Math.Round(ToUnit(celsius)).ToString("0") + "°";

    public string TempText => Deg(TempC);
    public string HighText => "H " + Deg(HighC);
    public string LowText => "L " + Deg(LowC);
    public string RangeText => $"H {Deg(HighC)} L {Deg(LowC)}";

    public string WindText => Fahrenheit
        ? Math.Round(WindKmh * 0.621371).ToString("0") + " mph"
        : Math.Round(WindKmh).ToString("0") + " km/h";

    public string RainText => Fahrenheit
        ? (RainMm / 25.4).ToString("0.#") + " in"
        : RainMm.ToString("0.#") + " mm";

    public string PressureText => Fahrenheit
        ? (PressureHpa * 0.02953).ToString("0.#") + " inHg"
        : Math.Round(PressureHpa).ToString("0") + " hPa";

    public string UvText => Uv.ToString("0");

    /// <summary>WMO weather code → short label. "Clear night" after dark, as the product shows.</summary>
    public string Condition => ConditionFor(Code, !CurrentIsDay);

    /// <summary>Day/night for the current conditions (live data, else the seeded clock window).</summary>
    public bool CurrentIsDay => IsLive ? IsDay : IsDayNow;

    public static string ConditionFor(int code, bool night) => code switch
    {
        0 => night ? "Clear night" : "Clear",
        1 => night ? "Mostly clear" : "Mostly clear",
        2 => "Partly cloudy",
        3 => "Cloudy",
        45 or 48 => "Fog",
        51 or 53 or 55 => "Drizzle",
        56 or 57 => "Freezing drizzle",
        61 or 63 or 65 => "Rain",
        66 or 67 => "Freezing rain",
        71 or 73 or 75 or 77 => "Snow",
        80 or 81 or 82 => "Showers",
        85 or 86 => "Snow showers",
        95 or 96 or 99 => "Thunderstorm",
        _ => night ? "Clear night" : "Clear"
    };

    /// <summary>True when the clock is outside the seeded sunrise/sunset window (sample fallback).</summary>
    public bool IsDayNow
    {
        get
        {
            var now = DateTime.Now;
            return now >= Sunrise && now < Sunset;
        }
    }

    /// <summary>Condition text for the weather-status tile. Sample value matches the reference render.</summary>
    public string StatusCondition => IsLive ? Condition : "Partly cloudy";

    /// <summary>Temperature for the weather-status tile. Sample value matches the reference render.</summary>
    public double StatusTempC => IsLive ? TempC : 17;

    // ------------------------------------------------------------------- seed

    /// <summary>Seeded sample data - the numbers the reference renders show.</summary>
    private void Seed()
    {
        var now = DateTime.Now;
        var today = now.Date;
        Sunrise = today.AddHours(6).AddMinutes(10);
        Sunset = today.AddHours(18).AddMinutes(5);
        Code = 0;
        IsDay = now >= Sunrise && now < Sunset;

        _hours.Clear();
        // Anchored on the reference: now 36°, then 35, 34, 35, 34, 33 ...
        double[] delta = { 0, -1, -2, -1, -2, -3, -3, -4, -4, -5, -5, -6, -7, -7, -8, -8, -9, -9, -10, -10, -11, -11, -12, -12 };
        var startHour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0);
        for (int i = 0; i < 24; i++)
            _hours.Add(new WxHour(startHour.AddHours(i), 36 + delta[i], 0));

        _days.Clear();
        double[] highs = { 41, 39, 38, 36, 41, 40, 37 };
        double[] lows = { 29, 29, 28, 29, 29, 30, 28 };
        for (int i = 0; i < 7; i++)
        {
            var d = today.AddDays(i);
            _days.Add(new WxDay
            {
                Date = d,
                HighC = highs[i],
                LowC = lows[i],
                Code = 0,
                Sunrise = d.AddHours(6).AddMinutes(10),
                Sunset = d.AddHours(18).AddMinutes(5)
            });
        }
    }

    // ------------------------------------------------------------------- poll

    /// <summary>Cheap 1 Hz hook: applies a finished background fetch, schedules the next one.</summary>
    public void Poll()
    {
        try
        {
            long ticks = Environment.TickCount64 / 1000;
            if (ticks == _lastPollTicks) return;
            _lastPollTicks = ticks;

            var done = Interlocked.Exchange(ref _pending, null);
            if (done != null) Apply(done);
            if (!_fetching && DateTime.UtcNow >= _nextAttemptUtc) BeginFetch();
        }
        catch { /* never throw from OnTick */ }
    }

    private void BeginFetch()
    {
        _fetching = true;
        _nextAttemptUtc = DateTime.UtcNow + Refresh;
        _ = Task.Run(FetchAsync);
    }

    private static string CachePath
    {
        get
        {
            try
            {
                return Path.Combine(
                    Endbar.Core.AppPaths.DataDir, "weather.json");
            }
            catch { return Path.Combine(Path.GetTempPath(), "endbar-weather.json"); }
        }
    }

    private string BuildUrl()
    {
        double lat = 38.7223, lon = -9.1393;
        try
        {
            var w = SettingsStore.Current.Weather;
            lat = w.Lat;
            lon = w.Lon;
        }
        catch { }
        return "https://api.open-meteo.com/v1/forecast"
             + $"?latitude={lat.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)}"
             + $"&longitude={lon.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)}"
             + "&current=temperature_2m,weather_code,wind_speed_10m,precipitation,surface_pressure,is_day"
             + "&hourly=temperature_2m,weather_code,uv_index"
             + "&daily=temperature_2m_max,temperature_2m_min,weather_code,sunrise,sunset"
             + "&timezone=auto";
    }

    private async Task FetchAsync()
    {
        try
        {
            var path = CachePath;
            // A fresh cache is as good as a request: keeps us offline-friendly and cheap.
            try
            {
                if (File.Exists(path) && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < Refresh)
                {
                    var cached = TryParse(File.ReadAllText(path));
                    if (cached != null)
                    {
                        Interlocked.Exchange(ref _pending, cached);
                        return;
                    }
                }
            }
            catch { }

            var json = await Http.GetStringAsync(BuildUrl()).ConfigureAwait(false);
            var parsed = TryParse(json);
            if (parsed == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, json);
            }
            catch { }
            Interlocked.Exchange(ref _pending, parsed);
        }
        catch { /* offline: keep the seeded sample values */ }
        finally { _fetching = false; }
    }

    private static Snapshot? TryParse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var s = new Snapshot();
            var now = DateTime.Now;

            if (root.TryGetProperty("current", out var cur))
            {
                s.TempC = Num(cur, "temperature_2m", 36);
                s.Code = (int)Num(cur, "weather_code", 0);
                s.WindKmh = Num(cur, "wind_speed_10m", 17);
                s.RainMm = Num(cur, "precipitation", 0);
                s.PressureHpa = Num(cur, "surface_pressure", 1014);
                s.IsDay = Num(cur, "is_day", 1) >= 0.5;
            }

            var hourly = root.TryGetProperty("hourly", out var ho) ? ho : default;
            if (hourly.ValueKind == JsonValueKind.Object
                && hourly.TryGetProperty("time", out var ht)
                && hourly.TryGetProperty("temperature_2m", out var htt)
                && hourly.TryGetProperty("weather_code", out var hc))
            {
                var times = ht.EnumerateArray().ToArray();
                var temps = htt.EnumerateArray().ToArray();
                var codes = hc.EnumerateArray().ToArray();
                double[] uvs = hourly.TryGetProperty("uv_index", out var hu)
                    ? hu.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : 0).ToArray()
                    : Array.Empty<double>();

                int start = 0;
                for (int i = 0; i < times.Length; i++)
                {
                    if (DateTime.TryParse(Str(times[i]), out var t) && t <= now) start = i;
                }
                double uv = 0;
                for (int i = start; i < times.Length && s.Hours.Count < 24; i++)
                {
                    if (!DateTime.TryParse(Str(times[i]), out var t)) continue;
                    double temp = i < temps.Length && temps[i].ValueKind == JsonValueKind.Number ? temps[i].GetDouble() : s.TempC;
                    int code = i < codes.Length && codes[i].ValueKind == JsonValueKind.Number ? codes[i].GetInt32() : 0;
                    s.Hours.Add(new WxHour(t, temp, code));
                    if (i == start && i < uvs.Length) uv = uvs[i];
                }
                s.Uv = uv;
            }
            if (s.Hours.Count == 0) return null;

            var daily = root.TryGetProperty("daily", out var da) ? da : default;
            if (daily.ValueKind == JsonValueKind.Object
                && daily.TryGetProperty("time", out var dt)
                && daily.TryGetProperty("temperature_2m_max", out var dmax)
                && daily.TryGetProperty("temperature_2m_min", out var dmin))
            {
                var times = dt.EnumerateArray().ToArray();
                var maxs = dmax.EnumerateArray().ToArray();
                var mins = dmin.EnumerateArray().ToArray();
                var codes = daily.TryGetProperty("weather_code", out var dc) ? dc.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
                var rises = daily.TryGetProperty("sunrise", out var sr) ? sr.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
                var sets = daily.TryGetProperty("sunset", out var ss) ? ss.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
                for (int i = 0; i < times.Length && s.Days.Count < 7; i++)
                {
                    if (!DateTime.TryParse(Str(times[i]), out var d)) continue;
                    var day = new WxDay
                    {
                        Date = d.Date,
                        HighC = i < maxs.Length ? maxs[i].GetDouble() : s.TempC,
                        LowC = i < mins.Length ? mins[i].GetDouble() : s.TempC - 8,
                        Code = i < codes.Length && codes[i].ValueKind == JsonValueKind.Number ? codes[i].GetInt32() : 0,
                        Sunrise = i < rises.Length && DateTime.TryParse(Str(rises[i]), out var tr) ? tr : d.Date.AddHours(6),
                        Sunset = i < sets.Length && DateTime.TryParse(Str(sets[i]), out var ts) ? ts : d.Date.AddHours(18)
                    };
                    s.Days.Add(day);
                }
            }
            if (s.Days.Count == 0) return null;

            s.HighC = s.Days.Max(d => d.HighC);
            s.LowC = s.Days.Min(d => d.LowC);
            s.Sunrise = s.Days[0].Sunrise;
            s.Sunset = s.Days[0].Sunset;
            return s;
        }
        catch { return null; }
    }

    private static double Num(JsonElement e, string name, double fallback)
    {
        try
        {
            if (e.ValueKind != JsonValueKind.Object) return fallback;
            if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Number) return fallback;
            return v.GetDouble();
        }
        catch { return fallback; }
    }

    private static string Str(JsonElement e) => e.ValueKind == JsonValueKind.String ? e.GetString() ?? "" : "";

    private void Apply(Snapshot s)
    {
        TempC = s.TempC;
        HighC = s.HighC;
        LowC = s.LowC;
        WindKmh = s.WindKmh;
        RainMm = s.RainMm;
        PressureHpa = s.PressureHpa;
        Uv = s.Uv;
        Code = s.Code;
        IsDay = s.IsDay;
        Sunrise = s.Sunrise;
        Sunset = s.Sunset;
        City = CityName();
        _hours.Clear();
        _hours.AddRange(s.Hours);
        _days.Clear();
        _days.AddRange(s.Days);
        IsLive = true;
        _version++;
    }

    private static string CityName()
    {
        try
        {
            var c = SettingsStore.Current.Weather.City;
            if (!string.IsNullOrWhiteSpace(c)) return c;
        }
        catch { }
        return "Lisbon";
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Hour label for the hourly strip: first one is "Now".</summary>
    public string HourLabel(int index, DateTime time)
    {
        if (index == 0) return "Now";
        bool h12 = true;
        try { h12 = SettingsStore.Current.Hour12; } catch { }
        if (!h12) return time.ToString("HH", System.Globalization.CultureInfo.InvariantCulture);
        // NB: a one-character format string is read as a *standard* specifier ("h" is not one),
        // so the custom single-hour pattern has to be escaped as "%h".
        string hour = time.ToString("%h", System.Globalization.CultureInfo.InvariantCulture);
        string ampm = time.ToString("tt", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();
        return hour + ampm;
    }

    public static string ClockText(DateTime time)
    {
        bool h12 = true;
        try { h12 = SettingsStore.Current.Hour12; } catch { }
        return h12
            ? time.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture)
            : time.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>How far through the daylight window "now" is (0..1, clamped at both ends).</summary>
    public double DayProgress
    {
        get
        {
            var total = (Sunset - Sunrise).TotalMinutes;
            if (total <= 1) return 0.5;
            double done = (DateTime.Now - Sunrise).TotalMinutes;
            return Math.Clamp(done / total, 0, 1);
        }
    }
}

