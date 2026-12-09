using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.WorldBuffs.Observing;

/// <summary>
/// The world buffs an import last saw on one character, with the source and the time it read them. This is a past
/// snapshot: the remaining durations are those recorded at <see cref="ObservedAt"/> and are never counted down here.
/// </summary>
[ReadModel]
public record CharacterWorldBuffs(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    SourceName Source,
    SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    IEnumerable<ObservedWorldBuff> Buffs)
{
    public static ISubject<IEnumerable<CharacterWorldBuffs>> WorldBuffsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.ObserveInWorkspace(workspaceId, rm,
            rm.Observe<CharacterWorldBuffs>(row => row.WorkspaceId == workspaceId), row => row.Id,
            (id, rows) => LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with { Id = id } : null).AsLiveQuery();

    // The latest reading wins whatever its source: an older file must not bring back buffs a newer one no longer saw.
    public static CharacterWorldBuffs Reduce(WorldBuffsObserved observed, CharacterWorldBuffs? current, EventContext context) =>
        current is not null && current.ObservedAt > observed.ObservedAt
            ? current
            : new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Source,
                observed.Completeness, observed.ObservedAt, [.. observed.Buffs]);

    public static CharacterWorldBuffs? Reduce(WorkspaceItemRemoved removed, CharacterWorldBuffs? current) => null;
    public static CharacterWorldBuffs? Reduce(CharacterRemovedWithWorkspace removed, CharacterWorldBuffs? current) => null;
}

/// <summary>
/// World buff timer events an account's addon recorded, newest first. Each keeps the source that recorded it.
/// </summary>
[ReadModel]
public record WorldBuffTimerLog(
    WorldBuffTimerLogId Id,
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    IEnumerable<ObservedWorldBuffTimer> Events)
{
    public static ISubject<IEnumerable<WorldBuffTimerLog>> WorldBuffTimersInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<WorldBuffTimerLog>(log => log.WorkspaceId == workspaceId);

    public static WorldBuffTimerLog Reduce(WorldBuffTimersObserved observed, WorldBuffTimerLog? current, EventContext context) =>
        new(new WorldBuffTimerLogId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.AccountAlias,
        [
            // A repeated key is the same event read again, not a new one.
            .. (current?.Events ?? []).Concat(observed.Events).DistinctBy(timer => (timer.Source, timer.RecordId))
                .OrderByDescending(timer => timer.OccurredAt).ThenBy(timer => timer.RecordId, StringComparer.Ordinal)
                .Take(ExportedWorldBuffTimers.MaximumEvents)
        ]);

    public static WorldBuffTimerLog? Reduce(WorkspaceItemRemoved removed, WorldBuffTimerLog? current) => null;
    public static WorldBuffTimerLog? Reduce(WorldBuffTimerLogRemovedWithWorkspace removed, WorldBuffTimerLog? current) => null;
}
