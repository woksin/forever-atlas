using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>The trainer service name chosen for one character, identified by its ID in the exported workspace.</summary>
public record TrackedWeaponTypesExport(Guid CharacterId, string WeaponType)
{
    internal static TrackedWeaponTypesExport[]? From(IEnumerable<CharacterDetail> characters) =>
        characters.Where(character => character.TrackedWeaponType is not null)
            .Select(character => new TrackedWeaponTypesExport(character.Id.Value, character.TrackedWeaponType!))
            .OrderBy(entry => entry.CharacterId).ToArray() is { Length: > 0 } entries ? entries : null;

    internal static bool Valid(TrackedWeaponTypesExport[] entries) => entries.Length <= WorkspaceImportLimits.MaxCharacters &&
        entries.All(entry => entry is not null && entry.CharacterId != Guid.Empty && !string.IsNullOrWhiteSpace(entry.WeaponType) &&
            TrackedWeaponTypeSet.ValidInput(entry.WeaponType)) && entries.DistinctBy(entry => entry.CharacterId).Count() == entries.Length;
}
