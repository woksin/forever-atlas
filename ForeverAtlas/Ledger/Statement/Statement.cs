using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Statement;

/// <summary>
/// One realized cash flow. The signed amount is positive for income and negative for an expense.
/// </summary>
public record LedgerLine(
    string Key,
    LedgerOrigin Origin,
    Guid OriginId,
    CharacterId? CharacterId,
    DateTimeOffset At,
    CashDirection Direction,
    LedgerCategory Category,
    long SignedCopper,
    string? Description,
    bool IsSample = false);

/// <summary>
/// Realized totals for one character, or for cash flows not tied to a character when the character is null.
/// The estimate of unsold farm loot is reported beside them and is never part of the net.
/// </summary>
public record LedgerTotals(
    CharacterId? CharacterId,
    long IncomeCopper,
    long ExpenseCopper,
    long NetCopper,
    long? EstimatedUnsoldLootCopper);

public record LedgerCategoryTotal(LedgerCategory Category, CashDirection Direction, long Copper, int Entries);

/// <summary>
/// The ledger of a workspace: realized cash flows from manual entries and farm sessions, their totals, and,
/// kept apart, the estimated value of farm loot that has not been sold.
/// </summary>
[ReadModel]
public record LedgerStatement(
    WorkspaceId WorkspaceId,
    LedgerTotals Account,
    IEnumerable<LedgerTotals> PerCharacter,
    IEnumerable<LedgerCategoryTotal> ByCategory,
    IEnumerable<LedgerLine> Lines,
    int TotalLines,
    int UnpricedLootLines,
    bool ContainsSampleData = false)
{
    public static ISubject<LedgerStatement> StatementForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<LedgerEntry>(entry => entry.WorkspaceId == workspaceId)
            .CombineLatest(
                rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId),
                (entries, sessions) => LedgerMath.Build(workspaceId, entries, sessions.Select(FarmSessionMath.ToView)))
            .AsLiveQuery();
}

/// <summary>
/// Builds the ledger from realized facts. Sums are done here, in copper, never in the client.
/// </summary>
public static class LedgerMath
{
    // The newest lines are listed; totals cover all non-sample lines.
    const int ListedLines = 500;

    public static LedgerStatement Build(WorkspaceId workspaceId, IEnumerable<LedgerEntry> entries, IEnumerable<FarmSessionView> sessions)
    {
        var farmed = sessions.ToArray();
        LedgerLine[] allLines =
        [
            .. entries.Where(entry => !entry.IsVoided).Select(FromEntry),
            .. farmed.SelectMany(FromSession)
        ];
        var lines = allLines.Where(line => !line.IsSample).ToArray();
        var actualSessions = farmed.Where(session => !session.IsSample).ToArray();

        // Only a valued session has an estimate; unvalued sessions leave it unknown rather than zero.
        var estimates = actualSessions
            .Where(session => session.ProvisionalLootCopper is not null)
            .GroupBy(session => session.CharacterId?.Value)
            .ToDictionary(group => group.Key ?? Guid.Empty, group => group.Sum(session => session.ProvisionalLootCopper!.Value));

        var characters = lines.Select(line => line.CharacterId?.Value)
            .Concat(actualSessions.Select(session => session.CharacterId?.Value))
            .Distinct()
            .Select(id => Totals(id is null ? null : new CharacterId(id.Value), lines.Where(line => line.CharacterId?.Value == id), estimates))
            .OrderByDescending(totals => totals.NetCopper)
            .ToArray();

        return new(
            workspaceId,
            new(
                null,
                lines.Where(line => line.SignedCopper > 0).Sum(line => line.SignedCopper),
                -lines.Where(line => line.SignedCopper < 0).Sum(line => line.SignedCopper),
                lines.Sum(line => line.SignedCopper),
                estimates.Count == 0 ? null : estimates.Values.Sum()),
            characters,
            [.. lines.GroupBy(line => (line.Category, line.Direction))
                .Select(group => new LedgerCategoryTotal(group.Key.Category, group.Key.Direction, group.Sum(line => Math.Abs(line.SignedCopper)), group.Count()))
                .OrderByDescending(total => total.Copper)],
            [.. allLines.OrderByDescending(line => line.At).Take(ListedLines)],
            allLines.Length,
            actualSessions.Sum(session => session.UnpricedLootLines),
            farmed.Any(session => session.IsSample));
    }

    static LedgerTotals Totals(CharacterId? characterId, IEnumerable<LedgerLine> lines, Dictionary<Guid, long> estimates)
    {
        var own = lines.ToArray();
        return new(
            characterId,
            own.Where(line => line.SignedCopper > 0).Sum(line => line.SignedCopper),
            -own.Where(line => line.SignedCopper < 0).Sum(line => line.SignedCopper),
            own.Sum(line => line.SignedCopper),
            estimates.TryGetValue(characterId?.Value ?? Guid.Empty, out var estimate) ? estimate : null);
    }

    static LedgerLine FromEntry(LedgerEntry entry) => new(
        $"entry:{entry.Id.Value:N}",
        LedgerOrigin.ManualEntry,
        entry.Id.Value,
        entry.CharacterId,
        entry.HappenedAt,
        entry.Direction,
        entry.Category,
        entry.Direction == CashDirection.Income ? entry.Amount.Value : -entry.Amount.Value,
        entry.Description);

    static IEnumerable<LedgerLine> FromSession(FarmSessionView session) =>
        session.Cash.Select((cash, index) => new LedgerLine(
            $"farm:{session.Id.Value:N}:{index}",
            LedgerOrigin.FarmSession,
            session.Id.Value,
            session.CharacterId,
            cash.At,
            cash.Kind == FarmCashKind.Cost ? CashDirection.Expense : CashDirection.Income,
            Category(cash),
            cash.Kind == FarmCashKind.Cost ? -cash.Amount.Value : cash.Amount.Value,
            cash.Description ?? session.RouteName,
            session.IsSample));

    static LedgerCategory Category(FarmCashLine cash) => cash.Kind switch
    {
        FarmCashKind.RawGold => LedgerCategory.RawGold,
        FarmCashKind.Sale => cash.Channel switch
        {
            FarmSaleChannel.Vendor => LedgerCategory.VendorSale,
            FarmSaleChannel.Auction => LedgerCategory.AuctionSale,
            _ => LedgerCategory.Trade
        },
        _ => cash.CostCategory switch
        {
            FarmCostCategory.Repairs => LedgerCategory.Repairs,
            FarmCostCategory.Consumables => LedgerCategory.Consumables,
            FarmCostCategory.Ammo => LedgerCategory.Ammo,
            FarmCostCategory.Travel => LedgerCategory.Travel,
            FarmCostCategory.Deposits => LedgerCategory.Deposits,
            _ => LedgerCategory.Other
        }
    };
}
