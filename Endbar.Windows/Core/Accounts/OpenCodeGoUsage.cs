using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Endbar.Core.Accounts;

public sealed class OpenCodeUsageSnapshot
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    /// <summary>Rolling (5 hour) window.</summary>
    public double RollingPercent { get; set; }
    public DateTimeOffset? RollingReset { get; set; }
    public double WeeklyPercent { get; set; }
    public DateTimeOffset? WeeklyReset { get; set; }
    public double MonthlyPercent { get; set; }
    public DateTimeOffset? MonthlyReset { get; set; }
    public DateTime FetchedAt { get; set; } = DateTime.MinValue;
    public string Plan { get; set; } = "OpenCode Go";
}

/// <summary>
/// Reads the real OpenCode Go subscription usage for the key in the OpenCode
/// install on this PC (or OPENCODE_GO_API_KEY), from
/// https://opencode.ai/inference/go/v1/usage - the same numbers the OpenCode app shows.
/// </summary>
public sealed class OpenCodeGoUsage
{
    private static OpenCodeGoUsage? _instance;
    public static OpenCodeGoUsage I => _instance ??= new OpenCodeGoUsage();

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    private readonly string _cachePath = Path.Combine(
        Endbar.Core.AppPaths.DataDir, "opencode-go-usage.json");
    private readonly string _authPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "opencode", "auth.json");

    private DateTime _lastFetch = DateTime.MinValue;
    private bool _fetching;

    public OpenCodeUsageSnapshot Snapshot { get; private set; } = new();
    public event Action? Changed;

    public OpenCodeGoUsage()
    {
        LoadCache();
    }

    public void Poll(bool force = false)
    {
        if (_fetching) return;
        if (!force && DateTime.UtcNow - _lastFetch < TimeSpan.FromMinutes(3)) return;
        _fetching = true;
        _ = FetchAsync();
    }

    /// <summary>The API key for the OpenCode Go plan: env var first, then the OpenCode install.</summary>
    public string? ResolveKey()
    {
        var env = Environment.GetEnvironmentVariable("OPENCODE_GO_API_KEY") ?? Environment.GetEnvironmentVariable("OPENCODE_API_KEY");
        if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
        try
        {
            // key pasted into endbar's setup screen / Settings > Accounts
            if (SettingsStore.Current.Accounts.TryGetValue("opencode-go", out var saved) &&
                saved.TryGetValue("key", out var savedKey) && savedKey?.Trim() is { Length: > 8 } k)
                return k;
        }
        catch { }
        try
        {
            if (!File.Exists(_authPath)) return null;
            var root = JsonNode.Parse(File.ReadAllText(_authPath)) as JsonObject;
            if (root is null) return null;
            foreach (var name in new[] { "opencode-go", "opencode", "opencode-go-plan" })
            {
                if (root[name] is JsonObject node && node["key"]?.GetValue<string>() is { Length: > 8 } key)
                    return key;
            }
        }
        catch { }
        return null;
    }

    private async Task FetchAsync()
    {
        try
        {
            var key = ResolveKey();
            if (key is null)
            {
                Snapshot = new OpenCodeUsageSnapshot { Ok = false, Error = "No OpenCode Go key found" };
                Changed?.Invoke();
                return;
            }
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://opencode.ai/inference/go/v1/usage");
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
            req.Headers.TryAddWithoutValidation("Accept", "application/json");
            req.Headers.TryAddWithoutValidation("User-Agent", "Endbar/0.1.0");
            using var res = await Http.SendAsync(req);
            if (!res.IsSuccessStatusCode)
            {
                Snapshot = new OpenCodeUsageSnapshot
                {
                    Ok = Snapshot.Ok,
                    Error = "OpenCode Go returned " + (int)res.StatusCode,
                    RollingPercent = Snapshot.RollingPercent,
                    RollingReset = Snapshot.RollingReset,
                    WeeklyPercent = Snapshot.WeeklyPercent,
                    WeeklyReset = Snapshot.WeeklyReset,
                    MonthlyPercent = Snapshot.MonthlyPercent,
                    MonthlyReset = Snapshot.MonthlyReset,
                    FetchedAt = Snapshot.FetchedAt
                };
                Changed?.Invoke();
                return;
            }
            var json = await res.Content.ReadAsStringAsync();
            var root = JsonNode.Parse(json);
            var usage = root?["usage"] as JsonObject;
            if (usage is null) throw new JsonException("OpenCode usage response did not contain a usage object");

            var snap = new OpenCodeUsageSnapshot { Ok = true, FetchedAt = DateTime.UtcNow };
            bool found = false;
            if (usage["rolling"] is JsonObject rolling)
            {
                snap.RollingPercent = ReadPercent(rolling);
                snap.RollingReset = ReadDate(rolling["resetsAt"]);
                found = true;
            }
            if (usage["weekly"] is JsonObject weekly)
            {
                snap.WeeklyPercent = ReadPercent(weekly);
                snap.WeeklyReset = ReadDate(weekly["resetsAt"]);
                found = true;
            }
            if (usage["monthly"] is JsonObject monthly)
            {
                snap.MonthlyPercent = ReadPercent(monthly);
                snap.MonthlyReset = ReadDate(monthly["resetsAt"]);
                found = true;
            }
            if (!found) throw new JsonException("OpenCode usage response contained no recognized quota windows");
            Snapshot = snap;
            _lastFetch = DateTime.UtcNow;
            SaveCache();
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Snapshot.Error = ex.Message;
        }
        finally
        {
            _fetching = false;
        }
    }

    private static double ReadPercent(JsonObject o)
    {
        var node = o["percent"] ?? o["used"] ?? o["utilization"];
        if (node is null) return -1;
        try { return Math.Clamp(node.GetValue<double>(), 0, 100); }
        catch { return -1; }
    }

    private static DateTimeOffset? ReadDate(JsonNode? node)
    {
        if (node is null) return null;
        try { return DateTimeOffset.Parse(node.GetValue<string>()); } catch { return null; }
    }

    private void LoadCache()
    {
        try
        {
            if (!File.Exists(_cachePath)) return;
            Snapshot = JsonSerializer.Deserialize<OpenCodeUsageSnapshot>(File.ReadAllText(_cachePath)) ?? new();
        }
        catch { }
    }

    private void SaveCache()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
            File.WriteAllText(_cachePath, JsonSerializer.Serialize(Snapshot));
        }
        catch { }
    }
}

