using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Endbar.Core.Accounts;

public sealed class ClaudeUsageSnapshot
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    /// <summary>"api" = official Claude usage endpoint, "local" = Claude Code transcripts on this PC.</summary>
    public string Source { get; set; } = "local";
    public string Plan { get; set; } = "Claude Max";
    public string Account { get; set; } = "";
    public double SessionPercent { get; set; }
    public DateTimeOffset? SessionReset { get; set; }
    public double WeeklyPercent { get; set; }
    public DateTimeOffset? WeeklyReset { get; set; }
    public long SessionTokens { get; set; }
    public long WeekTokens { get; set; }
    public long TotalTokens { get; set; }
    public long SessionInput { get; set; }
    public long SessionOutput { get; set; }
    public long SessionCacheRead { get; set; }
    public long SessionCacheWrite { get; set; }
    public string TopModel { get; set; } = "";
    public string LastBilled { get; set; } = "";
    public DateTime FetchedAt { get; set; } = DateTime.MinValue;
}

/// <summary>
/// Claude usage for the Claude Code install on this PC.
/// Prefers the official OAuth usage endpoint - the exact numbers Claude Code's /usage panel
/// shows - using the token Claude Code stored (Windows install, WSL install, or a token pasted
/// in Settings). When no usable token exists it falls back to the real token counts recorded in
/// ~/.claude/projects/**/*.jsonl, read locally and never uploaded.
/// </summary>
public sealed class ClaudeUsage
{
    private static ClaudeUsage? _instance;
    public static ClaudeUsage I => _instance ??= new ClaudeUsage();

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private const string OAuthClientId = "9d1c250a-e61b-44d9-88ed-5944d1962f5e";

    private readonly string _home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private readonly string _cacheDir = Path.Combine(
        Endbar.Core.AppPaths.DataDir);

    private DateTime _lastScan = DateTime.MinValue;
    private DateTime _lastApiTry = DateTime.MinValue;
    private bool _scanning;

    public ClaudeUsageSnapshot Snapshot { get; private set; } = new();
    public event Action? Changed;

    private string ProjectsDir => Path.Combine(_home, ".claude", "projects");
    private string CredentialsPath => Path.Combine(_home, ".claude", ".credentials.json");
    private string ClaudeJsonPath => Path.Combine(_home, ".claude.json");
    private string CachePath => Path.Combine(_cacheDir, "claude-usage-cache.json");

    private sealed class UsageBucket
    {
        public long At { get; set; }
        public string Model { get; set; } = "";
        public long Input { get; set; }
        public long Output { get; set; }
        public long CacheRead { get; set; }
        public long CacheWrite { get; set; }
        /// <summary>Cache reads count at about a tenth of an input token.</summary>
        public long Tokens => Input + Output + CacheWrite + (long)(CacheRead * 0.1);
    }

    private sealed class ScanCache
    {
        public Dictionary<string, long> Offsets { get; set; } = new();
        public List<UsageBucket> Buckets { get; set; } = new();
        public string Plan { get; set; } = "Claude Max";
        public string Account { get; set; } = "";
    }

    private ScanCache _cache = new();

    private readonly record struct ApiUsage(bool IsFromApi, double Session, double Weekly,
        DateTimeOffset? SessionReset, DateTimeOffset? WeeklyReset, DateTime FetchedAt);

    /// <summary>Last official reading. Kept through throttled or failed requests.</summary>
    private ApiUsage _lastApi;
    private bool _hasToken;

    public ClaudeUsage()
    {
        LoadCache();
    }

    public void Poll(bool force = false)
    {
        if (_scanning) return;
        if (!force && DateTime.UtcNow - _lastScan < TimeSpan.FromSeconds(90)) return;
        _lastScan = DateTime.UtcNow;
        _scanning = true;
        _ = Task.Run(() =>
        {
            try
            {
                ReadAccount();
                var api = FetchApiUsage();
                ScanHistory();
                if (api.IsFromApi) _lastApi = api;
                Publish(CurrentWindows(_lastApi, DateTimeOffset.UtcNow));
            }
            catch (Exception ex)
            {
                Snapshot.Error = ex.Message;
            }
            finally { _scanning = false; }
        });
    }

    // ---------------------------------------------------------------- account

    private void ReadAccount()
    {
        try
        {
            if (!File.Exists(ClaudeJsonPath)) return;
            var root = JsonNode.Parse(File.ReadAllText(ClaudeJsonPath)) as JsonObject;
            var acct = root?["oauthAccount"] as JsonObject;
            if (acct is null) return;
            var org = acct["organizationType"]?.GetValue<string>() ?? "";
            var tier = "";
            foreach (var node in acct)
            {
                if (!node.Key.Contains("Tier", StringComparison.OrdinalIgnoreCase) &&
                    !node.Key.Contains("seat", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    if (node.Value is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0) tier = s;
                }
                catch { }
            }
            _cache.Plan = org switch
            {
                "claude_max" => tier.Contains("20x", StringComparison.OrdinalIgnoreCase) ? "Claude Max 20x"
                    : tier.Contains("5x", StringComparison.OrdinalIgnoreCase) ? "Claude Max 5x" : "Claude Max",
                "claude_pro" => "Claude Pro",
                "claude_team" => "Claude Team",
                "claude_enterprise" => "Claude Enterprise",
                _ => string.IsNullOrWhiteSpace(org) ? _cache.Plan : org.Replace('_', ' ')
            };
            _cache.Account = acct["displayName"]?.GetValue<string>() ??
                             acct["emailAddress"]?.GetValue<string>() ?? "";
            var created = acct["subscriptionCreatedAt"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(created) && DateTimeOffset.TryParse(created, out var sub))
            {
                var next = sub;
                var now = DateTimeOffset.Now;
                while (next < now) next = next.AddMonths(1);
                _lastBilled = next.ToString("MMM d");
            }
        }
        catch { }
    }

    private string _lastBilled = "";

    // ------------------------------------------------------------- official api

    private ApiUsage FetchApiUsage()
    {
        if (DateTime.UtcNow - _lastApiTry < TimeSpan.FromSeconds(45)) return default;
        _lastApiTry = DateTime.UtcNow;
        try
        {
            var (token, refresh, source) = FindToken();
            _hasToken = !string.IsNullOrWhiteSpace(token);
            if (string.IsNullOrWhiteSpace(token))
            {
                _lastApi = default; // signed out: the old account's numbers no longer apply
                return default;
            }
            var usage = RequestUsage(token).GetAwaiter().GetResult();
            // renew only when the stored token has really expired (not on network hiccups),
            // so the refresh token isn't rotated more often than Claude Code itself would
            if (usage is null && !string.IsNullOrWhiteSpace(refresh) && RefreshAllowed() &&
                (source != "windows" || StoredTokenExpired()))
            {
                var fresh = RefreshToken(refresh, source).GetAwaiter().GetResult();
                if (!string.IsNullOrWhiteSpace(fresh)) usage = RequestUsage(fresh).GetAwaiter().GetResult();
            }
            if (usage is null) return default;
            return usage.Value;
        }
        catch { return default; }
    }

    /// <summary>A kept reading whose window has since reset starts again from zero.</summary>
    private static ApiUsage CurrentWindows(ApiUsage api, DateTimeOffset now)
    {
        if (api.SessionReset <= now) api = api with { Session = 0, SessionReset = null };
        if (api.WeeklyReset <= now) api = api with { Weekly = 0, WeeklyReset = null };
        return api;
    }

    private static bool StoredTokenExpired()
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", ".credentials.json");
            var oauth = (JsonNode.Parse(File.ReadAllText(path)) as JsonObject)?["claudeAiOauth"] as JsonObject;
            if (oauth?["expiresAt"] is not JsonValue v) return true;
            var at = DateTimeOffset.FromUnixTimeMilliseconds((long)v.GetValue<double>());
            return at <= DateTimeOffset.UtcNow.AddMinutes(2);
        }
        catch { return true; }
    }

    private static bool RefreshAllowed()
    {
        try
        {
            return SettingsStore.Current.Accounts.TryGetValue("claude", out var map) &&
                   map.TryGetValue("autoRefresh", out var raw) && raw == "1";
        }
        catch { return false; }
    }

    private (string? token, string? refresh, string source) FindToken()
    {
        // Claude Code itself accepts CLAUDE_CODE_OAUTH_TOKEN, so honour it first.
        var env = Environment.GetEnvironmentVariable("CLAUDE_CODE_OAUTH_TOKEN");
        if (!string.IsNullOrWhiteSpace(env) && env.StartsWith("sk-ant-", StringComparison.Ordinal))
            return (env, null, "env");
        try
        {
            if (SettingsStore.Current.Accounts.TryGetValue("claude", out var map))
            {
                foreach (var field in new[] { "key", "oauthToken", "token" })
                {
                    if (map.TryGetValue(field, out var pasted) &&
                        pasted.StartsWith("sk-ant-", StringComparison.Ordinal))
                        return (pasted, null, "settings");
                }
            }
        }
        catch { }
        var win = ReadCredentialFile(CredentialsPath);
        if (!string.IsNullOrWhiteSpace(win.token)) return (win.token, win.refresh, "windows");
        var wsl = ReadCredentialFileFromWsl();
        if (!string.IsNullOrWhiteSpace(wsl.token)) return (wsl.token, wsl.refresh, "wsl");
        return (null, null, "");
    }

    private static (string? token, string? refresh) ReadCredentialFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return (null, null);
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            var oauth = root?["claudeAiOauth"] as JsonObject;
            var token = oauth?["accessToken"]?.GetValue<string>();
            var refresh = oauth?["refreshToken"]?.GetValue<string>();
            return (string.IsNullOrWhiteSpace(token) ? null : token,
                    string.IsNullOrWhiteSpace(refresh) ? null : refresh);
        }
        catch { return (null, null); }
    }

    private static (string? token, string? refresh) ReadCredentialFileFromWsl()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("wsl.exe",
                "-e bash -lc \"cat $HOME/.claude/.credentials.json 2>/dev/null\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = System.Diagnostics.Process.Start(psi);
            if (proc is null) return (null, null);
            var output = proc.StandardOutput.ReadToEnd();
            if (!proc.WaitForExit(8000)) { try { proc.Kill(); } catch { } return (null, null); }
            if (!output.Contains("accessToken", StringComparison.Ordinal)) return (null, null);
            var root = JsonNode.Parse(output) as JsonObject;
            var oauth = root?["claudeAiOauth"] as JsonObject;
            var token = oauth?["accessToken"]?.GetValue<string>();
            var refresh = oauth?["refreshToken"]?.GetValue<string>();
            return (string.IsNullOrWhiteSpace(token) ? null : token,
                    string.IsNullOrWhiteSpace(refresh) ? null : refresh);
        }
        catch { return (null, null); }
    }

    private static async Task<ApiUsage?> RequestUsage(string token)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/api/oauth/usage");
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
            req.Headers.TryAddWithoutValidation("anthropic-beta", "oauth-2025-04-20");
            req.Headers.TryAddWithoutValidation("User-Agent", "claude-code/2.1.198");
            req.Headers.TryAddWithoutValidation("Accept", "application/json");
            using var res = await Http.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            var json = await res.Content.ReadAsStringAsync();
            var root = JsonNode.Parse(json) as JsonObject;
            if (root is null) return null;

            static double Percent(JsonObject? o)
            {
                if (o?["utilization"] is JsonValue v) { try { return Math.Clamp(v.GetValue<double>(), 0, 100); } catch { } }
                return 0;
            }
            static DateTimeOffset? Reset(JsonObject? o)
            {
                var s = o?["resets_at"]?.GetValue<string>();
                return DateTimeOffset.TryParse(s, out var d) ? d : null;
            }
            var five = root["five_hour"] as JsonObject;
            var seven = root["seven_day"] as JsonObject;
            return new ApiUsage(true, Percent(five), Percent(seven), Reset(five), Reset(seven), DateTime.UtcNow);
        }
        catch { return null; }
    }

    private static async Task<string?> RefreshToken(string refresh, string source)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://console.anthropic.com/v1/oauth/token");
            req.Content = new StringContent(JsonSerializer.Serialize(new
            {
                grant_type = "refresh_token",
                refresh_token = refresh,
                client_id = OAuthClientId
            }), System.Text.Encoding.UTF8, "application/json");
            using var res = await Http.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            var json = await res.Content.ReadAsStringAsync();
            var root = JsonNode.Parse(json) as JsonObject;
            var token = root?["access_token"]?.GetValue<string>();
            var newRefresh = root?["refresh_token"]?.GetValue<string>();
            double expiresIn = 8 * 3600;
            try { if (root?["expires_in"] is JsonValue ev) expiresIn = ev.GetValue<double>(); } catch { }
            if (string.IsNullOrWhiteSpace(token)) return null;
            if (source == "windows")
                WriteWindowsCredentials(token, newRefresh, expiresIn);
            else if (source == "wsl")
                WriteWslCredentials(token, newRefresh);
            return token;
        }
        catch { return null; }
    }

    private static void WriteWindowsCredentials(string token, string? refresh, double expiresIn)
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", ".credentials.json");
            if (!File.Exists(path)) return;
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            if (root is null) return;
            var oauth = root["claudeAiOauth"] as JsonObject ?? new JsonObject();
            oauth["accessToken"] = token;
            if (!string.IsNullOrWhiteSpace(refresh)) oauth["refreshToken"] = refresh;
            oauth["expiresAt"] = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, expiresIn - 60)).ToUnixTimeMilliseconds();
            root["claudeAiOauth"] = oauth;

            // one-time backup of Claude Code's original file, then an atomic replace
            var backup = path + ".endbar-backup";
            if (!File.Exists(backup)) File.Copy(path, backup);
            var tmp = path + ".endbar-tmp";
            File.WriteAllText(tmp, root.ToJsonString());
            File.Move(tmp, path, overwrite: true);
        }
        catch { }
    }

    private static void WriteWslCredentials(string token, string? refresh)
    {
        try
        {
            var payload = JsonSerializer.Serialize(new
            {
                claudeAiOauth = new
                {
                    accessToken = token,
                    refreshToken = refresh,
                    expiresAt = DateTimeOffset.UtcNow.AddHours(8).ToUnixTimeMilliseconds()
                }
            });
            var b64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(payload));
            var psi = new System.Diagnostics.ProcessStartInfo("wsl.exe",
                "-e bash -lc \"echo " + b64 + " \u007c base64 -d > $HOME/.claude/.credentials.json && chmod 600 $HOME/.claude/.credentials.json\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            System.Diagnostics.Process.Start(psi)?.WaitForExit(8000);
        }
        catch { }
    }

    // --------------------------------------------------------------- history

    private void ScanHistory()
    {
        if (!Directory.Exists(ProjectsDir)) return;
        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(-8);
        var files = new List<FileInfo>();
        try
        {
            foreach (var f in new DirectoryInfo(ProjectsDir).EnumerateFiles("*.jsonl", SearchOption.AllDirectories))
            {
                try { if (f.LastWriteTimeUtc >= cutoff) files.Add(f); } catch { }
            }
        }
        catch { }
        files.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));

        var live = new HashSet<string>();
        int scanned = 0;
        foreach (var file in files)
        {
            var key = file.FullName;
            live.Add(key);
            _cache.Offsets.TryGetValue(key, out var offset);
            if (offset > 0 && offset >= file.Length) continue;
            try
            {
                using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                stream.Seek(offset, SeekOrigin.Begin);
                using var reader = new StreamReader(stream);
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    if (++scanned > 400_000) break;
                    if (line.Length < 40 || !line.Contains("\"usage\"", StringComparison.Ordinal)) continue;
                    TryAddLine(line);
                }
                _cache.Offsets[key] = stream.Position;
            }
            catch { }
            if (scanned > 400_000) break;
        }

        foreach (var dead in _cache.Offsets.Keys.Where(k => !live.Contains(k)).ToList()) _cache.Offsets.Remove(dead);
        var prune = new DateTimeOffset(now.AddDays(-14)).ToUnixTimeMilliseconds();
        _cache.Buckets.RemoveAll(b => b.At < prune);
        _cache.Buckets.Sort((a, b) => a.At.CompareTo(b.At));
        SaveCache();
    }

    private void TryAddLine(string line)
    {
        try
        {
            var node = JsonNode.Parse(line) as JsonObject;
            if (node is null) return;
            var ts = node["timestamp"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(ts) || !DateTimeOffset.TryParse(ts, out var at)) return;
            var message = node["message"] as JsonObject;
            var usage = message?["usage"] as JsonObject;
            if (usage is null) return;
            var model = message?["model"]?.GetValue<string>() ?? "claude";
            long Get(string k)
            {
                try { return usage[k] is JsonValue v ? (long)v.GetValue<double>() : 0; } catch { return 0; }
            }
            var bucket = new UsageBucket
            {
                At = at.ToUnixTimeMilliseconds(),
                Model = model,
                Input = Get("input_tokens"),
                Output = Get("output_tokens"),
                CacheRead = Get("cache_read_input_tokens"),
                CacheWrite = Get("cache_creation_input_tokens")
            };
            if (bucket.Tokens <= 0) return;
            _cache.Buckets.Add(bucket);
        }
        catch { }
    }

    // ----------------------------------------------------------------- output

    private void Publish(ApiUsage api)
    {
        // The budgets below are guesses, so the estimate only stands in when there is no token to ask
        // with. Signed in but not answered yet is "unknown" (-1), never a guess shown as a reading.
        bool estimate = !api.IsFromApi && !_hasToken;
        var now = DateTime.Now;
        var weekAgo = now.AddDays(-7);
        var sessionStart = now.AddHours(-5);
        long session = 0, week = 0, total = 0;
        long sIn = 0, sOut = 0, sRead = 0, sWrite = 0;
        var byModel = new Dictionary<string, long>();
        var lastAt = now;
        foreach (var b in _cache.Buckets)
        {
            var at = DateTimeOffset.FromUnixTimeMilliseconds(b.At).LocalDateTime;
            total += b.Tokens;
            lastAt = at;
            if (at >= weekAgo)
            {
                week += b.Tokens;
                byModel[b.Model] = byModel.GetValueOrDefault(b.Model) + b.Tokens;
            }
            if (at >= sessionStart)
            {
                session += b.Tokens;
                sIn += b.Input; sOut += b.Output; sRead += b.CacheRead; sWrite += b.CacheWrite;
            }
        }
        var sessionEnd = (lastAt > sessionStart ? lastAt : now).AddHours(5);
        var top = byModel.OrderByDescending(kv => kv.Value).FirstOrDefault();

        var settings = SettingsStore.Current;
        long sessionBudget = ReadBudget(settings, "claude", "sessionBudget", 80_000_000);
        long weekBudget = ReadBudget(settings, "claude", "weeklyBudget", 250_000_000);

        Snapshot = new ClaudeUsageSnapshot
        {
            Ok = true,
            Source = api.IsFromApi ? "api" : "local",
            Plan = _cache.Plan,
            Account = _cache.Account,
            SessionTokens = session,
            WeekTokens = week,
            TotalTokens = total,
            SessionInput = sIn,
            SessionOutput = sOut,
            SessionCacheRead = sRead,
            SessionCacheWrite = sWrite,
            SessionPercent = api.IsFromApi ? api.Session
                : !estimate ? -1 : (sessionBudget > 0 ? Math.Clamp(session * 100.0 / sessionBudget, 0, 100) : 0),
            WeeklyPercent = api.IsFromApi ? api.Weekly
                : !estimate ? -1 : (weekBudget > 0 ? Math.Clamp(week * 100.0 / weekBudget, 0, 100) : 0),
            SessionReset = api.IsFromApi ? api.SessionReset : estimate ? new DateTimeOffset(sessionEnd) : null,
            WeeklyReset = api.IsFromApi ? api.WeeklyReset : estimate ? WeekReset(now) : null,
            TopModel = PrettyModel(top.Key ?? ""),
            LastBilled = _lastBilled,
            FetchedAt = api.IsFromApi ? api.FetchedAt : DateTime.UtcNow
        };
        Changed?.Invoke();
    }

    private static long ReadBudget(AppSettings settings, string service, string key, long fallback)
    {
        try
        {
            if (settings.Accounts.TryGetValue(service, out var map) && map.TryGetValue(key, out var raw) &&
                long.TryParse(raw, out var value) && value > 0) return value;
        }
        catch { }
        return fallback;
    }

    private static DateTimeOffset WeekReset(DateTime now)
    {
        var days = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
        if (days == 0) days = 7;
        return new DateTimeOffset(now.Date.AddDays(days));
    }

    public static string PrettyModel(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return "";
        var s = id.Replace("claude-", "", StringComparison.OrdinalIgnoreCase);
        var parts = s.Split('-', StringSplitOptions.RemoveEmptyEntries).ToList();
        var numbers = new List<string>();
        while (parts.Count > 1 && parts[^1].Length <= 2 && parts[^1].All(char.IsDigit))
        {
            numbers.Insert(0, parts[^1]);
            parts.RemoveAt(parts.Count - 1);
        }
        var name = Title(string.Join('-', parts));
        var version = string.Join('.', numbers);
        return "Claude " + name + (version.Length > 0 ? " " + version : "");
    }

    private static string Title(string s) =>
        string.Join(' ', s.Split('-', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Length <= 2 ? w.ToUpperInvariant() : char.ToUpperInvariant(w[0]) + w[1..]));

    private void LoadCache()
    {
        try
        {
            if (!File.Exists(CachePath)) return;
            _cache = JsonSerializer.Deserialize<ScanCache>(File.ReadAllText(CachePath)) ?? new ScanCache();
        }
        catch { _cache = new ScanCache(); }
    }

    private void SaveCache()
    {
        try
        {
            Directory.CreateDirectory(_cacheDir);
            File.WriteAllText(CachePath, JsonSerializer.Serialize(_cache));
        }
        catch { }
    }
}


