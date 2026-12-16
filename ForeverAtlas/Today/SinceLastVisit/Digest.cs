using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Listing;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.SinceLastVisit;

/// <summary>The observed changes in a fixed visit window. Null sections are unavailable, not empty.</summary>
[ReadModel]
public record VisitDigest(ImportBatch[]? Imports, DigestAlert[]? Alerts, DigestGoal[]? Goals, DigestAuctions? Auctions, DigestAgenda? Agenda, DigestQuickNote[]? QuickNotes = null)
{
    public static ISubject<VisitDigest> DigestForVisit(
        WorkspaceId workspaceId, VisitTimestamp? previousVisit, VisitTimestamp? currentVisit, IReadModels models, TimeProvider clock)
    {
        if (!AuctionOutcomePeriod.TryVisitTime(previousVisit?.Value, out var from) ||
            !AuctionOutcomePeriod.TryVisitTime(currentVisit?.Value, out var to) || from >= to)
        {
            return new BehaviorSubject<VisitDigest>(new(null, null, null, null, null));
        }
        return Observe(workspaceId, from, to, models, clock).AsLiveQuery();
    }

    internal static IObservable<VisitDigest> Observe(WorkspaceId workspaceId, DateTimeOffset from, DateTimeOffset to,
        IReadModels models, TimeProvider clock)
    {
        bool InVisit(DateTimeOffset? at) => at > from && at <= to;
        return Observable.CombineLatest(
            ImportBatch.ImportHistory(workspaceId, models)
                .Select(rows => rows.Where(row => InVisit(row.ImportedAt)).OrderByDescending(row => row.ImportedAt).ToArray())
                .OrUnavailable(),
            FiredAlert.AlertsInWorkspace(workspaceId, models).Select(rows => AlertChanges(rows, InVisit)).OrUnavailable(),
            GoalMilestone.GoalMilestonesInWorkspace(workspaceId, models).Select(rows => GoalChanges(rows, InVisit)).OrUnavailable(),
            DigestAuctions.Observe(workspaceId, from, to, models, clock).OrUnavailable(),
            DigestAgenda.Observe(workspaceId, models, clock, to, InVisit),
            DigestQuickNote.Observe(workspaceId, models, InVisit),
            (imports, alerts, goals, auctions, agenda, quickNotes) => new VisitDigest(imports, alerts, goals, auctions, agenda, quickNotes));
    }

    static DigestAlert[] AlertChanges(IEnumerable<FiredAlert> rows, Func<DateTimeOffset?, bool> inVisit)
    {
        var alerts = rows.ToArray();
        return [.. alerts.Where(row => inVisit(row.FiredAt)).Select(row => new DigestAlert(row, row.FiredAt, false)),
            .. alerts.Where(row => inVisit(row.AcknowledgedAt)).Select(row => new DigestAlert(row, row.AcknowledgedAt!.Value, true))];
    }

    static DigestGoal[] GoalChanges(IEnumerable<GoalMilestone> goals, Func<DateTimeOffset?, bool> inVisit) =>
        [.. goals.SelectMany(goal => new (string Change, DateTimeOffset? At)[]
            {
                ("reached", goal.ReachedObservedAt), ("markedDone", goal.MarkedDoneAt), ("added", goal.DefinedAt)
            }.Where(change => inVisit(change.At))
             .Select(change => new DigestGoal(goal.GoalId, goal.Kind, goal.Name, change.Change, change.At!.Value)))
            .OrderBy(row => row.At)];
}

public record DigestAlert(FiredAlert Alert, DateTimeOffset At, bool Acknowledged);
public record DigestGoal(Guid GoalId, GoalKind Kind, string Name, string Change, DateTimeOffset At);

public record DigestAuctions(AuctionOutcomePeriod Period)
{
    internal IReadOnlyDictionary<string, DigestAuctionSource[]> Sources { get; init; } = new Dictionary<string, DigestAuctionSource[]>();

    internal static IObservable<DigestAuctions> Observe(WorkspaceId workspaceId, DateTimeOffset from, DateTimeOffset to,
        IReadModels models, TimeProvider clock) => AuctionOutcomeHistory.Evidence(workspaceId, models).Select(evidence =>
    {
        var sources = new Dictionary<string, DigestAuctionSource[]>();
        var period = AuctionOutcomePeriod.SummarizePeriod(evidence, from.AddTicks(1), to, clock.GetUtcNow(),
            (key, rows) => sources.Add(key, [.. rows.GroupBy(row => row.IsJournalator).OrderByDescending(group => group.Key)
                .Select(group => new DigestAuctionSource(group.Key, group.Min(row => row.At), group.Max(row => row.At)))]));
        return new DigestAuctions(period) { Sources = sources };
    });
}

internal sealed record DigestAuctionSource(bool IsJournalator, DateTimeOffset Oldest, DateTimeOffset Newest);

/// <summary>Recorded and scheduled changes, not confirmation that a timer reset or mail was returned.</summary>
public record DigestAgenda(DigestTimer[]? Timers, DigestMail[]? Mail)
{
    internal static IObservable<DigestAgenda> Observe(WorkspaceId workspaceId, IReadModels models, TimeProvider clock,
        DateTimeOffset to, Func<DateTimeOffset?, bool> inVisit) => Observable.CombineLatest(
        AgendaTimer.TimersInWorkspace(workspaceId, models, clock).OrUnavailable(),
        AgendaMailExpiry.MailExpiriesInWorkspace(workspaceId, models, clock).OrUnavailable(),
        CharacterDirectoryEntry.CharactersInWorkspace(workspaceId, models).OrUnavailable(),
        (timers, mail, roster) =>
        {
            if (roster is null) return new DigestAgenda(null, null);
            var names = roster.ToDictionary(row => row.Id, row => row.Name.Value);
            return new DigestAgenda(timers is null ? null : TimerChanges(timers, names, to, inVisit),
                mail is null ? null : MailChanges(mail, names, to, inVisit));
        });

    static DigestTimer[] TimerChanges(IEnumerable<AgendaTimer> timers, Dictionary<CharacterId, string> names,
        DateTimeOffset to, Func<DateTimeOffset?, bool> inVisit) =>
        [.. timers.Where(row => row.Status != TimerStatus.Unknown && !row.SupersededByObserved && !row.HeldBySharedGroup &&
            row.RecordedAt <= to && inVisit(row.EffectiveReadyAt) && names.ContainsKey(row.CharacterId))
            .Select(row => new DigestTimer(row, names[row.CharacterId], row.EffectiveReadyAt!.Value,
                row.Kind is TimerKind.DungeonLockout or TimerKind.RaidLockout ? "expiryPassed" :
                    row.Status == TimerStatus.Ready ? "ready" : "readyTimePassed"))];

    static DigestMail[] MailChanges(IEnumerable<AgendaMailExpiry> mail, Dictionary<CharacterId, string> names,
        DateTimeOffset to, Func<DateTimeOffset?, bool> inVisit) =>
        [.. mail.Where(row => row.ObservedAt <= to && names.ContainsKey(row.CharacterId)).Select(row =>
        {
            if (inVisit(row.EarliestExpiresAt)) return new DigestMail(row, names[row.CharacterId], row.EarliestExpiresAt, true);
            if (row.IsStale || row.EarliestExpiresAt <= to) return null;
            var warningAt = row.EarliestExpiresAt.AddDays(-1);
            if (warningAt < row.ObservedAt) warningAt = row.ObservedAt;
            return inVisit(warningAt) ? new DigestMail(row, names[row.CharacterId], warningAt, false) : null;
        }).OfType<DigestMail>()];
}

public record DigestTimer(AgendaTimer Timer, string CharacterName, DateTimeOffset At, string Change);
public record DigestMail(AgendaMailExpiry Mail, string CharacterName, DateTimeOffset At, bool ExpiryPassed);
