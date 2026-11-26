using System.Globalization;

namespace Endbar.Core.Updates;

/// <summary>A dotted version such as 1.4.2 or 1.4.2-beta.3, ordered the way people expect.</summary>
public readonly record struct AppVersion(int Major, int Minor, int Patch, string PreRelease = "")
    : IComparable<AppVersion>
{
    public static AppVersion Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new AppVersion(0, 0, 0);
        var trimmed = text.Trim().TrimStart('v', 'V');
        var dash = trimmed.IndexOf('-');
        var numbers = dash >= 0 ? trimmed[..dash] : trimmed;
        var pre = dash >= 0 ? trimmed[(dash + 1)..] : "";
        var parts = numbers.Split('.');
        int Part(int index) => index < parts.Length &&
            int.TryParse(parts[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
        return new AppVersion(Part(0), Part(1), Part(2), pre);
    }

    public int CompareTo(AppVersion other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0) return major;
        var minor = Minor.CompareTo(other.Minor);
        if (minor != 0) return minor;
        var patch = Patch.CompareTo(other.Patch);
        if (patch != 0) return patch;
        // A release outranks its own pre-releases; otherwise compare labels textually.
        if (PreRelease.Length == 0 && other.PreRelease.Length == 0) return 0;
        if (PreRelease.Length == 0) return 1;
        if (other.PreRelease.Length == 0) return -1;
        return string.CompareOrdinal(PreRelease, other.PreRelease);
    }

    public static bool operator >(AppVersion a, AppVersion b) => a.CompareTo(b) > 0;
    public static bool operator <(AppVersion a, AppVersion b) => a.CompareTo(b) < 0;
    public static bool operator >=(AppVersion a, AppVersion b) => a.CompareTo(b) >= 0;
    public static bool operator <=(AppVersion a, AppVersion b) => a.CompareTo(b) <= 0;

    public override string ToString() => PreRelease.Length == 0
        ? $"{Major}.{Minor}.{Patch}"
        : $"{Major}.{Minor}.{Patch}-{PreRelease}";
}
