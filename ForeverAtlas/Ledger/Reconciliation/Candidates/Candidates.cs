using System.Reactive.Linq;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation.Candidates;

/// <summary>
/// Two cash flows from different sources that look like one movement: same direction and amount, a compatible character,
/// close in time. It is a suggestion only; the user decides whether they are the same.
/// </summary>
public record DuplicateCandidate(string PairKey, LedgerLine First, LedgerLine Second, long ApartSeconds);

/// <summary>A link the user made, with both lines so the provenance stays visible. The primary is null when its record is gone.</summary>
public record LinkedCashFlow(LedgerLine? Primary, LedgerLine Secondary, DateTimeOffset LinkedAt);

/// <summary>
/// What can be reconciled in a workspace: suggested duplicates across the ledger sources and the links already made.
/// </summary>
[ReadModel]
public record ReconciliationView(
    WorkspaceId WorkspaceId,
    IEnumerable<DuplicateCandidate> Candidates,
    IEnumerable<LinkedCashFlow> Links,
    int DismissedPairs,
    int WindowHours)
{
    public static ISubject<ReconciliationView> ViewForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<LedgerEntry>(entry => entry.WorkspaceId == workspaceId)
            .CombineLatest(
                rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId),
                rm.Observe<PositionCashFlows>(flows => flows.WorkspaceId == workspaceId),
                rm.Observe<LedgerReconciliation>(reconciliation => reconciliation.WorkspaceId == workspaceId),
                rm.Observe<AuctionMailOutcome>(outcome => outcome.WorkspaceId == workspaceId),
                rm.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
                (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
                    ReconciliationMath.Build(workspaceId, entries, sessions.Select(FarmSessionMath.ToView), trades, reconciliation.FirstOrDefault(), auctionMail, journalator.FirstOrDefault()?.Logs))
            .AsLiveQuery();
}

/// <summary>
/// Finds candidate duplicates. Nothing is merged here: a candidate leaves the list only when the user links or dismisses it.
/// </summary>
public static class ReconciliationMath
{
    /// <summary>Mail can arrive well after a sale, so the window is wide; the amount and character must still agree exactly.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(48);

    const int ListedCandidates = 200;

    public static ReconciliationView Build(
        WorkspaceId workspaceId,
        IEnumerable<LedgerEntry> entries,
        IEnumerable<FarmSessionView> sessions,
        IEnumerable<PositionCashFlows> trades,
        LedgerReconciliation? reconciliation,
        IEnumerable<AuctionMailOutcome>? auctionMail = null,
        IEnumerable<JournalatorCharacterLog>? journalator = null)
    {
        var lines = LedgerMath.Lines(entries, sessions, trades, reconciliation, auctionMail, journalator).Where(line => !line.IsSample).ToArray();
        var byKey = lines.DistinctBy(line => line.Key).ToDictionary(line => line.Key);
        var links = reconciliation?.Links
            .Where(link => byKey.TryGetValue(link.SecondaryKey, out var secondary) && secondary.Status == LedgerLineStatus.LinkedDuplicate)
            .Select(link => new LinkedCashFlow(byKey.GetValueOrDefault(link.PrimaryKey), byKey[link.SecondaryKey], link.LinkedAt))
            .OrderByDescending(link => link.LinkedAt)
            .ToArray() ?? [];
        return new(workspaceId, Candidates(lines, reconciliation), links, reconciliation?.DismissedPairs.Count() ?? 0, (int)Window.TotalHours);
    }

    public static DuplicateCandidate[] Candidates(IReadOnlyCollection<LedgerLine> lines, LedgerReconciliation? reconciliation)
    {
        var dismissed = reconciliation?.DismissedPairs.ToHashSet() ?? [];
        var open = lines
            .Where(line => line.Origin is not (LedgerOrigin.Gdkp or LedgerOrigin.GroupSplit) && line.Status == LedgerLineStatus.Counted && line.SignedCopper != 0 && reconciliation?.IsLinked(line.Key) != true)
            .OrderBy(line => line.Origin)
            .ThenBy(line => line.Key, StringComparer.Ordinal)
            .ToArray();

        return [.. open
            .GroupBy(line => (line.Direction, Amount: Math.Abs(line.SignedCopper)))
            .SelectMany(group => Pairs(group.ToArray()))
            .Where(pair => !dismissed.Contains(pair.PairKey))
            .OrderBy(pair => pair.ApartSeconds)
            .ThenBy(pair => pair.PairKey, StringComparer.Ordinal)
            .Take(ListedCandidates)];
    }

    static IEnumerable<DuplicateCandidate> Pairs(LedgerLine[] sameMovement)
    {
        for (var first = 0; first < sameMovement.Length; first++)
        {
            for (var second = first + 1; second < sameMovement.Length; second++)
            {
                var left = sameMovement[first];
                var right = sameMovement[second];
                var apart = (left.At - right.At).Duration();
                if (left.Origin != right.Origin && SameCharacter(left, right) && apart <= Window)
                {
                    yield return new(CashFlowKeys.PairKey(left.Key, right.Key), left, right, (long)apart.TotalSeconds);
                }
            }
        }
    }

    // A line without a character (an account-level entry or a market trade) may belong to any character, so it can match one.
    static bool SameCharacter(LedgerLine left, LedgerLine right) =>
        left.CharacterId is null || right.CharacterId is null || left.CharacterId.Value == right.CharacterId.Value;
}
