using System.Text.RegularExpressions;

namespace ForeverAtlas.Settings.Addons.Report;

/// <summary>
/// Reduces an addon report to values that are safe to store: bounded lists, identifier-shaped names, no text that
/// looks like a path and no account names. The connector already redacts; this is the app's own boundary, because
/// anything on the loopback port can post a report.
/// </summary>
public static partial class AddonReportSanitizer
{
    public const int MaximumAddons = 300;
    public const int MaximumNames = 32;
    public const int MaximumFiles = 64;
    public const int MaximumInterfaces = 8;
    public const string UnknownAccount = "Unknown account";
    public static readonly string[] TocStatuses = ["read", "missing", "unreadable", "oversized"];

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.\- ]{0,63}$")]
    private static partial Regex FolderName();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
    private static partial Regex VariableName();

    [GeneratedRegex(@"^Account \d{1,2}$")]
    private static partial Regex AccountAlias();

    [GeneratedRegex(@"\|c[0-9a-fA-F]{8}|\|r|\|T.*?\|t|\|H.*?\|h|\|h", RegexOptions.Singleline)]
    private static partial Regex GameMarkup();

    [GeneratedRegex(@"[/\\~]|\.\.|^[A-Za-z]:")]
    private static partial Regex PathLike();

    public static AddonInventoryReport Clean(AddonInventoryReport report)
    {
        var addons = (report.Addons ?? []).Take(MaximumAddons + 1).Where(addon => addon is not null && FolderName().IsMatch(addon.Folder ?? string.Empty))
            .GroupBy(addon => addon.Folder, StringComparer.OrdinalIgnoreCase).Select(group => CleanAddon(group.First())).Take(MaximumAddons)
            .OrderBy(addon => addon.Folder, StringComparer.OrdinalIgnoreCase).ToArray();
        return new(1, report.GeneratedAt, report.Truncated || (report.Addons?.Take(MaximumAddons + 1).Count() ?? 0) > MaximumAddons,
            Math.Clamp(report.AccountCount, 0, 99), addons, OwnInstallIssues: OwnInstallIssue.Describe(report.OwnInstallIssues)
                ?.Select(issue => issue.Code).ToArray());
    }

    /// <summary>
    /// Free text from a TOC: markup removed, bounded, and dropped entirely when it looks like a path.
    /// </summary>
    public static string? Text(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = new string(GameMarkup().Replace(value, string.Empty).Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (text.Length == 0 || PathLike().IsMatch(text)) return null;
        return text.Length > maximumLength ? text[..maximumLength] : text;
    }

    static ReportedAddon CleanAddon(ReportedAddon addon) => new(
        addon.Folder,
        Text(addon.Title, 80),
        Text(addon.Version, 40),
        Text(addon.Author, 60),
        TocStatuses.Contains(addon.TocStatus) ? addon.TocStatus : "unreadable",
        (addon.Interfaces ?? []).Where(value => value is > 0 and <= 999_999).Distinct().Take(MaximumInterfaces).ToArray(),
        Names(addon.SavedVariables),
        Names(addon.SavedVariablesPerCharacter),
        (addon.Files ?? []).Where(file => file is not null && VariableName().IsMatch(file.Name ?? string.Empty) && file.Scope is "account" or "character")
            .Take(MaximumFiles).Select(file => new ReportedSavedVariablesFile(file.Name, file.Scope,
                AccountAlias().IsMatch(file.Account ?? string.Empty) ? file.Account : UnknownAccount,
                file.LastWrite, Math.Max(0, file.SizeBytes), Math.Clamp(file.FileCount, 1, 10_000))).ToArray());

    static string[] Names(IEnumerable<string>? names) => (names ?? []).Where(name => name is not null && VariableName().IsMatch(name))
        .Distinct().Take(MaximumNames).ToArray();
}
