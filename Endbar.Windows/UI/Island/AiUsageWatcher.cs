using Endbar.Core;
using Endbar.Core.Accounts;
using Endbar.Core.Island;
using Endbar.UI.Widgets;

namespace Endbar.UI.Island;

/// <summary>
/// Feeds the shared <see cref="UsageDropDetector"/> with the Windows provider readings and raises
/// the drop event the island turns into a card.
/// </summary>
public sealed class AiUsageWatcher
{
    private static AiUsageWatcher? _instance;
    public static AiUsageWatcher I => _instance ??= new AiUsageWatcher();

    private readonly UsageDropDetector _detector = new();

    /// <summary>Readings in the user's current measure, for the AI page.</summary>
    public IReadOnlyList<UsageReading> Readings { get; private set; } = Array.Empty<UsageReading>();

    /// <summary>Raised once per drop, on the UI thread.</summary>
    public event Action<UsageDrop>? Dropped;

    /// <summary>Set false to stop announcing (settings toggle).</summary>
    public bool Enabled
    {
        get => _detector.Enabled;
        set => _detector.Enabled = value;
    }

    /// <summary>A drop smaller than this (percentage points) is noise, not news.</summary>
    public double Threshold
    {
        get => _detector.Threshold;
        set => _detector.Threshold = value;
    }

    /// <summary>Snapshot of connected windows, ordered the way the AI page lists them.</summary>
    public IReadOnlyList<UsageReading> Build()
    {
        var list = new List<UsageReading>();

        // Take one snapshot per provider. Reading property-by-property re-fetches Snapshot each
        // time, so a poll landing mid-build could pair a percentage from one snapshot with a reset
        // time from the next - which is how "0% left, resets in 4h" nonsense appeared.
        var claude = ClaudeUsage.I.Snapshot;
        Add("claude", "Claude", "claude", "5h", claude.Ok ? claude.SessionPercent : -1, AiLive.Reset(claude.SessionReset, ""), UsageShapes.Session);
        Add("claude", "Claude", "claude", "Weekly", claude.Ok ? claude.WeeklyPercent : -1, AiLive.Reset(claude.WeeklyReset, ""), UsageShapes.Weekly);

        var gpt = ChatGptUsage.I.Snapshot;
        Add("chatgpt", "ChatGPT", "chatgpt", WindowLabel(gpt.PrimaryWindowSeconds, "5h"),
            gpt.Ok ? gpt.PrimaryPercent : -1, AiLive.Reset(gpt.PrimaryReset, ""), UsageShapes.Session);
        if (gpt.HasSecondary)
            Add("chatgpt", "ChatGPT", "chatgpt", WindowLabel(gpt.SecondaryWindowSeconds, "Weekly"),
                gpt.SecondaryPercent, AiLive.Reset(gpt.SecondaryReset, ""), UsageShapes.Weekly);

        var antigravity = AntigravityUsage.I.Snapshot.Rows;
        foreach (var (id, label) in new[] { ("gemini-5h", "5h"), ("gemini-weekly", "Weekly") })
        {
            var quota = antigravity.FirstOrDefault(row => row.Id == id);
            if (quota is null) continue;
            // Antigravity reports what is left; every reading carries consumed quota.
            Add("gemini", "Gemini", "gemini", label, 100 - quota.RemainingPercent, AiLive.Reset(quota.ResetAt, ""), UsageShapes.Weekly);
        }

        var open = OpenCodeGoUsage.I.Snapshot;
        Add("opencode", "OpenCode Go", "opencode", "Rolling", open.Ok ? open.RollingPercent : -1, AiLive.Reset(open.RollingReset, ""), UsageShapes.Session);
        Add("opencode", "OpenCode Go", "opencode", "Weekly", open.Ok ? open.WeeklyPercent : -1, AiLive.Reset(open.WeeklyReset, ""), UsageShapes.Weekly);
        Add("opencode", "OpenCode Go", "opencode", "Monthly", open.Ok ? open.MonthlyPercent : -1, AiLive.Reset(open.MonthlyReset, ""), UsageShapes.Burst);

        return list.Where(reading => reading.Consumed >= 0).ToList();

        void Add(string providerId, string provider, string brand, string window, double consumed,
            string reset, double[] shape)
        {
            if (!double.IsFinite(consumed) || consumed < 0) return;
            double display = AiMeasure.FromUsed(consumed);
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

    /// <summary>Call at ~1 Hz. Compares the new snapshot with the last one the island showed.</summary>
    public void Poll()
    {
        Readings = Build();
        foreach (var drop in _detector.Poll(Readings))
        {
            try { Dropped?.Invoke(drop); } catch { }
        }
    }

    public void Reset(string key) => _detector.Reset(key);

    /// <summary>Force a fresh read from every provider (the readers normally throttle to ~2 min).</summary>
    public void RefreshNow()
    {
        try { ClaudeUsage.I.Poll(true); } catch { }
        try { ChatGptUsage.I.Poll(true); } catch { }
        try { OpenCodeGoUsage.I.Poll(true); } catch { }
        try { AntigravityUsage.I.Poll(true); } catch { }
        Readings = Build();
    }

    /// <summary>Last time this window moved; the AI page floats the most recent change up.</summary>
    public DateTime LastChanged(string key) => _detector.LastChanged(key) ?? DateTime.MinValue;
}
