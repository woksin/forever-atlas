using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>An explicit reserve for a character identified by its ID in the old workspace.</summary>
public record CharacterGoldReserveExport(Guid CharacterId, long? ReserveCopper)
{
    internal static CharacterGoldReserveExport[]? From(IEnumerable<CharacterDetail> characters) =>
        characters.Where(character => character.GoldReserveCopper is not null)
            .Select(character => new CharacterGoldReserveExport(character.Id.Value, character.GoldReserveCopper))
            .OrderBy(entry => entry.CharacterId).ToArray() is { Length: > 0 } entries ? entries : null;
}
