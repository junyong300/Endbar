using System.Globalization;
using Endbar.Core.Accounts;

namespace Endbar.UI.Widgets;

/// <summary>
/// Live account data for the AI tiles. AppRuntime schedules the provider polls,
/// so everything here is a cheap snapshot read -
/// no I/O and no network from widget code.
/// </summary>
public static class AiLive
{
    public static ClaudeUsageSnapshot Claude => ClaudeUsage.I.Snapshot;

    public static OpenCodeUsageSnapshot OpenCode => OpenCodeGoUsage.I.Snapshot;

    public static bool ClaudeOk => ClaudeUsage.I.Snapshot.Ok;

    public static bool OpenCodeOk => OpenCodeGoUsage.I.Snapshot.Ok;

    /// <summary>"Live API" when the usage endpoint answered, "Local data" for transcripts.</summary>
    public static string ClaudeSource => ClaudeOk
        ? (string.Equals(Claude.Source, "api", StringComparison.OrdinalIgnoreCase) ? "Live API" : "Local data")
        : "Not connected";

    public static string OpenCodeSource => OpenCodeOk ? "Live" : "Not connected";

    public static string ClaudePlanLabel
    {
        get
        {
            var plan = ClaudeOk ? Claude.Plan : "";
            return string.IsNullOrWhiteSpace(plan) ? "Claude Code" : plan;
        }
    }

    public static string ClaudeAccount
    {
        get
        {
            var account = ClaudeOk ? Claude.Account : "";
            return string.IsNullOrWhiteSpace(account) ? "" : account;
        }
    }

    public static string OpenCodePlanLabel
    {
        get
        {
            var plan = OpenCodeOk ? OpenCode.Plan : "";
            return string.IsNullOrWhiteSpace(plan) ? "OpenCode Go (not connected)" : plan;
        }
    }

    // ---------------------------------------------------------------- values

    public static double ClaudeSessionPercent => ClaudeOk ? Claude.SessionPercent : -1;

    public static double ClaudeWeeklyPercent => ClaudeOk ? Claude.WeeklyPercent : -1;

    public static double OpenCodeRollingPercent => OpenCodeOk ? OpenCode.RollingPercent : -1;

    public static double OpenCodeWeeklyPercent => OpenCodeOk ? OpenCode.WeeklyPercent : -1;

    public static double OpenCodeMonthlyPercent => OpenCodeOk ? OpenCode.MonthlyPercent : -1;

    public static string ClaudeSessionReset => ClaudeOk ? Reset(Claude.SessionReset, "") : "";

    public static string ClaudeWeeklyReset => ClaudeOk ? Reset(Claude.WeeklyReset, "") : "";

    public static string OpenCodeRollingReset => OpenCodeOk && OpenCode.RollingPercent >= 0 ? Reset(OpenCode.RollingReset, "") : "";

    public static string OpenCodeWeeklyReset => OpenCodeOk && OpenCode.WeeklyPercent >= 0 ? Reset(OpenCode.WeeklyReset, "") : "";

    public static string OpenCodeMonthlyReset => OpenCodeOk && OpenCode.MonthlyPercent >= 0 ? Reset(OpenCode.MonthlyReset, "") : "";

    /// <summary>Model name without the vendor prefix, for the narrow tile label column.</summary>
    public static string ClaudeTopModelShort
    {
        get
        {
            var model = ClaudeTopModel;
            if (model.StartsWith("Claude ", StringComparison.OrdinalIgnoreCase)) model = model[7..];
            return model;
        }
    }

    /// <summary>Most used Claude model reported by the connected usage source.</summary>
    public static string ClaudeTopModel
    {
        get
        {
            var model = ClaudeOk ? Claude.TopModel : "";
            return string.IsNullOrWhiteSpace(model) ? "-" : model;
        }
    }

    public static string ClaudeSessionTokens => ClaudeOk ? Tokens(Claude.SessionTokens) : "-";

    public static string ClaudeWeekTokens => ClaudeOk ? Tokens(Claude.WeekTokens) : "-";

    public static string ClaudeTotalTokensText => ClaudeOk ? Tokens(Claude.TotalTokens) : "-";

    /// <summary>Compact token count: "182.4K", "31.0M".</summary>
    public static string Tokens(long value)
    {
        if (value >= 1_000_000_000L) return (value / 1_000_000_000.0).ToString("0.0", CultureInfo.InvariantCulture) + "B";
        if (value >= 1_000_000L) return (value / 1_000_000.0).ToString("0.0", CultureInfo.InvariantCulture) + "M";
        if (value >= 1_000L) return (value / 1_000.0).ToString("0.0", CultureInfo.InvariantCulture) + "K";
        return value.ToString("0", CultureInfo.InvariantCulture);
    }

    /// <summary>Countdown for windows under a day, weekday + date otherwise.</summary>
    public static string Reset(DateTimeOffset? reset, string fallback)
    {
        try
        {
            if (reset is null) return fallback;
            var left = reset.Value - DateTimeOffset.Now;
            if (left.TotalSeconds <= 0) return "now";
            if (left.TotalMinutes < 60) return Math.Max(1, (int)left.TotalMinutes) + "m";
            if (left.TotalHours < 24) return $"{(int)left.TotalHours}h {left.Minutes:00}m";
            return reset.Value.LocalDateTime.ToString("ddd d", CultureInfo.InvariantCulture);
        }
        catch
        {
            return fallback;
        }
    }

    public static string FetchedText
    {
        get
        {
            try
            {
                if (OpenCodeOk && OpenCode.FetchedAt > DateTime.MinValue)
                    return OpenCode.FetchedAt.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
                if (ClaudeOk && Claude.FetchedAt > DateTime.MinValue)
                    return Claude.FetchedAt.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
            }
            catch { }
            return "";
        }
    }

    // ---------------------------------------------------------------- plans for the tiles

    private static readonly double[] SessionShape =
        { 0.06, 0.15, 0.27, 0.38, 0.50, 0.60, 0.69, 0.77, 0.84, 0.89, 0.94, 0.97, 0.99, 1.0 };

    private static readonly double[] WeeklyShape =
        { 0.10, 0.16, 0.24, 0.31, 0.39, 0.46, 0.52, 0.58, 0.65, 0.71, 0.78, 0.85, 0.92, 1.0 };

    private static readonly double[] BurstShape =
        { 0.02, 0.09, 0.21, 0.34, 0.30, 0.44, 0.58, 0.71, 0.66, 0.79, 0.88, 0.95, 0.98, 1.0 };

    /// <summary>Claude rows for the plan tile: session, weekly and the most used model.</summary>
    public static AiPlan ClaudeRows()
    {
        bool ok = ClaudeOk;
        return new AiPlan
        {
            Provider = "Claude",
            Brand = "claude",
            Plan = ClaudePlanLabel,
            LastBilled = ok ? Claude.LastBilled : "",
            NextRenewal = ClaudeWeeklyReset,
            Rows =
            {
                new AiRow { Label = "Session", Reset = ClaudeSessionReset, Value = ok ? MeasureText(ClaudeSessionPercent) : "-", Percent = ok ? Measure(ClaudeSessionPercent) : -1, Shape = SessionShape },
                new AiRow { Label = "Weekly", Reset = ClaudeWeeklyReset, Value = ok ? MeasureText(ClaudeWeeklyPercent) : "-", Percent = ok ? Measure(ClaudeWeeklyPercent) : -1, Shape = WeeklyShape },
                new AiRow { Label = ok && !string.IsNullOrWhiteSpace(ClaudeTopModelShort) ? ClaudeTopModelShort : "Tokens", Reset = "", Value = ClaudeWeekTokens, Percent = -1, Shape = BurstShape }
            }
        };
    }

    /// <summary>OpenCode Go rows: rolling, weekly and monthly windows.</summary>
    public static AiPlan OpenCodeRows()
    {
        return new AiPlan
        {
            Provider = "OpenCode Go",
            Brand = "opencode",
            Plan = OpenCodePlanLabel,
            Rows =
            {
                new AiRow { Label = "Rolling", Reset = OpenCodeRollingReset, Value = OpenCodeOk ? MeasureText(OpenCodeRollingPercent) : "-", Percent = OpenCodeOk ? Measure(OpenCodeRollingPercent) : -1, Shape = SessionShape },
                new AiRow { Label = "Weekly", Reset = OpenCodeWeeklyReset, Value = OpenCodeOk ? MeasureText(OpenCodeWeeklyPercent) : "-", Percent = OpenCodeOk ? Measure(OpenCodeWeeklyPercent) : -1, Shape = WeeklyShape },
                new AiRow { Label = "Monthly", Reset = OpenCodeMonthlyReset, Value = OpenCodeOk ? MeasureText(OpenCodeMonthlyPercent) : "-", Percent = OpenCodeOk ? Measure(OpenCodeMonthlyPercent) : -1, Shape = BurstShape }
            }
        };
    }

    // ---------------------------------------------------------------- ChatGPT (Codex quota)

    public static ChatGptUsageSnapshot ChatGpt => ChatGptUsage.I.Snapshot;

    public static bool ChatGptOk => ChatGptUsage.I.Snapshot.Ok;

    public static double ChatGptSessionPercent => ChatGptOk ? ChatGpt.PrimaryPercent : -1;

    public static string ChatGptSessionReset => ChatGptOk ? Reset(ChatGpt.PrimaryReset, "") : "";

    /// <summary>"5h" / "Weekly" from the window length the API reports.</summary>
    private static string WindowLabel(int seconds, string fallback)
    {
        if (seconds <= 0) return fallback;
        if (seconds >= 6 * 86400) return "Weekly";
        if (seconds >= 86400) return (seconds / 86400) + "d";
        return Math.Max(1, seconds / 3600) + "h";
    }

    /// <summary>Only the main Gemini quota windows fit the compact tile.</summary>
    public static AiPlan GeminiRows()
    {
        var rows = AntigravityUsage.I.Snapshot.Rows;
        var plan = new AiPlan { Provider = "Gemini", Brand = "gemini", Plan = "Antigravity" };
        Add("gemini-5h", "5h");
        Add("gemini-weekly", "Weekly");
        return plan;

        void Add(string id, string label)
        {
            var quota = rows.FirstOrDefault(row => row.Id == id);
            // Antigravity reports what is LEFT; convert once, here, so every consumer
            // (tiles, cards, island, drop detector) speaks "consumed quota".
            var remaining = quota?.RemainingPercent ?? -1;
            var consumed = remaining >= 0 ? 100 - remaining : -1;
            plan.Rows.Add(new AiRow
            {
                Label = label,
                Reset = Reset(quota?.ResetAt, ""),
                Value = consumed >= 0 ? MeasureText(consumed) : "-",
                Percent = consumed >= 0 ? Measure(consumed) : -1
            });
        }
    }

    /// <summary>ChatGPT rows: the 5-hour window and the weekly window.</summary>
    public static AiPlan ChatGptRows()
    {
        if (!ChatGptOk)
            return new AiPlan
            {
                Provider = "ChatGPT",
                Brand = "chatgpt",
                Plan = "Codex (not connected)",
                Rows = { new AiRow { Label = "Usage", Value = "-", Percent = -1 } }
            };
        var c = ChatGpt;
        var plan = new AiPlan
        {
            Provider = "ChatGPT",
            Brand = "chatgpt",
            Plan = string.IsNullOrWhiteSpace(c.Plan) ? "ChatGPT" : c.Plan,
            Rows =
            {
                new AiRow { Label = WindowLabel(c.PrimaryWindowSeconds, "Session"), Reset = Reset(c.PrimaryReset, ""), Value = MeasureText(c.PrimaryPercent), Percent = Measure(c.PrimaryPercent), Shape = SessionShape }
            }
        };
        if (c.HasSecondary)
            plan.Rows.Add(new AiRow { Label = WindowLabel(c.SecondaryWindowSeconds, "Weekly"), Reset = Reset(c.SecondaryReset, ""), Value = MeasureText(c.SecondaryPercent), Percent = Measure(c.SecondaryPercent), Shape = WeeklyShape });
        return plan;
    }

    public static string Percent(double value) => Math.Round(Math.Clamp(value, 0, 100)).ToString("0") + "%";

    /// <summary>Bar/value percentage for the chosen measure; readers report consumed quota
    /// except Antigravity, which reports what is left (pass fromRemaining: true).</summary>
    public static double Measure(double value, bool fromRemaining = false) => fromRemaining
        ? Endbar.Core.AiMeasure.FromRemaining(value)
        : Endbar.Core.AiMeasure.FromUsed(value);

    /// <summary>"5% used" / "95% left" — the wording always matches the chosen measure.</summary>
    public static string MeasureText(double value, bool fromRemaining = false) =>
        Endbar.Core.AiMeasure.Text(Measure(value, fromRemaining));
}


