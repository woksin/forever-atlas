using System.Text.RegularExpressions;

namespace ForeverAtlas.Settings.Addons.Loadout;

public sealed record InstalledLoadoutAddon(string Addon, string? Version, DateTimeOffset? TocModifiedAt);
public sealed record ReportedAddonState(string Addon, bool Enabled);
public sealed record CharacterAddonList(Guid CharacterId, DateTimeOffset? ModifiedAt, int MalformedLines, ReportedAddonState[] Addons);

/// <summary>Bounded metadata only. Character IDs are local workspace mappings, not names from the client filesystem.</summary>
public sealed partial record AddonLoadoutReport(InstalledLoadoutAddon[] Installed, CharacterAddonList[] Characters)
{
    public const int MaximumCharacters = 16;
    public const int MaximumInstalled = 300;
    public const int MaximumLines = 1024;
    public const int MaximumRows = 600;
    internal static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;

    internal bool IsValid() => ValidInventory() && ValidCharacters() &&
        Installed.Select(addon => addon.Addon).Concat(Characters.SelectMany(list => list.Addons.Select(addon => addon.Addon)))
            .Distinct(Names).Take(MaximumRows + 1).Count() <= MaximumRows;

    bool ValidInventory() => Installed is { Length: <= MaximumInstalled } && Installed.All(ValidInstalledAddon) &&
        Installed.DistinctBy(addon => addon.Addon, Names).Count() == Installed.Length;

    bool ValidCharacters() => Characters is { Length: > 0 and <= MaximumCharacters } && Characters.All(ValidList) &&
        Characters.DistinctBy(list => list.CharacterId).Count() == Characters.Length;

    static bool ValidInstalledAddon(InstalledLoadoutAddon? addon) => addon is not null && ValidName(addon.Addon) &&
        ValidTime(addon.TocModifiedAt) && (addon.Version is null || (addon.TocModifiedAt.HasValue && ValidVersion(addon.Version)));

    internal bool SameAs(AddonLoadoutReport? other) => other is not null && Installed.SequenceEqual(other.Installed) &&
        Characters.Length == other.Characters.Length && Characters.Zip(other.Characters).All(pair => ListsMatch(pair.First, pair.Second));

    static bool ListsMatch(CharacterAddonList a, CharacterAddonList b) => a.CharacterId == b.CharacterId && a.ModifiedAt == b.ModifiedAt &&
        a.MalformedLines == b.MalformedLines && a.Addons.SequenceEqual(b.Addons);

    static bool ValidList(CharacterAddonList? list) => list is { MalformedLines: >= 0, Addons: { } addons } &&
        list.CharacterId != Guid.Empty && ValidListTime(list) && list.MalformedLines <= MaximumLines - addons.Length && ValidStates(addons);

    static bool ValidListTime(CharacterAddonList list) => list.ModifiedAt.HasValue
        ? ValidTime(list.ModifiedAt) : list.Addons.Length == 0 && list.MalformedLines == 0;

    static bool ValidStates(ReportedAddonState[] addons) => addons.All(addon => addon is not null && ValidName(addon.Addon)) &&
        addons.DistinctBy(addon => addon.Addon, Names).Count() == addons.Length;

    static bool ValidTime(DateTimeOffset? value) => !value.HasValue || value.Value >= DateTimeOffset.UnixEpoch;

    internal static bool ValidName(string? name) => name is not null && name == name.TrimEnd() &&
        !name.Contains("..", StringComparison.Ordinal) && AddonName().IsMatch(name);

    internal static bool ValidVersion(string version) => !version.Contains("..", StringComparison.Ordinal) && VersionText().IsMatch(version);

    [GeneratedRegex(@"\A[!A-Za-z0-9_][!A-Za-z0-9_. -]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex AddonName();

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._+() -]{0,39}\z", RegexOptions.CultureInvariant)]
    private static partial Regex VersionText();
}
