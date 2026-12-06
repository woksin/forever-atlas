using System.Text.RegularExpressions;

namespace ForeverAtlas.Settings.Updates.Checking;

/// <summary>SemVer precedence for app builds and public tags. Historical alpha-v tags wrap the app version.</summary>
internal sealed partial class ReleaseVersion(Version core, string[] prerelease)
{
    public bool IsPrerelease => prerelease.Length != 0;

    public static ReleaseVersion? Parse(string? value)
    {
        if (value is null || value.Length > 128) return null;
        var match = Pattern().Match(value);
        if (!match.Success || !Version.TryParse(match.Groups["core"].Value, out var version)) return null;
        var identifiers = match.Groups["pre"].Success ? match.Groups["pre"].Value.Split('.') : [];
        if (identifiers.Any(id => id.Length > 1 && id[0] == '0' && IsNumeric(id))) return null;
        return new(version, identifiers);
    }

    public int CompareTo(ReleaseVersion other)
    {
        var coreOrder = core.CompareTo(other.Core);
        if (coreOrder != 0) return coreOrder;
        if (!IsPrerelease || !other.IsPrerelease) return other.IsPrerelease.CompareTo(IsPrerelease);
        for (var index = 0; index < Math.Min(prerelease.Length, other.Identifiers.Length); index++)
        {
            var order = CompareIdentifier(prerelease[index], other.Identifiers[index]);
            if (order != 0) return order;
        }
        return prerelease.Length.CompareTo(other.Identifiers.Length);
    }

    Version Core => core;
    string[] Identifiers => prerelease;

    static int CompareIdentifier(string left, string right)
    {
        var leftNumeric = IsNumeric(left);
        var rightNumeric = IsNumeric(right);
        if (leftNumeric != rightNumeric) return rightNumeric.CompareTo(leftNumeric);
        if (leftNumeric && left.Length != right.Length) return left.Length.CompareTo(right.Length);
        return string.CompareOrdinal(left, right);
    }

    static bool IsNumeric(string identifier) => identifier.All(char.IsAsciiDigit);

    [GeneratedRegex(@"\A(?:(?:alpha-|beta-)?v)?(?<core>(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*))(?:-(?<pre>[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*))?(?:\+[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
