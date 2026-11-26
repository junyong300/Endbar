using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Endbar.Core.Accounts;

public sealed class ChatGptUsageSnapshot
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public string Plan { get; set; } = "";
    /// <summary>Primary window (5 hours on Plus / Pro).</summary>
    public double PrimaryPercent { get; set; }
    public DateTimeOffset? PrimaryReset { get; set; }
    public int PrimaryWindowSeconds { get; set; }
    /// <summary>Secondary window (7 days).</summary>
    public double SecondaryPercent { get; set; }
    public DateTimeOffset? SecondaryReset { get; set; }
    public int SecondaryWindowSeconds { get; set; }
    public bool HasSecondary { get; set; }
    public DateTime FetchedAt { get; set; } = DateTime.MinValue;
}

/// <summary>
/// Reads the ChatGPT plan's Codex limits (5-hour and weekly windows) with the ChatGPT
/// sign-in the Codex app / CLI keeps in ~/.codex/auth.json - the same request Codex makes
/// for its own usage screen. Read-only: the token is never refreshed or written by Endbar,
/// and it is only ever sent to chatgpt.com.
/// </summary>
public sealed class ChatGptUsage
{
    private static ChatGptUsage? _instance;
    public static ChatGptUsage I => _instance ??= new ChatGptUsage();

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private const string Endpoint = "https://chatgpt.com/backend-api/wham/usage";

    private readonly string _cachePath = Path.Combine(AppPaths.DataDir, "chatgpt-usage.json");

    private DateTime _lastFetch = DateTime.MinValue;
    private bool _fetching;

    public ChatGptUsageSnapshot Snapshot { get; private set; } = new();
    public event Action? Changed;

    public ChatGptUsage()
    {
        LoadCache();
    }

    public static string AuthPath
    {
        get
        {
            var home = Environment.GetEnvironmentVariable("CODEX_HOME");
            if (string.IsNullOrWhiteSpace(home))
                home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
            return Path.Combine(home, "auth.json");
        }
    }

    public void Poll(bool force = false)
    {
        if (_fetching) return;
        if (!force && DateTime.UtcNow - _lastFetch < TimeSpan.FromMinutes(3)) return;
        _fetching = true;
        _lastFetch = DateTime.UtcNow;
        _ = FetchAsync();
    }

    /// <summary>(access token, account id) from the Codex sign-in, or null.</summary>
    public (string Token, string? Account)? ResolveAuth()
    {
        try
        {
            if (!File.Exists(AuthPath)) return null;
            using var fs = new FileStream(AuthPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs);
            var root = JsonNode.Parse(sr.ReadToEnd()) as JsonObject;
            var tokens = root?["tokens"] as JsonObject;
            var token = tokens?["access_token"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(token)) return null;
            var account = tokens?["account_id"]?.GetValue<string>();
            return (token, account);
        }
        catch { return null; }
    }

    private async Task FetchAsync()
    {
        try
        {
            var auth = ResolveAuth();
            if (auth is null)
            {
                Fail("No ChatGPT sign-in found (sign in to Codex)");
                return;
            }
            using var req = new HttpRequestMessage(HttpMethod.Get, Endpoint);
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + auth.Value.Token);
            if (!string.IsNullOrWhiteSpace(auth.Value.Account))
                req.Headers.TryAddWithoutValidation("ChatGPT-Account-Id", auth.Value.Account);
            req.Headers.TryAddWithoutValidation("Accept", "application/json");
            req.Headers.TryAddWithoutValidation("User-Agent", "codex_cli_rs");
            using var res = await Http.SendAsync(req);
            if (!res.IsSuccessStatusCode)
            {
                int code = (int)res.StatusCode;
                Fail(code is 401 or 403
                    ? "ChatGPT sign-in expired - open Codex once to refresh it"
                    : "ChatGPT returned " + code);
                return;
            }
            var root = JsonNode.Parse(await res.Content.ReadAsStringAsync()) as JsonObject;
            if (root is null) { Fail("Unreadable ChatGPT response"); return; }

            var snap = new ChatGptUsageSnapshot { Ok = true, FetchedAt = DateTime.UtcNow };
            snap.Plan = PlanName(Str(root["plan_type"]) ?? JwtPlan(auth.Value.Token));
            var limits = (root["rate_limit"] ?? root["rate_limits"]) as JsonObject;
            if ((limits?["primary_window"] ?? limits?["primary"]) is JsonObject p)
            {
                snap.PrimaryPercent = Pct(p);
                snap.PrimaryReset = ResetOf(p);
                snap.PrimaryWindowSeconds = Int(p["limit_window_seconds"]) ?? (Int(p["window_minutes"]) * 60) ?? 18000;
            }
            if ((limits?["secondary_window"] ?? limits?["secondary"]) is JsonObject s)
            {
                snap.HasSecondary = true;
                snap.SecondaryPercent = Pct(s);
                snap.SecondaryReset = ResetOf(s);
                snap.SecondaryWindowSeconds = Int(s["limit_window_seconds"]) ?? (Int(s["window_minutes"]) * 60) ?? 604800;
            }
            Snapshot = snap;
            SaveCache();
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
        finally
        {
            _fetching = false;
        }
    }

    /// <summary>Keep the last good numbers but record the error.</summary>
    private void Fail(string error)
    {
        var old = Snapshot;
        Snapshot = new ChatGptUsageSnapshot
        {
            Ok = old.Ok,
            Error = error,
            Plan = old.Plan,
            PrimaryPercent = old.PrimaryPercent,
            PrimaryReset = old.PrimaryReset,
            PrimaryWindowSeconds = old.PrimaryWindowSeconds,
            SecondaryPercent = old.SecondaryPercent,
            SecondaryReset = old.SecondaryReset,
            SecondaryWindowSeconds = old.SecondaryWindowSeconds,
            HasSecondary = old.HasSecondary,
            FetchedAt = old.FetchedAt
        };
        Changed?.Invoke();
    }

    private static double Pct(JsonObject o)
    {
        var n = o["used_percent"] ?? o["usedPercent"] ?? o["percent"];
        try { return n is null ? 0 : Math.Clamp(n.GetValue<double>(), 0, 100); } catch { return 0; }
    }

    private static DateTimeOffset? ResetOf(JsonObject o)
    {
        try
        {
            if (o["reset_at"] is JsonNode at)
            {
                if (at.GetValueKind() == JsonValueKind.Number) return DateTimeOffset.FromUnixTimeSeconds(at.GetValue<long>());
                if (DateTimeOffset.TryParse(at.GetValue<string>(), out var d)) return d;
            }
            if (Int(o["reset_after_seconds"] ?? o["resets_in_seconds"]) is int secs)
                return DateTimeOffset.UtcNow.AddSeconds(secs);
        }
        catch { }
        return null;
    }

    private static int? Int(JsonNode? n)
    {
        try { return n is null ? null : (int)n.GetValue<double>(); } catch { return null; }
    }

    private static string? Str(JsonNode? n)
    {
        try { return n?.GetValue<string>(); } catch { return null; }
    }

    /// <summary>Plan from the access token's claims, when the response has none.</summary>
    private static string? JwtPlan(string token)
    {
        try
        {
            var part = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
            part = part.PadRight(part.Length + (4 - part.Length % 4) % 4, '=');
            var claims = JsonNode.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(part)));
            return Str(claims?["https://api.openai.com/auth"]?["chatgpt_plan_type"]);
        }
        catch { return null; }
    }

    private static string PlanName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "ChatGPT";
        raw = raw.Trim();
        return char.ToUpperInvariant(raw[0]) + raw[1..].ToLowerInvariant() + " plan";
    }

    private void LoadCache()
    {
        try
        {
            if (!File.Exists(_cachePath)) return;
            Snapshot = JsonSerializer.Deserialize<ChatGptUsageSnapshot>(File.ReadAllText(_cachePath)) ?? new();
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
