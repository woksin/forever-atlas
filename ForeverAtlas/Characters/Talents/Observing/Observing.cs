using ForeverAtlas.Accounts.Import;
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

    public static ISubject<IEnumerable<CharacterTalents>> TalentsForCharacter(CharacterId characterId, IReadModels rm) =>
        rm.Observe<CharacterTalents>(talents => talents.Id == characterId);

    public static CharacterTalents Reduce(TalentsObserved observed, CharacterTalents? current, EventContext context) =>
        current is not null && !SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? current
            : new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.Completeness, observed.ObservedAt,
                observed.Tabs, observed.UnspentPoints);
}
