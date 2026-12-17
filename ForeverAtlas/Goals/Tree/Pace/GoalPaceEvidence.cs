using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree.Pace;

internal sealed record GoalPaceEvidence(
    CharacterDirectoryEntry[] Directory,
    CharacterDetail[] Roster,
    IEnumerable<CharacterPlayedTime> Played,
    CharacterPaceHistory History,
    IEnumerable<ProfessionObservationHistory> Professions,
    GoldPaceEvidence Gold)
{
    internal static IObservable<GoalPaceEvidence> Observe(WorkspaceId workspace, IReadModels rm, bool includeGold)
    {
        var roster = rm.Observe<CharacterDetail>(row => row.WorkspaceId == workspace);
        var directory = rm.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspace && row.RetiredAt == null);
        var history = roster.CombineLatest(directory, (characters, rows) => characters.Select(character => character.Id)
                .Concat(rows.Select(row => row.Id)).Distinct().OrderBy(id => id.Value).ToArray())
            .DistinctUntilChanged(ids => string.Join(',', ids.Select(id => id.Value)))
            .Select(ids => CharacterPaceHistory.Observe(ids, rm))
            .Switch();
        return Observable.CombineLatest(
            directory, roster, rm.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspace), history,
            rm.Observe<ProfessionObservationHistory>(row => row.WorkspaceId == workspace),
            includeGold ? GoldPaceEvidence.Observe(workspace, rm) : Observable.Return(GoldPaceEvidence.Empty),
            (rows, characters, played, histories, professions, gold) =>
                new GoalPaceEvidence(PinnedSections.Apply(rows, characters), [.. characters], played, histories, professions, gold));
    }
}

internal sealed record CharacterPaceHistory(IEnumerable<CharacterJourney> Journeys, IEnumerable<ReputationObservationHistory> Reputation)
{
    internal static IObservable<CharacterPaceHistory> Observe(CharacterId[] workspaceCharacters, IReadModels rm) =>
        workspaceCharacters.Length == 0 ? Observable.Return(new CharacterPaceHistory([], [])) : Observable.CombineLatest(
            // These older rows have no WorkspaceId. Query only IDs obtained from this workspace's roster.
            rm.Observe<CharacterJourney>(row => workspaceCharacters.Contains(row.Id)),
            rm.Observe<ReputationObservationHistory>(row => workspaceCharacters.Contains(row.Id)),
            (journeys, reputation) => new CharacterPaceHistory(journeys, reputation));
}

internal sealed record GoldPaceEvidence(GoldGoalBook? Book, LedgerLine[] Counted)
{
    internal static readonly GoldPaceEvidence Empty = new(null, []);

    internal static IObservable<GoldPaceEvidence> Observe(WorkspaceId workspace, IReadModels rm) => Observable.CombineLatest(
        rm.Observe<GoldGoalBook>(book => book.Id == workspace && !book.IsDeleted),
        rm.Observe<LedgerEntry>(row => row.WorkspaceId == workspace),
        rm.Observe<FarmSession>(row => row.WorkspaceId == workspace),
        rm.Observe<PositionCashFlows>(row => row.WorkspaceId == workspace),
        rm.Observe<LedgerReconciliation>(row => row.WorkspaceId == workspace),
        rm.Observe<AuctionMailOutcome>(row => row.WorkspaceId == workspace),
        (books, entries, sessions, trades, reconciliation, mail) => new GoldPaceEvidence(books.FirstOrDefault(),
            GoldGoalMath.CountedLedgerLines(entries, sessions.Select(FarmSessionMath.ToView), trades, reconciliation.FirstOrDefault(), mail)));
}
