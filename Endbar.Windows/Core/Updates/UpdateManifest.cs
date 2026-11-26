using System.IO;
using System.Text.Json;

namespace Endbar.Core.Updates;

public sealed record UpdateAsset(string Platform, string Url, long SizeBytes, string Sha256);

public sealed record UpdateRelease(
    AppVersion Version,
    string Title,
    IReadOnlyList<string> Notes,
    IReadOnlyList<UpdateAsset> Assets,
    DateTimeOffset? PublishedAt)
{
    /// <summary>Asset for this machine, or null when the release does not ship this platform.</summary>
    public UpdateAsset? AssetFor(string platform) =>
        Assets.FirstOrDefault(a => string.Equals(a.Platform, platform, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// The file published next to a build (<c>latest.json</c>). One release, or a list, so the app can
/// also show the notes of earlier versions.
/// </summary>
public sealed class UpdateManifest
{
    public IReadOnlyList<UpdateRelease> Releases { get; init; } = Array.Empty<UpdateRelease>();

    public UpdateRelease? Latest => Releases.Count == 0
        ? null
        : Releases.OrderByDescending(r => r.Version).First();

    public static UpdateManifest Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("empty manifest");
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Accept either a single release object or { "releases": [...] }.
        var releases = new List<UpdateRelease>();
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray()) AddRelease(item, releases);
        }
        else if (root.TryGetProperty("releases", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in list.EnumerateArray()) AddRelease(item, releases);
        }
        else
        {
            AddRelease(root, releases);
        }

        if (releases.Count == 0) throw new InvalidDataException("manifest has no releases");
        return new UpdateManifest { Releases = releases };
    }

    private static void AddRelease(JsonElement element, List<UpdateRelease> into)
    {
        if (element.ValueKind != JsonValueKind.Object) return;

        var versionText = Text(element, "version") ?? Text(element, "tag") ?? Text(element, "name");
        if (string.IsNullOrWhiteSpace(versionText)) return;
        var version = AppVersion.Parse(versionText);

        var notes = new List<string>();
        if (element.TryGetProperty("notes", out var notesElement))
        {
            if (notesElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var line in notesElement.EnumerateArray())
                {
                    if (line.ValueKind == JsonValueKind.String && line.GetString() is { Length: > 0 } text) notes.Add(text);
                }
            }
            else if (notesElement.ValueKind == JsonValueKind.String && notesElement.GetString() is { Length: > 0 } blob)
            {
                notes.AddRange(blob.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
        }

        var assets = new List<UpdateAsset>();
        if (element.TryGetProperty("assets", out var assetsElement) && assetsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assetsElement.EnumerateArray())
            {
                var platform = Text(asset, "platform");
                var url = Text(asset, "url");
                if (string.IsNullOrWhiteSpace(platform) || string.IsNullOrWhiteSpace(url)) continue;
                long size = 0;
                if (asset.TryGetProperty("size", out var sizeElement) && sizeElement.ValueKind == JsonValueKind.Number)
                    sizeElement.TryGetInt64(out size);
                assets.Add(new UpdateAsset(platform, url, size, Text(asset, "sha256") ?? ""));
            }
        }

        DateTimeOffset? published = null;
        var publishedText = Text(element, "publishedAt") ?? Text(element, "published_at");
        if (DateTimeOffset.TryParse(publishedText, out var parsed)) published = parsed;

        into.Add(new UpdateRelease(version, Text(element, "title") ?? $"Endbar {version}", notes, assets, published));
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}

