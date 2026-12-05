using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Ledger.Gdkp;

public record GdkpRaidName(string Value) : ConceptAs<string>(Value);

/// <summary>A player-entered calendar date, not the instant of a transaction or of an observed reset.</summary>
public record GdkpRaidDate(string Value) : ConceptAs<string>(Value)
{
    internal const string Format = "yyyy-MM-dd";

    internal static bool IsValid(GdkpRaidDate? date) =>
        DateOnly.TryParseExact(date?.Value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day != DateOnly.MinValue;

    // The ledger's common timestamp column carries the date at midnight UTC. Readers that need a calendar day
    // use the UTC date directly instead of converting it to the viewer's time zone.
    internal DateTimeOffset ToLedgerDate() => new(DateOnly.ParseExact(Value, Format, CultureInfo.InvariantCulture), TimeOnly.MinValue, TimeSpan.Zero);

    internal static string FromLedgerDate(DateTimeOffset value) => value.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture);
}

internal static class GdkpCash
{
    internal const int MaximumRaidNameLength = 120;
    internal const long MaximumCopper = 10_000_000_000;

    internal static bool ValidRaid(GdkpRaidName? raid) =>
        raid?.Value is { Length: > 0 and <= MaximumRaidNameLength } name && !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl);

    internal static bool ValidAmount(Copper? amount) => amount is { Value: > 0 and <= MaximumCopper };

    internal static bool InWorkspace(WorkspaceContents? workspace, CharacterId? character) =>
        workspace is { IsDeleted: false } && (character is null || workspace.CharacterIds.Contains(character.Value));

    internal static bool IsActiveEntry(LedgerEntry? entry, WorkspaceId workspace) =>
        entry is { Category: LedgerCategory.Gdkp, IsVoided: false } && entry.WorkspaceId == workspace;
}
