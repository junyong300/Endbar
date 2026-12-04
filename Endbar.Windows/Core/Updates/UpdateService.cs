using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;

namespace Endbar.Core.Updates;

public enum UpdateState
{
    Unknown,
    Checking,
    UpToDate,
    Available,
    Downloading,
    ReadyToInstall,
    Failed
}

/// <summary>
/// Checks a published <c>latest.json</c>, downloads the asset for this machine and hands the
/// swap to a small script that runs after Endbar quits.
/// </summary>
public sealed class UpdateService
{
    private static UpdateService? _instance;
    public static UpdateService I => _instance ??= new UpdateService();

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private Uri? _manifestUri;

    public AppVersion Current { get; } = ReadCurrentVersion();
    public UpdateState State { get; private set; } = UpdateState.Unknown;
    public UpdateRelease? Latest { get; private set; }
    public UpdateRelease? Available { get; private set; }
    public IReadOnlyList<UpdateRelease> Releases { get; private set; } = Array.Empty<UpdateRelease>();
    public string? Error { get; private set; }
    public string? DownloadedPath { get; private set; }
    public double DownloadProgress { get; private set; }

    public event Action? Changed;

    /// <summary>Platform key used in the manifest ("windows" or "macos").</summary>
    public static string PlatformKey =>
        OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";

    private static AppVersion ReadCurrentVersion()
    {
        try
        {
            var assembly = typeof(UpdateService).Assembly;
            var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informational)) return AppVersion.Parse(informational);
            var version = assembly.GetName().Version;
            if (version is not null) return new AppVersion(version.Major, version.Minor, version.Build);
        }
        catch { }
        return new AppVersion(0, 1, 0);
    }

    /// <summary>Where the manifest lives: a user override, embedded release URL, or adjacent local file.</summary>
    private static string? ManifestSource
    {
        get
        {
            var configured = SettingsStore.Current.UpdateManifestUrl;
            if (!string.IsNullOrWhiteSpace(configured)) return configured.Trim();
            var embedded = typeof(UpdateService).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute => attribute.Key == "EndbarUpdateManifestUrl")?.Value;
            if (!string.IsNullOrWhiteSpace(embedded)) return embedded.Trim();
            var local = Path.Combine(AppContext.BaseDirectory, "latest.json");
            return File.Exists(local) ? local : null;
        }
    }

    public void Check(bool force = false)
    {
        if (State == UpdateState.Checking || State == UpdateState.Downloading) return;
        var source = ManifestSource;
        if (source is null)
        {
            // Nothing configured yet: report honestly instead of claiming "up to date".
            State = UpdateState.Unknown;
            Error = "No update source configured.";
            Changed?.Invoke();
            return;
        }
        _ = CheckAsync(source, force);
    }

    private async Task CheckAsync(string source, bool force)
    {
        State = UpdateState.Checking;
        Error = null;
        Changed?.Invoke();
        try
        {
            string json;
            if (Uri.TryCreate(source, UriKind.Absolute, out var sourceUri) && IsHttp(sourceUri))
            {
                _manifestUri = sourceUri;
                json = await Http.GetStringAsync(sourceUri);
            }
            else
            {
                var path = Path.GetFullPath(source);
                _manifestUri = new Uri(path);
                json = await File.ReadAllTextAsync(path);
            }

            var manifest = UpdateManifest.Parse(json);
            Releases = manifest.Releases.OrderByDescending(r => r.Version).ToList();
            Latest = manifest.Latest;
            Available = Latest is not null && Latest.Version > Current ? Latest : null;

            State = Available is not null ? UpdateState.Available : UpdateState.UpToDate;
            if (Available is null) DownloadedPath = null;
        }
        catch (Exception ex)
        {
            State = UpdateState.Failed;
            Error = ex.Message;
        }
        Changed?.Invoke();
    }

    /// <summary>Downloads the asset for this platform and verifies its checksum when published.</summary>
    public async Task<bool> DownloadAsync()
    {
        var asset = Available?.AssetFor(PlatformKey);
        if (asset is null)
        {
            Error = "This release does not include a " + PlatformKey + " build.";
            State = UpdateState.Failed;
            Changed?.Invoke();
            return false;
        }

        try
        {
            State = UpdateState.Downloading;
            DownloadProgress = 0;
            Changed?.Invoke();

            var directory = Path.Combine(AppPaths.DataDir, "updates");
            Directory.CreateDirectory(directory);
            var assetUri = ResolveAssetUri(asset.Url);
            var fileName = assetUri.IsFile
                ? Path.GetFileName(assetUri.LocalPath)
                : Path.GetFileName(assetUri.AbsolutePath);
            var target = Path.Combine(directory, string.IsNullOrWhiteSpace(fileName) ? "endbar-update.zip" : fileName);

            using var response = assetUri.IsFile
                ? null
                : await Http.GetAsync(assetUri, HttpCompletionOption.ResponseHeadersRead);
            response?.EnsureSuccessStatusCode();
            await using (var stream = assetUri.IsFile
                ? File.OpenRead(assetUri.LocalPath)
                : await response!.Content.ReadAsStreamAsync())
            {
                var total = response?.Content.Headers.ContentLength ?? asset.SizeBytes;
                await using var file = File.Create(target);
                var buffer = new byte[81920];
                long copied = 0;
                int read;
                while ((read = await stream.ReadAsync(buffer)) > 0)
                {
                    await file.WriteAsync(buffer.AsMemory(0, read));
                    copied += read;
                    if (total > 0)
                    {
                        DownloadProgress = Math.Clamp(copied * 100.0 / total, 0, 100);
                        Changed?.Invoke();
                    }
                }
            }

            if (asset.Sha256.Length > 0)
            {
                var actual = await Sha256Async(target);
                if (!actual.Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Downloaded file does not match the published checksum.");
            }

            DownloadedPath = target;
            State = UpdateState.ReadyToInstall;
            Changed?.Invoke();
            return true;
        }
        catch (Exception ex)
        {
            State = UpdateState.Failed;
            Error = ex.Message;
            Changed?.Invoke();
            return false;
        }
    }

    private Uri ResolveAssetUri(string assetUrl)
    {
        if (Uri.TryCreate(assetUrl, UriKind.Absolute, out var absolute))
        {
            if (absolute.IsFile || IsHttp(absolute)) return absolute;
            throw new InvalidDataException("Update asset uses an unsupported URL scheme.");
        }
        if (_manifestUri is null) throw new InvalidDataException("Update manifest location is unknown.");
        return new Uri(_manifestUri, assetUrl);
    }

    private static bool IsHttp(Uri uri) =>
        uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
        uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Starts the swap and quits. A detached script waits for this process to exit, replaces the
    /// installed files and relaunches, because the running binary cannot overwrite itself.
    /// </summary>
    public bool ApplyAndRestart()
    {
        if (DownloadedPath is null || !File.Exists(DownloadedPath))
        {
            Error = "Nothing has been downloaded yet.";
            State = UpdateState.Failed;
            Changed?.Invoke();
            return false;
        }

        try
        {
            if (OperatingSystem.IsWindows()) return ApplyWindows(DownloadedPath);
            if (OperatingSystem.IsMacOS()) return ApplyMac(DownloadedPath);
            Error = "Updates are not implemented for this platform.";
            return false;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            State = UpdateState.Failed;
            Changed?.Invoke();
            return false;
        }
    }

    private bool ApplyWindows(string archive)
    {
        var install = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        var stage = Path.Combine(AppPaths.DataDir, "updates", "staged");
        if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        System.IO.Compression.ZipFile.ExtractToDirectory(archive, stage);
        var payload = ResolvePayload(stage);

        var script = Path.Combine(AppPaths.DataDir, "updates", "apply-update.cmd");
        var log = Path.Combine(AppPaths.DataDir, "updates", "apply-update.log");
        File.WriteAllText(script, $"""
            @echo off
            rem Written by Endbar: waits for it to exit, copies the new build in, starts it again.
            setlocal
            timeout /t 2 /nobreak >nul
            taskkill /im endbar.exe /f >nul 2>&1
            robocopy "{payload}" "{install}" /MIR /R:3 /W:1 /NFL /NDL /NJH /NJS /NP > "{log}" 2>&1
            start "" "{Path.Combine(install, "endbar.exe")}"
            del "%~f0"
            """);

        Process.Start(new ProcessStartInfo(script) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden });
        return true;
    }

    private bool ApplyMac(string archive)
    {
        var bundle = FindAppBundle(Environment.ProcessPath);
        var script = Path.Combine(AppPaths.DataDir, "updates", "apply-update.sh");
        var stage = Path.Combine(AppPaths.DataDir, "updates", "staged");
        if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);

        File.WriteAllText(script, $"""
            #!/bin/bash
            # Written by Endbar: waits for it to quit, swaps the app bundle, reopens it.
            sleep 2
            osascript -e 'quit app "Endbar"' >/dev/null 2>&1
            sleep 1
            rm -rf "{stage}"
            mkdir -p "{stage}"
            /usr/bin/ditto -x -k "{archive}" "{stage}"
            ARCH=$(/usr/bin/uname -m)
            if [ "$ARCH" = "arm64" ]; then
                NEWAPP=$(/usr/bin/find "{stage}" -maxdepth 2 -name "Endbar.app" -type d | head -n 1)
            else
                NEWAPP=$(/usr/bin/find "{stage}" -maxdepth 2 -name "Endbar-x64.app" -type d | head -n 1)
            fi
            if [ -z "$NEWAPP" ]; then
                NEWAPP=$(/usr/bin/find "{stage}" -maxdepth 2 -name "*.app" -type d | head -n 1)
            fi
            if [ -n "$NEWAPP" ] && [ -n "{bundle}" ]; then
                /bin/rm -rf "{bundle}"
                /bin/cp -R "$NEWAPP" "{bundle}"
                /usr/bin/xattr -dr com.apple.quarantine "{bundle}" 2>/dev/null
                /usr/bin/codesign --force --deep --sign - "{bundle}" 2>/dev/null || true
                /usr/bin/open "{bundle}"
            fi
            rm -f "$0"
            """);
        Process.Start(new ProcessStartInfo("/bin/bash") { ArgumentList = { script }, UseShellExecute = false });
        return true;
    }

    /// <summary>Zips often wrap the build in a single folder; find the one with the exe.</summary>
    private static string ResolvePayload(string stage)
    {
        if (File.Exists(Path.Combine(stage, "endbar.exe"))) return stage;
        foreach (var directory in Directory.GetDirectories(stage))
        {
            if (File.Exists(Path.Combine(directory, "endbar.exe"))) return directory;
        }
        return stage;
    }

    private static string FindAppBundle(string? executable)
    {
        var path = executable ?? "";
        var index = path.IndexOf(".app/", StringComparison.OrdinalIgnoreCase);
        return index > 0 ? path[..(index + 4)] : "";
    }

    private static async Task<string> Sha256Async(string path)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream);
        return Convert.ToHexString(hash);
    }

    /// <summary>Notes the app should show once, when the running version is newer than the last seen one.</summary>
    public UpdateRelease? NotesForCurrentVersion()
    {
        var release = Releases.FirstOrDefault(r => r.Version == Current);
        var seen = SettingsStore.Current.SeenVersion;
        if (release is null)
        {
            return AppVersion.Parse(seen) < Current && Current > new AppVersion(0, 1, 0)
                ? new UpdateRelease(Current, $"Endbar {Current}", Array.Empty<string>(), Array.Empty<UpdateAsset>(), null)
                : null;
        }
        return AppVersion.Parse(seen) < Current ? release : null;
    }

    public void MarkCurrentVersionSeen()
    {
        SettingsStore.Current.SeenVersion = Current.ToString();
        SettingsStore.Save();
        Changed?.Invoke();
    }
}


