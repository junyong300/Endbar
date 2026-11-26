using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace Endbar.Core.Accounts;

public sealed record AntigravityQuota(string Id, string Group, string Label, double RemainingPercent, DateTimeOffset? ResetAt);
public sealed record AntigravitySnapshot(IReadOnlyList<AntigravityQuota> Rows, string Status, DateTimeOffset? FetchedAt);

/// <summary>Reads the official CLI's non-interactive /usage report using its existing sign-in.</summary>
public sealed class AntigravityUsage
{
    public static AntigravityUsage I { get; } = new();
    private readonly object _gate = new();
    private DateTimeOffset _next;
    private bool _running;
    private volatile AntigravitySnapshot _snapshot = new([], "Checking Antigravity CLI…", null);
    public AntigravitySnapshot Snapshot => _snapshot;

    public void Poll(bool force = false)
    {
        lock (_gate)
        {
            if (_running || (!force && DateTimeOffset.UtcNow < _next)) return;
            _running = true;
        }
        _ = Task.Run(async () =>
        {
            try { _snapshot = await ReadAsync(); }
            catch (OperationCanceledException) { _snapshot = new([], "Antigravity CLI timed out. Sign in with agy in a terminal, then refresh.", null); }
            catch (Exception) { _snapshot = new([], "Could not read Antigravity quota. Run agy in a terminal to check your sign-in, then refresh.", null); }
            finally { lock (_gate) { _next = DateTimeOffset.UtcNow.AddMinutes(5); _running = false; } }
        });
    }

    /// <summary>Executable name differs per OS; macOS installs the CLI without a suffix.</summary>
    private static string CliFile => OperatingSystem.IsWindows() ? "agy.exe" : "agy";

    public static string? FindCli()
    {
        if (OperatingSystem.IsWindows())
        {
            var installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "agy", "bin", "agy.exe");
            if (File.Exists(installed)) return installed;
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var known in new[]
                     {
                         "/opt/homebrew/bin/agy",
                         "/usr/local/bin/agy",
                         Path.Combine(home, ".local", "bin", "agy")
                     })
            {
                if (File.Exists(known)) return known;
            }
        }
        foreach (var entry in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            var dir = entry.Trim().Trim('"');
            if (!Path.IsPathFullyQualified(dir)) continue;
            var path = Path.Combine(dir, CliFile);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    private static async Task<AntigravitySnapshot> ReadAsync()
    {
        var cli = FindCli();
        if (cli is null) return new([], "Antigravity CLI not installed. Install agy, sign in, then refresh.", null);
        var dir = Directory.CreateTempSubdirectory("endbar-agy-");
        try
        {
            var versionText = System.Text.Encoding.UTF8.GetString(await RunAsync(cli, dir, ["--version"], 5)).Trim();
            if (!Version.TryParse(versionText.Split('-', '+')[0], out var version) || version < new Version(1, 1, 11))
                return new([], "Update Antigravity CLI to use its quota report (agy 1.1.11 or newer).", null);
            using var report = JsonDocument.Parse(await RunAsync(cli, dir,
                ["-p", "/usage", "--output-format", "json", "--log-file", Path.Combine(dir.FullName, "agy.log")], 35));
            return Parse(report.RootElement);
        }
        finally { try { dir.Delete(recursive: true); } catch { } }
    }

    private static async Task<byte[]> RunAsync(string cli, DirectoryInfo dir, string[] args, int timeoutSeconds)
    {
        var start = new ProcessStartInfo(cli)
        {
            WorkingDirectory = dir.FullName, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        start.Environment["AGY_CLI_DISABLE_AUTO_UPDATE"] = "true";
        // Do not launch browser sign-in on a background refresh. The explicit terminal flow owns login.
        start.Environment["BROWSER"] = Path.Combine(dir.FullName, "no-browser.exe");
        using var proc = Process.Start(start) ?? throw new InvalidOperationException();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try
        {
            proc.StandardInput.Close();
            var error = proc.StandardError.BaseStream.CopyToAsync(Stream.Null, timeout.Token);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            while ((read = await proc.StandardOutput.BaseStream.ReadAsync(buffer, timeout.Token)) > 0)
            {
                if (output.Length + read > 1024 * 1024) throw new InvalidDataException();
                output.Write(buffer, 0, read);
            }
            await proc.WaitForExitAsync(timeout.Token);
            await error;
            if (proc.ExitCode != 0) throw new InvalidDataException();
            return output.ToArray();
        }
        finally
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
        }
    }

    internal static AntigravitySnapshot Parse(JsonElement report)
    {
        if (Text(report, "status") != "SUCCESS" || !report.TryGetProperty("command", out var cmd) || Text(cmd, "name") != "usage" ||
            !cmd.TryGetProperty("data", out var data) || !data.TryGetProperty("groups", out var groups) || groups.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException();
        var rows = new List<AntigravityQuota>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups.EnumerateArray())
        {
            var name = Text(group, "name");
            if (name.Length == 0 || !group.TryGetProperty("buckets", out var buckets) || buckets.ValueKind != JsonValueKind.Array) continue;
            foreach (var bucket in buckets.EnumerateArray())
            {
                var id = Text(bucket, "id");
                var label = Text(bucket, "name");
                if (id.Length == 0 || label.Length == 0 || !bucket.TryGetProperty("remaining_fraction", out var value) ||
                    value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var fraction) || !double.IsFinite(fraction) || fraction < 0 || fraction > 1) continue;
                if (!seen.Add(id)) throw new InvalidDataException();
                DateTimeOffset? reset = DateTimeOffset.TryParse(Text(bucket, "reset_time"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time : null;
                rows.Add(new(id, name, label, fraction * 100, reset));
            }
        }
        return rows.Count == 0 ? new([], "Antigravity returned no measurable quota.", null) : new(rows.AsReadOnly(), "Live · Antigravity CLI", DateTimeOffset.UtcNow);
    }

    private static string Text(JsonElement obj, string key) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() ?? "" : "";
}
