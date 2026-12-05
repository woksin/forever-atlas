using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Collections.Mounts.Evidence;

[ReadModel]
public record MountJournalEvidence(CharacterId CharacterId, CharacterName Name, AccountAlias? AccountAlias,
    SourceCharacterKey? SourceCharacterKey, bool IsDemo, DateTimeOffset? ObservedAt, int[] JournalIds)
{
    public static ISubject<IEnumerable<MountJournalEvidence>> MountJournalsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId)
            .Select(characters => characters.Where(character => character.Mounts is not null).Select(FromCharacter))
            .AsLiveQuery();

    static MountJournalEvidence FromCharacter(CharacterDetail character) => new(character.Id, character.Name,
        character.AccountAlias, character.SourceCharacterKey, character.IsDemo, character.Mounts!.ObservedAt, character.Mounts.OwnedMountJournalIds);
}
