using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Endbar.Core.Island;

/// <summary>One AI quota window as the island sees it. Shared by every platform shell.</summary>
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

/// <summary>A quota window that fell since the island last showed it.</summary>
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

    public string DeltaText =>
        (DeltaDisplay >= 0 ? "+" : "") + Math.Round(DeltaDisplay, MidpointRounding.AwayFromZero).ToString("0") + "%";
}

/// <summary>Quota shapes used for the sparkline of each kind of window.</summary>
public static class UsageShapes
{
    public static readonly double[] Session =
        { 0.06, 0.15, 0.27, 0.38, 0.50, 0.60, 0.69, 0.77, 0.84, 0.89, 0.94, 0.97, 0.99, 1.0 };

    public static readonly double[] Weekly =
        { 0.10, 0.16, 0.24, 0.31, 0.39, 0.46, 0.52, 0.58, 0.65, 0.71, 0.78, 0.85, 0.92, 1.0 };

    public static readonly double[] Burst =
        { 0.02, 0.09, 0.21, 0.34, 0.30, 0.44, 0.58, 0.71, 0.66, 0.79, 0.88, 0.95, 0.98, 1.0 };
}

/// <summary>
/// Watches AI quota windows and reports the moment one goes down (a window reset, or usage
/// credited back), together with the value it had the last time the island showed it. The
/// baseline is persisted, so a restart does not re-announce a drop the user already saw.
///
/// Platform shells only feed it readings; the detection and persistence live here so Windows,
/// macOS and Linux behave identically.
/// </summary>
public sealed class UsageDropDetector
{
    private readonly Dictionary<string, double> _shown = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, double> _displays = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _changedAt = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _savedAt = DateTime.MinValue;
    private bool _dirty;
    private readonly string _filePath;

    public UsageDropDetector(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(AppPaths.DataDir, "island-usage2.json");
        Load();
    }

    /// <summary>Set false to stop announcing (settings toggle).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>A fall smaller than this (percentage points) is noise, not news.</summary>
    public double Threshold { get; set; } = 1.0;

    /// <summary>Compare a snapshot with the last one shown. Returns the drops worth announcing.</summary>
    public IReadOnlyList<UsageDrop> Poll(IEnumerable<UsageReading> readings)
    {
        var drops = new List<UsageDrop>();
        foreach (var reading in readings)
        {
            if (!_shown.TryGetValue(reading.Key, out var previous))
            {
                // First sighting is a baseline, never a notification.
                _shown[reading.Key] = reading.Consumed;
                _dirty = true;
                continue;
            }

            // Compare what the island actually shows: in "remaining" mode a drain is a fall,
            // in "used" mode a reset is. The card therefore always follows the visible number.
            double display = AiMeasure.FromUsed(reading.Consumed);
            _displays.TryGetValue(reading.Key, out double previousDisplay);
            bool hadDisplay = _displays.ContainsKey(reading.Key);

            if (hadDisplay && display < previousDisplay - Threshold)
            {
                double previousConsumed = AiMeasure.FromUsed(previousDisplay);
                bool reset = reading.Consumed <= Math.Max(2.0, previousConsumed * 0.25) && previousConsumed >= 8;
                drops.Add(new UsageDrop
                {
                    Reading = reading,
                    FromConsumed = previousConsumed,
                    ToConsumed = reading.Consumed,
                    FromDisplay = previousDisplay,
                    ToDisplay = display,
                    Reset = reset
                });
                _shown[reading.Key] = reading.Consumed;
                _displays[reading.Key] = display;
                _changedAt[reading.Key] = DateTime.Now;
                _dirty = true;
                continue;
            }

            if (!hadDisplay || Math.Abs(display - previousDisplay) > 0.4)
            {
                // First sighting, or the value climbed/corrected: keep the baseline current.
                _shown[reading.Key] = reading.Consumed;
                if (hadDisplay && Math.Abs(display - previousDisplay) > 0.4) _changedAt[reading.Key] = DateTime.Now;
                _displays[reading.Key] = display;
                _dirty = true;
            }
        }

        if (_dirty && (DateTime.UtcNow - _savedAt).TotalSeconds > 5) Save();
        return drops;
    }

    /// <summary>Forget the baseline for one window (or everything when the key is empty).</summary>
    public void Reset(string? key = null)
    {
        if (string.IsNullOrEmpty(key)) { _shown.Clear(); _displays.Clear(); }
        else { _shown.Remove(key); _displays.Remove(key); }
        _dirty = true;
        Save();
    }

    /// <summary>When this window last moved (up or down). Used to float the changed row up.</summary>
    public DateTime? LastChanged(string key) => _changedAt.TryGetValue(key, out var at) ? at : null;

    /// <summary>True when this window has a baseline from a previous poll.</summary>
    public bool HasBaseline(string key) => _shown.ContainsKey(key);

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return;
            var data = JsonSerializer.Deserialize<Dictionary<string, double>>(File.ReadAllText(_filePath));
            if (data == null) return;
            foreach (var (key, value) in data) _displays[key] = value;
            foreach (var (key, value) in data) _shown[key] = AiMeasure.FromUsed(value);
        }
        catch { }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(_displays, new JsonSerializerOptions { WriteIndented = true }));
            _savedAt = DateTime.UtcNow;
            _dirty = false;
        }
        catch { }
    }
}

/// <summary>Clipboard history model shared by the shells; the clipboard itself is per platform.</summary>
public sealed class ClipRecord
{
    public string Text { get; set; } = "";
    public DateTime At { get; set; } = DateTime.Now;
    public bool Pinned { get; set; }
    /// <summary>text | link | color | email | code</summary>
    public string Kind { get; set; } = "text";

    public string Preview => Text.Replace("\r", " ").Replace("\n", " ").Trim();

    public string Subtitle => Kind switch
    {
        "link" => "link",
        "color" => "colour",
        "email" => "email",
        "code" => Math.Max(1, Text.Split('\n').Length) + " lines",
        _ => Text.Length + " chars"
    };

    public static string Classify(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return "link";
        if (trimmed.Length is 4 or 7 && trimmed[0] == '#' && trimmed.Skip(1).All(Uri.IsHexDigit)) return "color";
        if (trimmed.Contains('@') && !trimmed.Contains(' ') && trimmed.Contains('.')) return "email";
        if (text.Contains('\n') || trimmed.EndsWith(';') || trimmed.EndsWith('}') || trimmed.StartsWith('{')) return "code";
        return "text";
    }
}
