using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>A non-empty set of player-assigned roles on an exported character, identified by its ID in the old workspace.</summary>
public record CharacterRolesExport(Guid CharacterId, CharacterRole[] Roles)
{
    internal static CharacterRolesExport[]? From(IEnumerable<CharacterDetail> characters) =>
        characters.Where(character => character.Roles is { Length: > 0 })
            .Select(character => new CharacterRolesExport(character.Id.Value, character.Roles!))
            .OrderBy(entry => entry.CharacterId).ToArray() is { Length: > 0 } entries ? entries : null;
}
