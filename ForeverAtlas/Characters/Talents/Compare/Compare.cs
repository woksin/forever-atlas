using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Talents.Compare;

[ReadModel]
public record AltTalentBuild(CharacterId CharacterId, CharacterName CharacterName, string? ClassName,
    ExportedSpecSnapshot? Snapshot, DateTimeOffset? PreviousBuildAt)
{
    public static ISubject<IEnumerable<AltTalentBuild>> TalentBuildsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null &&
            row.ArchivedAt == null && !row.IsLinkedAlias && !row.IsDemo)
            .CombineLatest(rm.Observe<CharacterSpecSnapshot>(row => row.WorkspaceId == workspaceId), Compare).AsLiveQuery();

    static IEnumerable<AltTalentBuild> Compare(IEnumerable<CharacterDirectoryEntry> characters, IEnumerable<CharacterSpecSnapshot> snapshots)
    {
        var byCharacter = snapshots.ToDictionary(snapshot => snapshot.Id);
        return characters.Select(character =>
        {
            var reading = byCharacter.GetValueOrDefault(character.Id);
            return new AltTalentBuild(character.Id, character.Name, character.Class, reading?.Snapshot, reading?.PreviousBuildAt);
        }).OrderBy(row => row.ClassName, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.CharacterName.Value, StringComparer.OrdinalIgnoreCase);
    }
}
