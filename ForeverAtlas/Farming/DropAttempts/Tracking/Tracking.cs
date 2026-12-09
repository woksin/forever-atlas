using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.Estimating;
using ForeverAtlas.Farming.DropAttempts.InstanceRuns;
using ForeverAtlas.Farming.DropAttempts.MarkingObtained;
using ForeverAtlas.Farming.DropAttempts.RecordingAttempts;
using ForeverAtlas.Farming.DropAttempts.Removing;
using ForeverAtlas.Farming.DropAttempts.Reopening;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.DropAttempts.Tracking;

/// <summary>
/// Attempts added by hand for one character on one UTC day. A negative count is a correction.
/// </summary>
public record ManualAttemptEntry(CharacterId? CharacterId, DateTimeOffset At, int Count);

public record ManualObtainedMark(DateTimeOffset At, CharacterId? CharacterId);

/// <summary>
/// What the player recorded about one hunted item. Attempts from instance entries, farm sessions and the loot
/// log are not stored here; they are counted from those observations when the target is read.
/// </summary>
[ReadModel]
public record DropTarget(
    DropTargetId Id,
    WorkspaceId WorkspaceId,
    ItemKey ItemId,
    string Name,
    AttemptBasis Basis,
    string? InstanceName,
    FarmRouteId? RouteId,
    PlaceZone? Area,
    double? EstimatedChance,
    DateTimeOffset? CountFrom,
    DateTimeOffset DefinedAt,
    IEnumerable<ManualAttemptEntry> ManualAttempts,
    ManualObtainedMark? ManuallyObtained,
    Guid[] DismissedLootWindowIds)
{
    public static DropTarget Reduce(DropTargetDefined defined, DropTarget? current, EventContext context) =>
        current ?? new(new DropTargetId(Guid.Parse(context.EventSourceId.Value)), defined.WorkspaceId, defined.ItemId, defined.Name,
            defined.Basis, defined.InstanceName, defined.RouteId, defined.Area, defined.EstimatedChance, defined.CountFrom,
            context.Occurred, [], null, []);

    public static DropTarget? Reduce(DropChanceEstimateSet set, DropTarget? current) =>
        current is null ? null : current with { EstimatedChance = set.Chance };

    public static DropTarget? Reduce(DropAttemptsRecorded recorded, DropTarget? current, EventContext context)
    {
        if (current is null) return null;
        // One row per character and UTC day keeps the model bounded however often +1 is pressed.
        var sameDay = current.ManualAttempts.FirstOrDefault(entry =>
            entry.CharacterId == recorded.CharacterId && entry.At.UtcDateTime.Date == context.Occurred.UtcDateTime.Date);
        var merged = new ManualAttemptEntry(recorded.CharacterId, context.Occurred, (sameDay?.Count ?? 0) + recorded.Count);
        var others = current.ManualAttempts.Where(entry => entry != sameDay);
        return current with { ManualAttempts = merged.Count == 0 ? [.. others] : [.. others, merged] };
    }

    public static DropTarget? Reduce(DropTargetMarkedObtained marked, DropTarget? current, EventContext context) =>
        current is null ? null : current with { ManuallyObtained = new(marked.ObtainedAt ?? context.Occurred, marked.CharacterId) };

    public static DropTarget? Reduce(DropTargetReopened reopened, DropTarget? current) =>
        current is null ? null : current with
        {
            ManuallyObtained = null,
            DismissedLootWindowIds = [.. current.DismissedLootWindowIds.Union(reopened.DismissedLootWindowIds)]
        };

    public static DropTarget? Reduce(DropTargetRemoved removed, DropTarget? current) => null;

    public static DropTarget? Reduce(WorkspaceItemRemoved removed, DropTarget? current) => null;
    public static DropTarget? Reduce(DropTargetRemovedWithWorkspace removed, DropTarget? current) => null;
}

/// <summary>
/// When and how a target was obtained. A loot-log mark means the item was visible in a loot window; the log
/// does not prove it was picked up.
/// </summary>
public record DropObtained(DateTimeOffset At, CharacterId? CharacterId, bool FromLootLog, Guid? LootWindowId);

public record CharacterAttempts(CharacterId? CharacterId, AccountAlias? AccountAlias, int Attempts, string? Evidence, DateTimeOffset? LastAttemptAt);

public record AccountAttempts(AccountAlias? AccountAlias, int Attempts);

public record DropTimelineEntry(DateTimeOffset At, string Kind, CharacterId? CharacterId, int Count, string? Evidence);

/// <summary>
/// One target with its attempts counted from the player's own observations at the moment of reading.
/// </summary>
public record DropTargetProgress(
    DropTargetId Id,
    int ItemId,
    string Name,
    AttemptBasis Basis,
    string? InstanceName,
    FarmRouteId? RouteId,
    string? RouteName,
    string? Area,
    double? EstimatedChance,
    DateTimeOffset? CountFrom,
    DateTimeOffset DefinedAt,
    int Attempts,
    int ObservedAttempts,
    int ManualAttempts,
    DateTimeOffset? LastAttemptAt,
    double? ChanceSeenByNow,
    DropObtained? Obtained,
    IEnumerable<CharacterAttempts> ByCharacter,
    IEnumerable<AccountAttempts> ByAccount,
    IEnumerable<DropTimelineEntry> Timeline,
    int TimelineEntries);

/// <summary>
/// All drop targets of a workspace and the instance names seen in its own entries, for choosing a basis.
/// </summary>
[ReadModel]
public record DropAttemptBoard(IEnumerable<DropTargetProgress> Targets, IEnumerable<string> ObservedInstances)
{
    public static ISubject<IEnumerable<DropAttemptBoard>> DropAttemptsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
                rm.Observe<DropTarget>(target => target.WorkspaceId == workspaceId),
                rm.Observe<LootWindow>(window => window.WorkspaceId == workspaceId),
                rm.Observe<ObservedInstanceRuns>(runs => runs.WorkspaceId == workspaceId),
                rm.Observe<LoggedInstanceRuns>(runs => runs.WorkspaceId == workspaceId),
                rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                (targets, windows, observed, logged, sessions, characters) => (IEnumerable<DropAttemptBoard>)
                    [DropAttemptRules.Board(targets, new([.. windows], [.. observed], [.. logged], [.. sessions], [.. characters]))])
            .AsLiveQuery();
}

sealed record AttemptEvidence(
    LootWindow[] Windows,
    ObservedInstanceRuns[] Observed,
    LoggedInstanceRuns[] Logged,
    FarmSession[] Sessions,
    CharacterDetail[] Characters);

static class DropAttemptRules
{
    internal const string HandLoggedEvidence = "Logged by hand in Agenda";
    const int TimelineLength = 200;
    const int InstanceSuggestions = 200;

    internal static DropAttemptBoard Board(IEnumerable<DropTarget> targets, AttemptEvidence evidence)
    {
        var active = evidence.Characters.Where(character => character.RetiredAt is null).ToDictionary(character => character.Id);
        var retired = evidence.Characters.Where(character => character.RetiredAt is not null).ToDictionary(character => character.Id);
        CharacterId? Owner(CharacterId? id) => id is not null && retired.TryGetValue(id, out var row) ? row.LinkedInto : id;
        var accounts = active.Values.ToDictionary(character => character.Id, character => character.AccountAlias);
        var instances = evidence.Observed.SelectMany(character => character.Sources).SelectMany(source => source.Runs).Select(run => run.Instance)
            .Concat(evidence.Logged.SelectMany(log => log.Entries).Select(entry => entry.Instance.Trim()))
            .Where(instance => instance.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase).Take(InstanceSuggestions).ToArray();
        return new(
            [.. targets.OrderBy(target => target.ManuallyObtained is not null).ThenBy(target => target.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(target => target.Id.Value).Select(target => Evaluate(target, evidence, accounts, Owner))],
            instances);
    }

    /// <summary>
    /// The loot windows that count as having shown the target's item, oldest first.
    /// </summary>
    /// <param name="target">The hunted item and what the player set aside.</param>
    /// <param name="windows">The workspace's retained loot windows.</param>
    /// <returns>Windows on or after the counting start that were not dismissed by a reopen.</returns>
    internal static IEnumerable<LootWindow> WindowsShowing(DropTarget target, IEnumerable<LootWindow> windows)
    {
        var filter = new LootLogFilter(target.ItemId?.Value ?? 0, null, null, null);
        return windows.Where(window => (target.CountFrom is null || window.Observation.ObservedAt >= target.CountFrom) &&
                !target.DismissedLootWindowIds.Contains(window.Id.Value) && filter.Matches(window.Observation))
            .OrderBy(window => window.Observation.ObservedAt).ThenBy(window => window.Id.Value);
    }

    static DropTargetProgress Evaluate(DropTarget target, AttemptEvidence evidence, Dictionary<CharacterId, AccountAlias?> accounts,
        Func<CharacterId?, CharacterId?> owner)
    {
        var obtained = target.ManuallyObtained is { } mark
            ? new DropObtained(mark.At, mark.CharacterId, false, null)
            : WindowsShowing(target, evidence.Windows).FirstOrDefault() is { } window
                ? new DropObtained(window.Observation.ObservedAt, null, true, window.Id.Value)
                : null;
        bool Counts(DateTimeOffset at) => (target.CountFrom is null || at >= target.CountFrom) && (obtained is null || at <= obtained.At);

        var observed = (target.Basis switch
        {
            AttemptBasis.InstanceEntry => InstanceEntries(target, evidence, Counts),
            AttemptBasis.FarmSession => FarmSessions(target, evidence).Where(attempt => Counts(attempt.At)),
            _ => Enumerable.Empty<Attempt>()
        }).ToArray();
        // Hand-added attempts are the player's own statement and count whenever they were entered.
        var manual = target.ManualAttempts.Select(entry => new Attempt(entry.At, entry.CharacterId, entry.Count, "Manual", null)).ToArray();
        Attempt[] attempts = [.. observed, .. manual];
        var total = Math.Max(0, attempts.Sum(attempt => attempt.Count));

        var byCharacter = attempts.Where(attempt => attempt.CharacterId is null || owner(attempt.CharacterId) is not null)
            .GroupBy(attempt => owner(attempt.CharacterId))
            .Select(rows => new CharacterAttempts(rows.Key, rows.Key is null ? null : accounts.GetValueOrDefault(rows.Key),
                Math.Max(0, rows.Sum(attempt => attempt.Count)),
                rows.Select(attempt => attempt.Evidence).FirstOrDefault(source => source is not null),
                rows.Where(attempt => attempt.Count > 0).Select(attempt => (DateTimeOffset?)attempt.At).Max()))
            .OrderByDescending(row => row.Attempts).ThenBy(row => row.CharacterId?.Value).ToArray();
        var byAccount = byCharacter.GroupBy(row => row.AccountAlias)
            .Select(rows => new AccountAttempts(rows.Key, rows.Sum(row => row.Attempts)))
            .OrderByDescending(row => row.Attempts).ThenBy(row => row.AccountAlias?.Value, StringComparer.Ordinal).ToArray();

        DropTimelineEntry[] timeline =
        [
            new(target.DefinedAt, "Defined", null, 0, null),
            .. attempts.Select(attempt => new DropTimelineEntry(attempt.At, attempt.Kind, attempt.CharacterId, attempt.Count, attempt.Evidence)),
            .. Obtaining(obtained)
        ];
        return new(target.Id, target.ItemId?.Value ?? 0, target.Name, target.Basis, target.InstanceName, target.RouteId,
            FarmRouteCatalog.Find(target.RouteId)?.Name, target.Area?.Value, target.EstimatedChance, target.CountFrom, target.DefinedAt,
            total, observed.Length, Math.Max(0, manual.Sum(attempt => attempt.Count)),
            attempts.Where(attempt => attempt.Count > 0).Select(attempt => (DateTimeOffset?)attempt.At).Max(),
            DropChance.SeenByNow(target.EstimatedChance, total), obtained, byCharacter, byAccount,
            [.. timeline.OrderByDescending(entry => entry.At).ThenBy(entry => entry.Kind, StringComparer.Ordinal).Take(TimelineLength)],
            timeline.Length);
    }

    // Sources can report the same entry under different keys, and a hand-logged entry can repeat an observed
    // one. Adding them would inflate the count, so each character is counted from its single fullest source.
    static IEnumerable<Attempt> InstanceEntries(DropTarget target, AttemptEvidence evidence, Func<DateTimeOffset, bool> counts)
    {
        bool Matches(string instance) => string.Equals(instance.Trim(), target.InstanceName, StringComparison.OrdinalIgnoreCase);
        var observed = evidence.Observed.SelectMany(character => character.Sources.Select(source => new SourceEntries(character.Id, source.Source.Value,
            [.. source.Runs.Where(run => Matches(run.Instance) && counts(run.EnteredAt)).Select(run => run.EnteredAt)])));
        var logged = evidence.Logged.SelectMany(log => log.Entries).Where(entry => Matches(entry.Instance) && counts(entry.EnteredAt))
            .GroupBy(entry => entry.CharacterId)
            .Select(entries => new SourceEntries(entries.Key, HandLoggedEvidence, [.. entries.Select(entry => entry.EnteredAt)]));
        return observed.Concat(logged).GroupBy(source => source.CharacterId)
            .Select(sources => sources.OrderByDescending(source => source.Times.Length).ThenBy(source => source.Source, StringComparer.Ordinal).First())
            .SelectMany(best => best.Times.Select(at => new Attempt(at, best.CharacterId, 1, "InstanceEntry", best.Source)));
    }

    // One ended session is one attempt. Sample sessions are synthetic and never count.
    static IEnumerable<Attempt> FarmSessions(DropTarget target, AttemptEvidence evidence) => evidence.Sessions
        .Where(session => session is { State: FarmSessionState.Ended, IsSample: false } && OnRoute(target, session.RouteId))
        .Select(session => new Attempt(session.EndedAt ?? session.StartedAt, session.CharacterId, 1, "FarmSession", null));

    static bool OnRoute(DropTarget target, FarmRouteId? routeId) => routeId is not null && (target.RouteId is not null
        ? routeId == target.RouteId
        : string.Equals(FarmRouteCatalog.Find(routeId)?.Area, target.Area?.Value, StringComparison.OrdinalIgnoreCase));

    static IEnumerable<DropTimelineEntry> Obtaining(DropObtained? obtained) => obtained is null
        ? []
        : [new(obtained.At, obtained.FromLootLog ? "ObtainedLootLog" : "ObtainedManual", obtained.CharacterId, 0, null)];

    sealed record Attempt(DateTimeOffset At, CharacterId? CharacterId, int Count, string Kind, string? Evidence);

    sealed record SourceEntries(CharacterId CharacterId, string Source, DateTimeOffset[] Times);
}
