using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Talents.Observing;

/// <summary>
/// The latest observed talent snapshot for a character. Missing rows are not borrowed from older builds.
/// </summary>
[ReadModel]
public record CharacterTalents(
    CharacterId Id,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    ObservedTalentTab[] Tabs,
    int? UnspentPoints)
{
    public static CharacterTalents? Reduce(WorkspaceItemRemoved removed, CharacterTalents? current) => null;
    public static CharacterTalents? Reduce(CharacterRemovedWithWorkspace removed, CharacterTalents? current) => null;

    public static ISubject<IEnumerable<CharacterTalents>> TalentsForCharacter(CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm,
            ids => rm.Observe<CharacterTalents>(row => ids.Contains(row.Id)), row => row.Id,
            rows => LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with { Id = characterId } : null).AsLiveQuery();

    public static CharacterTalents Reduce(TalentsObserved observed, CharacterTalents? current, EventContext context) =>
        current is not null && !SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? current
            : new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.Completeness, observed.ObservedAt,
                observed.Tabs, observed.UnspentPoints);
}
