using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Instances.Logging;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.DropAttempts.InstanceRuns;

static class InstanceRunLimits
{
    // The Agenda models keep 200 entries because only the last hour matters there. Attempt counts must not
    // shrink as old entries leave that window, so the same events are kept longer here.
    internal const int MaximumRuns = 5000;
}

/// <summary>
/// The named instance entries one character's sources reported, kept per source because sources can overlap.
/// </summary>
[ReadModel]
public record ObservedInstanceRuns(CharacterId Id, WorkspaceId WorkspaceId, IEnumerable<InstanceRunSource> Sources)
{
    public static ObservedInstanceRuns Reduce(InstanceEntriesObserved observed, ObservedInstanceRuns? current, EventContext context)
    {
        var sources = current?.Sources ?? [];
        var known = sources.SingleOrDefault(source => source.Source == observed.Source)?.Runs ?? [];
        // A source reports its retained history again in every batch. The first record under a key is kept.
        var reported = observed.Entries
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Name) && entry.EntryInstant() != default)
            .Select(entry => new InstanceRun(entry.RecordId, entry.Name!.Trim(), entry.EntryInstant()));
        var runs = known.Concat(reported).DistinctBy(run => run.RecordId)
            .OrderByDescending(run => run.EnteredAt).ThenBy(run => run.RecordId, StringComparer.Ordinal)
            .Take(InstanceRunLimits.MaximumRuns).ToArray();
        return new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId,
            [.. sources.Where(source => source.Source != observed.Source), new(observed.Source, runs)]);
    }

    public static ObservedInstanceRuns? Reduce(WorkspaceItemRemoved removed, ObservedInstanceRuns? current) => null;
    public static ObservedInstanceRuns? Reduce(CharacterRemovedWithWorkspace removed, ObservedInstanceRuns? current) => null;
}

public record InstanceRunSource(SourceName Source, IEnumerable<InstanceRun> Runs);

public record InstanceRun(string RecordId, string Instance, DateTimeOffset EnteredAt);

/// <summary>
/// The instance entries logged by hand in Agenda, kept beyond the hourly-cap window.
/// </summary>
[ReadModel]
public record LoggedInstanceRuns(InstanceTrackerId Id, WorkspaceId WorkspaceId, IEnumerable<LoggedInstanceEntry> Entries)
{
    public static LoggedInstanceRuns Reduce(InstanceEntryLogged logged, LoggedInstanceRuns? current, EventContext context) =>
        new(new InstanceTrackerId(Guid.Parse(context.EventSourceId.Value)), logged.WorkspaceId,
            [.. (current?.Entries ?? []).Append(new(logged.CharacterId, logged.Instance, logged.EnteredAt))
                .OrderByDescending(entry => entry.EnteredAt).Take(InstanceRunLimits.MaximumRuns)]);

    public static LoggedInstanceRuns? Reduce(WorkspaceItemRemoved removed, LoggedInstanceRuns? current) => null;
    public static LoggedInstanceRuns? Reduce(InstanceTrackerRemovedWithWorkspace removed, LoggedInstanceRuns? current) => null;
}
