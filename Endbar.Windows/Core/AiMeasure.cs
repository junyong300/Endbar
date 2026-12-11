namespace Endbar.Core;

/// <summary>
/// Converts provider readings between "used" and "remaining".
///
/// Every account reader reports <em>consumed</em> quota (Claude utilization, OpenCode percent,
/// ChatGPT used_percent), except Antigravity which reports the fraction still remaining. Widgets
/// call the matching helper so the number, the bar and the wording always agree.
/// </summary>
public static class AiMeasure
{
    public static AiUsageMeasure Mode => SettingsStore.Current.AiUsage;

    public static bool ShowRemaining => Mode == AiUsageMeasure.Remaining;

    /// <summary>Word shown next to a percentage.</summary>
    public static string Word => ShowRemaining ? "left" : "used";

    /// <summary>Short caption for narrow tiles.</summary>
    public static string Caption => ShowRemaining ? "left" : "used";

    public static event Action? Changed;

    public static void Set(AiUsageMeasure mode)
    {
        if (SettingsStore.Current.AiUsage == mode) return;
        SettingsStore.Current.AiUsage = mode;
        SettingsStore.Save();
        Changed?.Invoke();
    }

    public static void Toggle() => Set(ShowRemaining ? AiUsageMeasure.Used : AiUsageMeasure.Remaining);

    /// <summary>Display value from a reader that reports consumed quota. Negative = unavailable.</summary>
    public static double FromUsed(double used) =>
        double.IsFinite(used) && used >= 0 ? Math.Clamp(ShowRemaining ? 100 - used : used, 0, 100) : -1;

    /// <summary>Display value from a reader that reports quota still available.</summary>
    public static double FromRemaining(double remaining) =>
        double.IsFinite(remaining) && remaining >= 0 ? Math.Clamp(ShowRemaining ? remaining : 100 - remaining, 0, 100) : -1;

    /// <summary>Every AI bar uses this colour: green while "remaining" is shown, red while "used" is.</summary>
    public static string BarHex => ShowRemaining ? "#30D158" : "#FF453A";

    /// <summary>"5% used", "95% left".</summary>
    public static string Text(double display) => display < 0 ? "-" : Number(display) + " " + Word;

    /// <summary>"5%" — for places where the wording is shown separately.</summary>
    public static string Number(double display) =>
        display < 0 ? "-" : Math.Round(display, MidpointRounding.AwayFromZero).ToString("0") + "%";
}

