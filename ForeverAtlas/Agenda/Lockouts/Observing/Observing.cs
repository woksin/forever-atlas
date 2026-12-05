using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Lockouts.Observing;

/// <summary>
/// The saved instances an import last observed for one character, with where and when they were read. The
/// agenda shows them beside the manual lockouts; whether a reset has passed is decided against the clock when read.
/// </summary>
[ReadModel]
public record CharacterObservedLockouts(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    SourceName Source,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedLockout> Instances)
{
    public static ISubject<IEnumerable<CharacterObservedLockouts>> ObservedLockoutsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterObservedLockouts>(lockouts => lockouts.WorkspaceId == workspaceId);

    public static CharacterObservedLockouts Reduce(CharacterObserved observed, CharacterObservedLockouts? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, SourceName.Unknown, SectionCompleteness.Unknown, null, []);

    public static CharacterObservedLockouts? Reduce(LockoutsObserved observed, CharacterObservedLockouts? current) =>
        current is null || !SectionMerge.ShouldReplace(current.Completeness == SectionCompleteness.Unknown && current.ObservedAt is null ? null : current.Completeness,
            current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? current
            : current with
            {
                Source = observed.Source,
                Completeness = observed.Completeness,
                ObservedAt = observed.ObservedAt,
                Instances = observed.Completeness switch
                {
                    SectionCompleteness.Unknown => [],
                    // A partial list is a lower bound: rows it did not repeat are kept until a complete list replaces them.
                    SectionCompleteness.Partial => [.. observed.Instances, .. current.Instances.Where(old => !observed.Instances.Any(row => SameInstance(row, old)))],
                    _ => observed.Instances
                }
            };

    static bool SameInstance(ObservedLockout left, ObservedLockout right) =>
        left.DifficultyId == right.DifficultyId && string.Equals(left.Name.Trim(), right.Name.Trim(), StringComparison.OrdinalIgnoreCase);
}
