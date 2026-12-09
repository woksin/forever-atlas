using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Overview;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Settings.Evidence.Preferences;
using ForeverAtlas.Today.SinceLastVisit;
using ForeverAtlas.Today.WelcomeBack.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.WelcomeBack.Reading;

/// <summary>The absence anchor is workspace evidence, not the browser's last-open time or global market refreshes.</summary>
[ReadModel]
public record ReturnOpportunity(DateTimeOffset? NewestEvidence, bool IsDue)
{
    public static ISubject<ReturnOpportunity> WelcomeBackOpportunity(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        var available = models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted && !row.IsDemo)
            .Select(rows => rows.Any()).DistinctUntilChanged();
        return available.Select(active => active ? Observe(workspaceId, models, clock) : Observable.Return(new ReturnOpportunity(null, false)))
            .Switch().AsLiveQuery();
    }

    static IObservable<ReturnOpportunity> Observe(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        DateTimeOffset? Newest(IEnumerable<DateTimeOffset> times) => times.Where(at => at <= clock.GetUtcNow()).Select(at => (DateTimeOffset?)at).Max();
        var characterAt = LinkedObservations.Observe(workspaceId, models)
            .Select(rows => Newest(rows.Where(row => !row.IsDemo).Select(row => row.LastObservedAt)));
        var importAt = ImportBatch.ImportHistory(workspaceId, models)
            .Select(rows => Newest(rows.Where(row => !row.IsDemo).Select(row => row.ImportedAt)));
        var scanAt = models.Observe<WorkspaceItemScan>(row => row.WorkspaceId == workspaceId)
            .Select(rows => Newest(rows.SelectMany(row => row.Sources).Where(row => !row.IsFixture).Select(row => row.RetrievedAt)));
        var newest = Observable.CombineLatest(characterAt, importAt, scanAt, (character, import, scan) => new[] { character, import, scan }.Max());
        return Observable.CombineLatest(newest, EvidenceAgeLimitsIn(workspaceId, models), Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (at, limits, _) => new ReturnOpportunity(at, at < clock.GetUtcNow().AddDays(-(limits.WelcomeBackDays ?? WelcomeBackThreshold.DefaultDays))))
            .DistinctUntilChanged();
    }

    internal static IObservable<EvidenceAgeLimitsSet> EvidenceAgeLimitsIn(WorkspaceId workspaceId, IReadModels models) =>
        EvidenceAgeLimits.EvidenceAgeLimitsInWorkspace(workspaceId, models)
            .Select(rows => rows.FirstOrDefault()?.Limits ?? EvidenceAgeLimitsSet.Defaults);
}

public record StaleCharacter(CharacterId Id, string Name, DateTimeOffset ObservedAt, string[] Sections);
public record ReturnReminder(ReminderId Id, string Text, DateTimeOffset DueAt, DateTimeOffset? OccurrenceDueAt);
public record ReturnTimer(TimerId Id, string Label, string CharacterName, DateTimeOffset At,
    DateTimeOffset RecordedAt, bool Editable);
public record ReturnGoal(AccountGoalId Id, string Name, DateTimeOffset Deadline);
public record ReturnAuction(string Key, string CharacterName, int ItemId, DateTimeOffset ExpiresAt);
public record ReturnMail(CharacterId Id, string CharacterName, DateTimeOffset ExpiresAt);
public record ReturnMarketEvidence(string Market, string Source, DateTimeOffset ObservedAt);

/// <summary>A read-only view of evidence and authored entries at the return. Null sections are unavailable, not empty.</summary>
[ReadModel]
public record WelcomeBackChecklist(StaleCharacter[] Characters, ReturnReminder[]? Reminders, ReturnTimer[]? Timers,
    ReturnAuction[] Auctions, ReturnMail[]? Mail, ReturnMarketEvidence[]? Market, ReturnGoal[]? Goals)
{
    [NotAnExport("Live checklist for the workspace's welcome-back screen, not a portable export.")]
    public static ISubject<WelcomeBackChecklist?> ChecklistForReturn(WorkspaceId workspaceId, ReturnEvidenceTimestamp? newestEvidence, VisitTimestamp? previousVisit,
        IReadModels models, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        if (!AuctionOutcomePeriod.TryVisitTime(newestEvidence?.Value, out var evidence) || evidence >= now)
            return Observable.Return<WelcomeBackChecklist?>(null).AsLiveQuery();
        var from = AuctionOutcomePeriod.TryVisitTime(previousVisit?.Value, out var prior) && prior < evidence ? prior : evidence;
        return ReturnOpportunity.WelcomeBackOpportunity(workspaceId, models, clock)
            .Select(gate => gate.IsDue && gate.NewestEvidence?.ToUnixTimeMilliseconds() == evidence.ToUnixTimeMilliseconds())
            .DistinctUntilChanged()
            .Select(eligible => eligible ? Observe(workspaceId, from, now, models, clock) : Observable.Return<WelcomeBackChecklist?>(null))
            .Switch().AsLiveQuery();
    }

    static IObservable<WelcomeBackChecklist?> Observe(WorkspaceId workspaceId, DateTimeOffset from, DateTimeOffset now, IReadModels models, TimeProvider clock)
    {
        bool WhileAway(DateTimeOffset? at) => at > from && at <= now;
        var characters = LinkedObservations.Observe(workspaceId, models).Select(rows => rows.Where(row => !row.IsDemo).ToArray());
        var limits = ReturnOpportunity.EvidenceAgeLimitsIn(workspaceId, models);
        var roster = Observable.CombineLatest(characters, limits, (rows, ages) => StaleRoster(rows, ages, now));
        var auctions = characters.Select(rows => rows.SelectMany(OwnAuction.ListingsOf)
            .Where(row => row.ObservedAt <= now && WhileAway(row.ExpiresAt)).OrderBy(row => row.ExpiresAt)
            .Select(row => new ReturnAuction(row.Key, row.CharacterName, row.ItemId, row.ExpiresAt!.Value)).ToArray());
        var reminders = Reminder.RemindersInWorkspace(workspaceId, models).Select(rows => rows
            .Where(row => row.CompletedAt is null && row.CreatedAt <= now && WhileAway(row.SnoozedUntil ?? row.DueAt))
            .Select(row => new ReturnReminder(row.Id, row.Text, row.SnoozedUntil ?? row.DueAt, row.Recurrence is null ? null : row.DueAt))
            .OrderBy(row => row.DueAt).ToArray()).OrUnavailable();
        var goals = GoalTreeOverview.GoalTreeInWorkspace(workspaceId, models, clock).Select(rows => rows.SelectMany(row => row.Goals)
            .Where(goal => goal.IsOverdue && WhileAway(goal.Deadline)).OrderBy(goal => goal.Deadline)
            .Select(goal => new ReturnGoal(goal.GoalId, goal.Name, goal.Deadline!.Value)).ToArray()).OrUnavailable();
        var agenda = DigestAgenda.Observe(workspaceId, models, clock, now, WhileAway);
        var market = ObserveMarket(workspaceId, characters, limits, now, models).OrUnavailable();
        return Observable.CombineLatest(roster, auctions, reminders, goals, agenda, market,
            (stale, ownAuctions, due, overdue, changes, staleMarket) => (WelcomeBackChecklist?)new WelcomeBackChecklist(
                stale, due, changes.Timers?.Select(row => new ReturnTimer(row.Timer.Id, row.Timer.Label, row.CharacterName, row.At,
                    row.Timer.RecordedAt, row.Timer.Source == TimerSource.Manual && row.Timer.SharedGroup is null && !row.Timer.IsProfessionRecord)).OrderBy(row => row.At).ToArray(),
                ownAuctions, changes.Mail?.Where(row => row.ExpiryPassed).OrderBy(row => row.At)
                    .Select(row => new ReturnMail(row.Mail.CharacterId, row.CharacterName, row.At)).ToArray(), staleMarket, overdue));
    }

    static StaleCharacter[] StaleRoster(IEnumerable<CharacterDetail> rows, EvidenceAgeLimitsSet limits, DateTimeOffset now) =>
        [.. rows.Select(row => new StaleCharacter(row.Id, row.Name.Value, row.LastObservedAt,
            [.. Sections(row, limits).Where(section => section.At < now.AddHours(-section.Hours)).Select(section => section.Name)]))
            .Where(row => row.Sections.Length > 0 || row.ObservedAt < now.AddHours(-limits.CharacterSection))
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)];

    static IEnumerable<(string Name, DateTimeOffset? At, int Hours)> Sections(CharacterDetail row, EvidenceAgeLimitsSet limits) =>
    [
        ("bags", row.Bags?.ObservedAt, limits.CharacterSection), ("bank", row.Bank?.ObservedAt, limits.CharacterSection),
        ("equipment", row.Equipment?.ObservedAt, limits.CharacterSection), ("professions", row.Professions?.ObservedAt, limits.CharacterSection),
        ("mail", row.Mail?.ObservedAt, limits.Mailbox), ("auctions", row.Auctions?.ObservedAt, limits.CharacterSection),
        ("repairQuote", row.RepairQuote?.ObservedAt, limits.CharacterSection), ("currency", row.Currency?.ObservedAt, limits.CharacterSection),
        ("clientBuild", row.ClientBuild?.ObservedAt, limits.CharacterSection), ("mounts", row.Mounts?.ObservedAt, limits.CharacterSection)
    ];

    static IObservable<ReturnMarketEvidence[]> ObserveMarket(WorkspaceId workspaceId, IObservable<CharacterDetail[]> characters,
        IObservable<EvidenceAgeLimitsSet> limits, DateTimeOffset now, IReadModels models)
    {
        var shared = characters.Select(rows => rows.Select(OwnAuction.MarketOf).OfType<MarketKey>().Distinct().OrderBy(key => key.Value).ToArray())
            .DistinctUntilChanged(EqualityComparer<MarketKey[]>.Create((left, right) => left.SequenceEqual(right)))
            .Select(keys => keys.Length == 0 ? Observable.Return<IEnumerable<SourceHealth>>([]) :
                Observable.CombineLatest(keys.Select(key => models.Observe<SourceHealth>(row => row.MarketKey == key && !row.IsFixture)))
                    .Select(rows => rows.SelectMany(row => row))).Switch();
        var scans = models.Observe<WorkspaceItemScan>(row => row.WorkspaceId == workspaceId);
        return Observable.CombineLatest(shared, scans, limits, (health, imported, ages) => health
            .Where(row => row.LastDataAt is not null && !OwnScanSources.Includes(row.ProviderId, false, false))
            .Select(row => new ReturnMarketEvidence(row.MarketKey.Value, row.ProviderId.Value, row.LastDataAt!.Value))
            .Concat(imported.SelectMany(row => row.Sources.Where(source => !source.IsFixture && source.FactType == FactTypes.Observed)
                .Select(source => new ReturnMarketEvidence(row.MarketKey.Value, source.ProviderId.Value, source.ObservedAt))))
            .Where(row => row.ObservedAt <= now).GroupBy(row => (row.Market, row.Source))
            .Select(group => group.OrderByDescending(row => row.ObservedAt).First())
            .Where(row => row.ObservedAt < now.AddHours(-ages.MarketStale))
            .OrderBy(row => row.ObservedAt).ToArray());
    }
}
