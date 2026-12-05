using ForeverAtlas.Characters.Roster.Currencies.History;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>
/// The dated currency balance observations a workspace retains for one character (ADR 0139, ADR 0200), oldest first,
/// each with the time and the source it was observed at. The character is named by its ID in the old workspace.
/// </summary>
public record CurrencyHistoryExport(Guid CharacterId, CurrencyHistorySnapshot[] Snapshots)
{
    internal static CurrencyHistoryExport? From(Guid characterId, CharacterCurrencyHistory? history) =>
        history?.Snapshots.OrderBy(snapshot => snapshot.ObservedAt).ThenBy(snapshot => snapshot.Source, StringComparer.Ordinal).ToArray() is { Length: > 0 } snapshots
            ? new(characterId, snapshots)
            : null;
}
