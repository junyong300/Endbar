using System.IO;
using System.Text.Json;
using Endbar.Core;
using Endbar.Core.Accounts;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>One quota window as the island sees it.</summary>
public sealed class UsageReading
{
    public string Key { get; init; } = "";
    public string Provider { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Window { get; init; } = "";
    /// <summary>Consumed quota 0..100, -1 when the provider is not connected.</summary>
    public double Consumed { get; init; } = -1;
    public string Reset { get; init; } = "";
    public string ValueText { get; init; } = "";
    public double[] Shape { get; init; } = Array.Empty<double>();
    public bool Connected => Consumed >= 0;
}

/// <summary>A quota window that fell since it was last shown.</summary>
public sealed class UsageDrop
{
    public required UsageReading Reading { get; init; }
    public double FromConsumed { get; init; }
    public double ToConsumed { get; init; }
    /// <summary>Display values in the user's chosen measure (used / left).</summary>
    public double FromDisplay { get; init; }
    public double ToDisplay { get; init; }
    /// <summary>True when the window rolled over (not just a small correction).</summary>
    public bool Reset { get; init; }
    public DateTime At { get; init; } = DateTime.Now;

    public double DeltaDisplay => ToDisplay - FromDisplay;
    public string DeltaText => (DeltaDisplay >= 0 ? "+" : "") + Math.Round(DeltaDisplay, MidpointRounding.AwayFromZero).ToString("0") + "%";
}

/// <summary>
/// Watches every AI quota window and reports the moment one goes down (a window reset, or usage
/// credited back), with the value it had the last time the island showed it. The baseline is
/// persisted so a restart does not re-announce a drop the user already saw.
/// </summary>
public sealed class AiUsageWatcher
{
    private static AiUsageWatcher? _instance;
    public static AiUsageWatcher I => _instance ??= new AiUsageWatcher();

    private readonly Dictionary<string, double> _shown = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _shownAt = new(StringComparer.OrdinalIgnoreCase);
    private string FilePath => Path.Combine(AppPaths.DataDir, "island-usage.json");
    private DateTime _savedAt = DateTime.MinValue;
    private bool _dirty;

    /// <summary>Readings in the user's current measure, for the AI page.</summary>
    public IReadOnlyList<UsageReading> Readings { get; private set; } = Array.Empty<UsageReading>();

    /// <summary>Raised once per drop, on the UI thread.</summary>
    public event Action<UsageDrop>? Dropped;

    /// <summary>Set false to stop announcing (settings toggle).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>A drop smaller than this (percentage points) is noise, not news.</summary>
    public double Threshold { get; set; } = 1.0;

    public AiUsageWatcher() { Load(); }

    /// <summary>Snapshot of connected windows, ordered the way the AI page lists them.</summary>
    public IReadOnlyList<UsageReading> Build()
    {
        var list = new List<UsageReading>();
        bool claude = AiLive.ClaudeOk;
        Add("claude", "Claude", "claude", "5h", claude ? AiLive.Claude.SessionPercent : -1, AiLive.ClaudeSessionReset, SessionShape);
        Add("claude", "Claude", "claude", "Weekly", claude ? AiLive.Claude.WeeklyPercent : -1, AiLive.ClaudeWeeklyReset, WeeklyShape);

        bool gpt = AiLive.ChatGptOk;
        var gptSnapshot = AiLive.ChatGpt;
        Add("chatgpt", "ChatGPT", "chatgpt", WindowLabel(gptSnapshot.PrimaryWindowSeconds, "5h"), gpt ? gptSnapshot.PrimaryPercent : -1, AiLive.ChatGptSessionReset, SessionShape);
        if (gptSnapshot.HasSecondary)
            Add("chatgpt", "ChatGPT", "chatgpt", WindowLabel(gptSnapshot.SecondaryWindowSeconds, "Weekly"), gptSnapshot.SecondaryPercent, AiLive.Reset(gptSnapshot.SecondaryReset, ""), WeeklyShape);

        var antigravity = AntigravityUsage.I.Snapshot.Rows;
        foreach (var (id, label) in new[] { ("gemini-5h", "5h"), ("gemini-weekly", "Weekly") })
        {
            var quota = antigravity.FirstOrDefault(row => row.Id == id);
            if (quota is null) continue;
            Add("gemini", "Gemini", "gemini", label, quota.RemainingPercent, AiLive.Reset(quota.ResetAt, ""), WeeklyShape, fromRemaining: true);
        }

        bool open = AiLive.OpenCodeOk;
        Add("opencode", "OpenCode Go", "opencode", "Rolling", open ? AiLive.OpenCode.RollingPercent : -1, AiLive.OpenCodeRollingReset, SessionShape);
        Add("opencode", "OpenCode Go", "opencode", "Weekly", open ? AiLive.OpenCode.WeeklyPercent : -1, AiLive.OpenCodeWeeklyReset, WeeklyShape);
        Add("opencode", "OpenCode Go", "opencode", "Monthly", open ? AiLive.OpenCode.MonthlyPercent : -1, AiLive.OpenCodeMonthlyReset, BurstShape);

        var result = new List<UsageReading>();
        foreach (var reading in list)
            if (reading.Consumed >= 0) result.Add(reading);
        return result;

        void Add(string providerId, string provider, string brand, string window, double consumed,
            string reset, double[] shape, bool fromRemaining = false)
        {
            double display = fromRemaining ? AiMeasure.FromRemaining(consumed) : AiMeasure.FromUsed(consumed);
            list.Add(new UsageReading
            {
                Key = providerId + "/" + window.ToLowerInvariant().Replace(' ', '-'),
                Provider = provider,
                Brand = brand,
                Window = window,
                Consumed = consumed,
                Reset = reset,
                ValueText = AiMeasure.Text(display),
                Shape = shape
            });
        }
    }

    private static string WindowLabel(int seconds, string fallback)
    {
        if (seconds <= 0) return fallback;
        if (seconds >= 6 * 86400) return "Weekly";
        if (seconds >= 86400) return (seconds / 86400) + "d";
        return Math.Max(1, seconds / 3600) + "h";
    }

    private static readonly double[] SessionShape =
        { 0.06, 0.15, 0.27, 0.38, 0.50, 0.60, 0.69, 0.77, 0.84, 0.89, 0.94, 0.97, 0.99, 1.0 };

    private static readonly double[] WeeklyShape =
        { 0.10, 0.16, 0.24, 0.31, 0.39, 0.46, 0.52, 0.58, 0.65, 0.71, 0.78, 0.85, 0.92, 1.0 };

    private static readonly double[] BurstShape =
        { 0.02, 0.09, 0.21, 0.34, 0.30, 0.44, 0.58, 0.71, 0.66, 0.79, 0.88, 0.95, 0.98, 1.0 };

    /// <summary>Call at ~1 Hz. Compares the new snapshot with the last one the island showed.</summary>
    public void Poll()
    {
        var readings = Build();
        Readings = readings;
        foreach (var reading in readings)
        {
            if (!_shown.TryGetValue(reading.Key, out var previous))
            {
                // First sighting is a baseline, never a notification.
                _shown[reading.Key] = reading.Consumed;
                _shownAt[reading.Key] = DateTime.Now;
                _dirty = true;
                continue;
            }

            if (reading.Consumed < previous - Threshold)
            {
                bool reset = reading.Consumed <= Math.Max(2.0, previous * 0.25) && previous >= 8;
                var drop = new UsageDrop
                {
                    Reading = reading,
                    FromConsumed = previous,
                    ToConsumed = reading.Consumed,
                    FromDisplay = AiMeasure.FromUsed(previous),
                    ToDisplay = AiMeasure.FromUsed(reading.Consumed),
                    Reset = reset
                };
                _shown[reading.Key] = reading.Consumed;
                _shownAt[reading.Key] = DateTime.Now;
                _dirty = true;
                if (Enabled)
                {
                    try { Dropped?.Invoke(drop); } catch { }
                }
                continue;
            }

            if (Math.Abs(reading.Consumed - previous) > 0.4)
            {
                // Usage climbed (or corrected): keep the baseline current without announcing.
                _shown[reading.Key] = reading.Consumed;
                _dirty = true;
            }
        }

        if (_dirty && (DateTime.UtcNow - _savedAt).TotalSeconds > 5) Save();
    }

    public void Reset(string key)
    {
        _shown.Remove(key);
        _shownAt.Remove(key);
        _dirty = true;
        Save();
    }

    public DateTime? ShownAt(string key) => _shownAt.TryGetValue(key, out var at) ? at : null;

    private void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var data = JsonSerializer.Deserialize<Dictionary<string, double>>(File.ReadAllText(FilePath));
            if (data == null) return;
            foreach (var (key, value) in data) _shown[key] = value;
        }
        catch { }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(_shown, new JsonSerializerOptions { WriteIndented = true }));
            _savedAt = DateTime.UtcNow;
            _dirty = false;
        }
        catch { }
    }
}
