using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Challenges;

internal sealed record ChallengeEvidence
{
    internal IEnumerable<CharacterDetail> Roster { get; init; } = [];
    internal IEnumerable<FarmSessionView> Farms { get; init; } = [];
    internal IEnumerable<CharacterPlayReceipt> Receipts { get; init; } = [];
    internal IEnumerable<AccountGoal> Goals { get; init; } = [];
    internal IEnumerable<CharacterPlayedTime> Played { get; init; } = [];
    internal AuctionOutcomeHistory.OutcomeEvidence? Auctions { get; init; }

    internal static IObservable<ChallengeEvidence> Observe(WorkspaceId workspaceId, IReadModels models) => Observable.CombineLatest(
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId),
        FarmSessionView.SessionsInWorkspace(workspaceId, models),
        CharacterPlayReceipt.PlayReceiptsInWorkspace(workspaceId, models),
        models.Observe<GoalTree>(row => row.Id == workspaceId && !row.IsDeleted),
        models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId),
        AuctionOutcomeHistory.Evidence(workspaceId, models),
        (roster, farms, receipts, goals, levels, auctions) => new ChallengeEvidence
        {
            Roster = roster,
            Farms = farms,
            Receipts = receipts,
            Goals = goals.SingleOrDefault()?.Goals ?? [],
            Played = levels,
            Auctions = auctions,
        });

    internal IEnumerable<DateTimeOffset> LevelsFor(CharacterId? owner, DateTimeOffset from, DateTimeOffset through)
    {
        if (owner is null) return [];
        var roster = Roster.Where(row => !row.IsDemo).ToArray();
        var members = LinkedObservations.Members(owner, roster).ToHashSet();
        return Played.Where(row => members.Contains(row.Id)).SelectMany(row => row.Snapshots)
            .Where(row => row is { Level: > 0, Reason: ProgressSnapshotReason.LevelUp } && row.At <= through)
            .GroupBy(row => row.Level).Select(rows => rows.Min(row => row.At)).Where(at => at >= from);
    }

    internal IEnumerable<DateTimeOffset> PlayDays(ChallengeWeek week, DateTimeOffset now) => Receipts
        .Where(row => !row.IsDemo && week.Includes(row.Receipt.EndedAt, now)).Select(row => row.Receipt.EndedAt)
        .GroupBy(week.LocalDay).Select(rows => rows.Min());

    internal AuctionChallengeEvidence AuctionWeek(ChallengeWeek week, DateTimeOffset now)
    {
        if (Auctions is null) return new([], []);
        var through = week.End <= now ? week.End.AddTicks(-1) : now;
        var selection = AuctionOutcomeHistory.Select(Auctions, new(null, null), week.Start, through);
        return new([.. selection.Postings.Where(row => week.Includes(row.At, now)).Select(row => row.At).Order()],
            [.. selection.Outcomes.Select(row => row.Row).Where(row => week.Includes(row.At, now))]);
    }
}

internal sealed record AuctionChallengeEvidence(DateTimeOffset[] Postings, AuctionOutcomeHistory.Observation[] Outcomes)
{
    internal decimal? SellThrough => Outcomes.Length == 0 ? null :
        100m * Outcomes.Count(row => row.Kind == AuctionMailKind.Sale) / Outcomes.Length;
}
