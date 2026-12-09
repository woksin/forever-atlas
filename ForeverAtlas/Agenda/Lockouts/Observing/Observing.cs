using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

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
    public static CharacterObservedLockouts? Reduce(WorkspaceItemRemoved removed, CharacterObservedLockouts? current) => null;
    public static CharacterObservedLockouts? Reduce(CharacterRemovedWithWorkspace removed, CharacterObservedLockouts? current) => null;

    public static ISubject<IEnumerable<CharacterObservedLockouts>> ObservedLockoutsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.ObserveInWorkspace(workspaceId, rm,
            rm.Observe<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId), row => row.Id,
            (id, rows) => LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with { Id = id } : null).AsLiveQuery();

    public static CharacterObservedLockouts Reduce(CharacterObserved observed, CharacterObservedLockouts? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, SourceName.Unknown, SectionCompleteness.Unknown, null, []);

    public static CharacterObservedLockouts? Reduce(LockoutsObserved observed, CharacterObservedLockouts? current) =>
        current is not null && current.Source == observed.Source && current.ObservedAt is null && observed.ObservedAt is null &&
            current.Completeness == SectionCompleteness.Partial && observed.Completeness == SectionCompleteness.Partial &&
            (observed.Source.Value is "altstable" or "alts-forever" or "nova-instance-tracker")
            ? current with { Instances = MergeUndatedRows(current.Instances, observed.Instances) }
            : current is null || !SectionMerge.ShouldReplace(current.Completeness == SectionCompleteness.Unknown && current.ObservedAt is null ? null : current.Completeness,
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

    // Undated sources can add rows or extend a known reset; importing an older file must not roll one back.
    static IEnumerable<ObservedLockout> MergeUndatedRows(IEnumerable<ObservedLockout> current, IEnumerable<ObservedLockout> observed) =>
        current.Concat(observed).GroupBy(row => (Name: row.Name.Trim().ToUpperInvariant(), row.DifficultyId, row.Difficulty))
            .Select(rows => rows.MaxBy(row => row.ResetsAt)!).OrderByDescending(row => row.ResetsAt).Take(100).ToArray();

    static bool SameInstance(ObservedLockout left, ObservedLockout right) =>
        left.DifficultyId == right.DifficultyId && string.Equals(left.Name.Trim(), right.Name.Trim(), StringComparison.OrdinalIgnoreCase);
}
