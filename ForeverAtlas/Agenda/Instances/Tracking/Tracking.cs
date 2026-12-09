using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Capping;
using ForeverAtlas.Agenda.Instances.DailyCapping;
using ForeverAtlas.Agenda.Instances.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Instances.Tracking;

/// <summary>
/// The instance entries the player logged and the optional hourly and daily limits they chose.
/// Rolling entry counts and estimates are derived on read.
/// </summary>
[ReadModel]
public record InstanceEntryLog(
    InstanceTrackerId Id,
    WorkspaceId WorkspaceId,
    int? CapPerHour,
    IEnumerable<LoggedInstanceEntry> Entries)
{
    // Only recent entries can matter; keep the newest observations so the log stays bounded.
    const int MaximumEntries = 200;

    public int? CapPerDay { get; init; }

    public static InstanceEntryLog? Reduce(WorkspaceItemRemoved removed, InstanceEntryLog? current) => null;
    public static InstanceEntryLog? Reduce(InstanceTrackerRemovedWithWorkspace removed, InstanceEntryLog? current) => null;

    public static InstanceEntryLog Reduce(InstanceEntryLogged logged, InstanceEntryLog? current, EventContext context)
    {
        var log = current ?? Empty(logged.WorkspaceId, context);
        return log with
        {
            Entries = [.. log.Entries.Append(new(logged.CharacterId, logged.Instance, logged.EnteredAt)).OrderByDescending(entry => entry.EnteredAt).Take(MaximumEntries)]
        };
    }

    public static InstanceEntryLog Reduce(InstanceEntryCapSet set, InstanceEntryLog? current, EventContext context) =>
        (current ?? Empty(set.WorkspaceId, context)) with { CapPerHour = set.EntriesPerHour };

    public static InstanceEntryLog Reduce(InstanceEntryDailyCapSet set, InstanceEntryLog? current, EventContext context) =>
        (current ?? Empty(set.WorkspaceId, context)) with { CapPerDay = set.EntriesPerDay };

    static InstanceEntryLog Empty(WorkspaceId workspaceId, EventContext context) =>
        new(new InstanceTrackerId(Guid.Parse(context.EventSourceId.Value)), workspaceId, null, []);
}

public record LoggedInstanceEntry(CharacterId CharacterId, string Instance, DateTimeOffset EnteredAt);

/// <summary>
/// Manual workspace entries and an unverified cap comparison. The positional fields are the legacy single-window view.
/// </summary>
[ReadModel]
public record InstanceHourlyCap(
    WorkspaceId WorkspaceId,
    int CapPerHour,
    bool IsDefaultCap,
    int EntriesInLastHour,
    int Remaining,
    DateTimeOffset? NextSlotAt,
    IEnumerable<LoggedInstanceEntry> EntriesInWindow)
{
    public InstanceCapEstimate? Estimate { get; init; }

    // The count moves as time passes without any new fact, so it is re-evaluated on this interval.
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<IEnumerable<InstanceHourlyCap>> HourlyCapInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<InstanceEntryLog>(log => log.WorkspaceId == workspaceId),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (logs, _) => (IEnumerable<InstanceHourlyCap>)[InstanceCapRules.Evaluate(workspaceId, logs.FirstOrDefault(), clock.GetUtcNow())])
            .AsLiveQuery();
}

/// <summary>
/// Decides how many entries count against the cap now and when the next one is free.
/// </summary>
public static class InstanceCapRules
{
    // Reported by the Alts Forever README (see docs/product/ADDON_LANDSCAPE.md); not verified in-game.
    public const int DefaultEntriesPerHour = 10;

    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    public static InstanceHourlyCap Evaluate(WorkspaceId workspaceId, InstanceEntryLog? log, DateTimeOffset now)
    {
        var cap = log?.CapPerHour ?? DefaultEntriesPerHour;
        var inWindow = (log?.Entries ?? []).Where(entry => entry.EnteredAt > now - Window && entry.EnteredAt <= now)
            .OrderBy(entry => entry.EnteredAt)
            .ToArray();

        var nextSlot = NextSlot(inWindow.Select(entry => entry.EnteredAt).ToArray(), cap, Window);
        return new(workspaceId, cap, log?.CapPerHour is null, inWindow.Length, Math.Max(0, cap - inWindow.Length), nextSlot, inWindow)
        {
            Estimate = CompareManualLog(log, now)
        };
    }

    internal static InstanceCapEstimate CompareManualLog(InstanceEntryLog? log, DateTimeOffset now)
    {
        var entries = (log?.Entries ?? []).Select(entry => entry.EnteredAt).Where(at => at <= now).ToArray();
        var observedAt = entries.Select(at => (DateTimeOffset?)at).Max();
        return InstanceCapComparison.Evaluate(entries, log, now, observedAt) with { LogSource = "manual" };
    }

    // When over the cap, several entries can need to age out before a slot opens.
    internal static DateTimeOffset? NextSlot(DateTimeOffset[] orderedEntries, int cap, TimeSpan window) =>
        orderedEntries.Length >= cap ? orderedEntries[orderedEntries.Length - cap] + window : null;
}
