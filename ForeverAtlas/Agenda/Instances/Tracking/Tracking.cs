using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Capping;
using ForeverAtlas.Agenda.Instances.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Instances.Tracking;

/// <summary>
/// The instance entries the player logged and the hourly cap they chose. A null cap means none was chosen;
/// the screen then shows its labelled default. How many entries fall in the last hour depends on the clock
/// and is decided where it is shown.
/// </summary>
[ReadModel]
public record InstanceEntryLog(
    InstanceTrackerId Id,
    WorkspaceId WorkspaceId,
    int? CapPerHour,
    IEnumerable<LoggedInstanceEntry> Entries)
{
    public static InstanceEntryLog? Reduce(WorkspaceItemRemoved removed, InstanceEntryLog? current) => null;

    // Only recent entries can matter for an hourly window; older ones are dropped so the model stays bounded.
    const int MaximumEntries = 200;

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

    static InstanceEntryLog Empty(WorkspaceId workspaceId, EventContext context) =>
        new(new InstanceTrackerId(Guid.Parse(context.EventSourceId.Value)), workspaceId, null, []);
}

public record LoggedInstanceEntry(CharacterId CharacterId, string Instance, DateTimeOffset EnteredAt);

/// <summary>
/// The hourly entry count at the moment of reading. The cap is the player's setting; until one is set the
/// default applies. That default is reported by Alts Forever and not verified for Forever.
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

        var nextSlot = NextSlot(inWindow.Select(entry => entry.EnteredAt).ToArray(), cap);
        return new(workspaceId, cap, log?.CapPerHour is null, inWindow.Length, Math.Max(0, cap - inWindow.Length), nextSlot, inWindow);
    }

    // When over the cap, several entries can need to age out before a slot opens.
    internal static DateTimeOffset? NextSlot(DateTimeOffset[] orderedEntries, int cap) =>
        orderedEntries.Length >= cap ? orderedEntries[orderedEntries.Length - cap] + Window : null;
}
