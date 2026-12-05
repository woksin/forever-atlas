using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Progression;

/// <summary>
/// The characters of one workspace as progression queries need them: demo characters and real characters never mix.
/// </summary>
public static class WorkspaceCharacters
{
    /// <summary>
    /// All characters of the workspace.
    /// </summary>
    public static async Task<IReadOnlyList<CharacterDetail>> In(Workspaces.WorkspaceId workspace, IReadModels rm) =>
        [.. (await rm.GetInstances<CharacterDetail>()).Where(character => character.WorkspaceId == workspace).OrderBy(character => character.Name.Value, StringComparer.Ordinal)];

    /// <summary>
    /// The other characters of the same workspace with the same demo flag, so demo holdings never count for a real character.
    /// </summary>
    public static async Task<IReadOnlyList<CharacterDetail>> AltsOf(CharacterDetail character, IReadModels rm) =>
        [.. (await In(character.WorkspaceId, rm)).Where(other => other.Id != character.Id && other.IsDemo == character.IsDemo)];
}
