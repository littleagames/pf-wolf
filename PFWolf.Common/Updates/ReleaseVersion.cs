using System.Globalization;
using PFWolf.Loaders;

namespace PFWolf.Updates;

/// <summary>
/// A PFWolf release's version with what its tag says after the numbers ("v1.0.0-rc.2": 1.0.0,
/// "rc.2"), so a pre-release comes before the release it leads to. (VersionRange, for modinfo's
/// pfwolf, goes by the numbers alone.)
/// </summary>
public sealed record ReleaseVersion(Version Numbers, string Suffix = "") : IComparable<ReleaseVersion>
{
    /// <summary>"v0.9.5-beta", "0.9.5" or "0.9.5+commit"; null for anything else</summary>
    public static ReleaseVersion? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || VersionRange.ParseVersion(text) is not { } numbers)
            return null;
        text = text.Trim();
        var plus = text.IndexOf('+');
        if (plus >= 0)
            text = text[..plus];
        var dash = text.IndexOf('-');
        return new ReleaseVersion(numbers, dash < 0 ? "" : text[(dash + 1)..]);
    }

    /// <summary>Whether it's a pre-release: its tag says so, or it's from before 1.0</summary>
    public bool IsPreRelease => Suffix.Length > 0 || Numbers.Major == 0;

    public int CompareTo(ReleaseVersion? other)
    {
        if (other == null)
            return 1;
        var numbers = Numbers.CompareTo(other.Numbers);
        if (numbers != 0)
            return numbers;
        if (Suffix.Length == 0 || other.Suffix.Length == 0)
            return other.Suffix.Length.CompareTo(Suffix.Length);     // none is the release itself, the later

        // As semantic versions: part by part, numbers as numbers and before words
        var (mine, theirs) = (Suffix.Split('.'), other.Suffix.Split('.'));
        for (int i = 0; i < Math.Min(mine.Length, theirs.Length); i++)
        {
            bool isNumber = int.TryParse(mine[i], NumberStyles.None, CultureInfo.InvariantCulture, out var a);
            bool otherIsNumber = int.TryParse(theirs[i], NumberStyles.None, CultureInfo.InvariantCulture, out var b);
            var part = isNumber && otherIsNumber ? a.CompareTo(b)
                : isNumber != otherIsNumber ? (isNumber ? -1 : 1)
                : string.Compare(mine[i], theirs[i], StringComparison.OrdinalIgnoreCase);
            if (part != 0)
                return part;
        }
        return mine.Length.CompareTo(theirs.Length);
    }

    /// <summary>"0.9.5-beta"</summary>
    public override string ToString() => Suffix.Length == 0 ? VersionRange.Format(Numbers) : $"{VersionRange.Format(Numbers)}-{Suffix}";
}
