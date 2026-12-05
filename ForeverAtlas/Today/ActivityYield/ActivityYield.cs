using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.ActivityYield;

public enum YieldActivity
{
    Farming = 0,
    CooldownCrafts = 1,
    AuctionTrading = 2,
    RaidCash = 3
}

public record ActivityYieldRow(YieldActivity Activity, int? FinishedSessions, int RatedSessions, decimal? LowCopperPerHour, decimal? HighCopperPerHour)
{
    internal DateTimeOffset? OldestFinishedAt { get; init; }

    internal DateTimeOffset? NewestFinishedAt { get; init; }

    internal DateTimeOffset? OldestCashAt { get; init; }

    internal DateTimeOffset? NewestCashAt { get; init; }
}

public record ObservedPurseYield(int RatedSessions, decimal? LowCopperPerHour, decimal? HighCopperPerHour);

/// <summary>
/// Realized yield uses recorded cash and active time only. Observed purse rates are shown separately.
/// </summary>
[ReadModel]
public record ActivityYieldComparison(int PeriodDays, int MinimumSamples, DateTimeOffset AsOf, bool IsDemo, ActivityYieldRow[] Activities)
{
    const int MinimumRatedSessions = 3;
    const int MinimumActiveSeconds = 60;

    public ObservedPurseYield? FarmPurseMovement { get; init; }

    public static ISubject<ActivityYieldComparison> ActivityYieldForWorkspace(WorkspaceId workspaceId, int periodDays, IReadModels models, TimeProvider clock)
    {
        var days = Math.Clamp(periodDays, 1, 90);
        return models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted)
            .Select(workspaces => workspaces.FirstOrDefault()?.IsDemo)
            .DistinctUntilChanged()
            .Select(isDemo => isDemo == false
                ? ObserveHistory(workspaceId, days, models, clock)
                : Observable.Return(new ActivityYieldComparison(days, MinimumRatedSessions, clock.GetUtcNow(), isDemo == true, [])))
            .Switch()
            .AsLiveQuery();
    }

    static IObservable<ActivityYieldComparison> ObserveHistory(WorkspaceId workspaceId, int days, IReadModels models, TimeProvider clock)
    {
        var ledger = LedgerStatement.ObserveWorkspace(workspaceId, models, (entries, sessions, trades, reconciliation, mail, journalator) =>
        {
            var recorded = sessions.ToArray();
            return (Sessions: recorded, Lines: LedgerMath.Lines(entries, recorded, trades, reconciliation, mail, journalator));
        });
        return models.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null && !character.IsDemo)
            .CombineLatest(ledger, (characters, evidence) =>
            {
                var now = clock.GetUtcNow();
                var active = characters.Select(character => character.Id).ToHashSet();
                var finished = evidence.Sessions.Where(session => !session.IsSample && session.State == FarmSessionState.Ended &&
                    IsEligibleCharacter(session.CharacterId, active) && session.EndedAt is { } ended && ended >= now.AddDays(-days) && ended <= now).ToArray();
                var farming = Summarize(finished, evidence.Lines, active, now);
                return new ActivityYieldComparison(days, MinimumRatedSessions, now, false,
                [
                    farming,
                    Unmeasured(YieldActivity.CooldownCrafts),
                    Unmeasured(YieldActivity.AuctionTrading),
                    Unmeasured(YieldActivity.RaidCash)
                ]) { FarmPurseMovement = PurseYield(finished) };
            });
    }

    // None of these sources links a measured session duration to realized ledger cash.
    static ActivityYieldRow Unmeasured(YieldActivity activity) => new(activity, null, 0, null, null);

    static ObservedPurseYield? PurseYield(FarmSessionView[] finished)
    {
        if (finished.All(session => session.CoinMovement is null)) return null;
        var rates = finished.Where(session => session is { CoinMovement.Partial: false, ActiveSeconds: >= MinimumActiveSeconds })
            .Select(session => session.CoinMovement!.NetCopper * 3600m / session.ActiveSeconds!.Value).ToArray();
        return new(rates.Length, rates.Length < MinimumRatedSessions ? null : rates.Min(), rates.Length < MinimumRatedSessions ? null : rates.Max());
    }

    static ActivityYieldRow Summarize(FarmSessionView[] finished, LedgerLine[] lines, IReadOnlySet<CharacterId> active, DateTimeOffset through)
    {
        var cashBySession = CashBySession(finished, lines, active, through);
        var rated = finished.Where(session => session.ActiveSeconds >= MinimumActiveSeconds && cashBySession.Contains(session.Id.Value))
            .Select(session => (Session: session, Cash: cashBySession[session.Id.Value])).ToArray();
        var rates = rated.Select(row => row.Cash.Sum(line => (decimal)line.SignedCopper) * 3600m / row.Session.ActiveSeconds!.Value).ToArray();
        var cashDates = rated.SelectMany(row => row.Cash).Select(line => (DateTimeOffset?)line.At).ToArray();
        return new(YieldActivity.Farming, finished.Length, rates.Length,
            rates.Length < MinimumRatedSessions ? null : rates.Min(), rates.Length < MinimumRatedSessions ? null : rates.Max())
        {
            OldestFinishedAt = finished.Min(session => session.EndedAt),
            NewestFinishedAt = finished.Max(session => session.EndedAt),
            OldestCashAt = cashDates.Min(),
            NewestCashAt = cashDates.Max()
        };
    }

    static ILookup<Guid, LedgerLine> CashBySession(FarmSessionView[] finished, LedgerLine[] lines, IReadOnlySet<CharacterId> active, DateTimeOffset through)
    {
        var sessionIds = finished.Select(session => session.Id.Value).ToHashSet();
        var dated = lines.Where(line => line.At <= through).ToArray();
        var counted = dated.Where(line => LedgerMath.IsCounted(line) && IsEligibleCharacter(line.CharacterId, active))
            .DistinctBy(line => line.Key).ToDictionary(line => line.Key);
        return dated.Where(line => line.Origin == LedgerOrigin.FarmSession && sessionIds.Contains(line.OriginId))
            .Select(line => (line.OriginId, Cash: CountedCash(line, counted)))
            .Where(entry => entry.Cash is not null)
            .ToLookup(entry => entry.OriginId, entry => entry.Cash!);
    }

    static bool IsEligibleCharacter(CharacterId? character, IReadOnlySet<CharacterId> active) => character is null || active.Contains(character);

    // If a different source holds the counted copy, keep its cash attributed to the explicitly linked session.
    // When both copies are farm lines, only the primary session gets the cash.
    static LedgerLine? CountedCash(LedgerLine line, IReadOnlyDictionary<string, LedgerLine> counted)
    {
        if (counted.TryGetValue(line.Key, out var direct))
        {
            return direct;
        }

        return line is { Status: LedgerLineStatus.LinkedDuplicate, LinkedKey: { } primaryKey } &&
            counted.TryGetValue(primaryKey, out var primary) && primary.Origin != LedgerOrigin.FarmSession
            ? primary : null;
    }
}
