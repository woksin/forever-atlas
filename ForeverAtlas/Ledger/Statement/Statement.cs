using System.Globalization;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Statement;

/// <summary>
/// One realized cash flow. The signed amount is positive for income and negative for an expense.
/// A line that is not counted is listed but is in no total; the provenance says why and the linked key names the line it duplicates.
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
    bool IsSample = false,
    LedgerLineStatus Status = LedgerLineStatus.Counted,
    string? LinkedKey = null,
    string? Provenance = null)
{
    public string? AliasOrigin { get; init; }

    // Supplementary source metadata for matching opportunity plans and item acquisitions, not part of the statement API.
    internal int? ItemId { get; init; }
    internal long? ItemQuantity { get; init; }
    internal long ReturnedDepositCopper { get; init; }
    internal FarmCashLine? FarmCash { get; init; }
    internal TradeSide? TradeSide { get; init; }
}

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
/// The ledger of a workspace: realized cash flows from manual entries, farm sessions, manual market trades and auction invoices read from the mailbox, their totals, and,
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
    public JournalatorLedgerEvidence[] JournalatorEvidence { get; init; } = [];

    public int TotalJournalatorEvidence { get; init; }

    public int Offset { get; init; }

    public static ISubject<LedgerStatement> StatementForWorkspace(
        WorkspaceId workspaceId, IReadModels rm, GameRuleset? ruleset = null, int? offset = null, int? limit = null,
        string? orderBy = null, bool? descending = null, CharacterId? characterId = null, string? categoryOrder = null, string? locale = null)
    {
        var roster = limit is not null && orderBy == "character"
            ? rm.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null)
                .Select(rows => rows.ToDictionary(row => row.Id, row => row.Name.Value))
            : Observable.Return(new Dictionary<CharacterId, string>());
        var page = limit is { } size ? new LedgerLinePage(Math.Max(0, offset ?? 0), Math.Clamp(size, 1, 500),
            orderBy, descending ?? true, characterId, CategoryRanks(categoryOrder), locale is "nb" or "nb-NO") : null;

        return ObserveWorkspaceWithTransfers(workspaceId, rm, (entries, sessions, trades, reconciliation, auctionMail, journalator, transfers) =>
            (entries, sessions, trades, reconciliation, auctionMail, journalator, transfers))
            .CombineLatest(rm.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.LinkedInto != null),
                ObserveRulesetCharacters(workspaceId, rm, ruleset), roster,
                (rows, aliases, scope, names) => LedgerMath.BuildPaged(workspaceId, rows.entries, rows.sessions, rows.trades, rows.reconciliation,
                    rows.auctionMail, rows.journalator, rows.transfers, aliases, scope, page, names))
            .AsLiveQuery();
    }

    static string[] CategoryRanks(string? order) => order is { Length: <= 128 }
        ? order.Split(',', StringSplitOptions.RemoveEmptyEntries) : [];


    internal static IObservable<IReadOnlySet<CharacterId>?> ObserveRulesetCharacters(WorkspaceId workspaceId, IReadModels rm, GameRuleset? ruleset) =>
        ruleset is null ? Observable.Return<IReadOnlySet<CharacterId>?>(null) :
            rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId)
                .Select(characters => (IReadOnlySet<CharacterId>?)characters
                    .Where(character => string.Equals(character.Ruleset.Value, ruleset.Value, StringComparison.OrdinalIgnoreCase))
                    .Select(character => character.Id).ToHashSet());

    internal static ISubject<T> ObserveWorkspaceWithTransfers<T>(WorkspaceId workspaceId, IReadModels rm,
        Func<IEnumerable<LedgerEntry>, IEnumerable<FarmSessionView>, IEnumerable<PositionCashFlows>, LedgerReconciliation?, IEnumerable<AuctionMailOutcome>, IEnumerable<JournalatorCharacterLog>, IEnumerable<OwnMailTransfer>, T> select) =>
        ObserveWorkspace(workspaceId, rm, (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
                (entries, sessions, trades, reconciliation, auctionMail, journalator))
            .CombineLatest(rm.Observe<OwnMailTransfer>(transfer => transfer.WorkspaceId == workspaceId),
                (sources, transfers) => select(sources.entries, sources.sessions, sources.trades, sources.reconciliation, sources.auctionMail, sources.journalator, transfers))
            .AsLiveQuery();

    internal static ISubject<LedgerLine[]> ObserveLines(WorkspaceId workspaceId, IReadModels models) =>
        ObserveWorkspace<LedgerLine[]>(workspaceId, models, (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
            LedgerMath.Lines(entries, sessions, trades, reconciliation, auctionMail, journalator));

    internal static async Task<LedgerLine[]> ReadLines(WorkspaceId workspaceId, IReadModels models, CancellationToken cancellationToken) =>
        await ObserveLines(workspaceId, models).FirstAsync().Timeout(TimeSpan.FromSeconds(15)).ToTask(cancellationToken);

    internal static ISubject<T> ObserveWorkspace<T>(WorkspaceId workspaceId, IReadModels rm,
        Func<IEnumerable<LedgerEntry>, IEnumerable<FarmSessionView>, IEnumerable<PositionCashFlows>, LedgerReconciliation?, IEnumerable<AuctionMailOutcome>, IEnumerable<JournalatorCharacterLog>, T> select) =>
        rm.Observe<LedgerEntry>(entry => entry.WorkspaceId == workspaceId)
            .CombineLatest(
                rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId),
                rm.Observe<PositionCashFlows>(flows => flows.WorkspaceId == workspaceId),
                rm.Observe<LedgerReconciliation>(reconciliation => reconciliation.WorkspaceId == workspaceId),
                rm.Observe<AuctionMailOutcome>(outcome => outcome.WorkspaceId == workspaceId),
                rm.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
                (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
                    select(entries, sessions.Select(FarmSessionMath.ToView), trades, reconciliation.FirstOrDefault(), auctionMail, journalator.FirstOrDefault()?.Logs ?? []))
            .AsLiveQuery();
}

internal sealed record LedgerLinePage(int Offset, int Limit, string? SortBy, bool Descending, CharacterId? CharacterId,
    string[] CategoryRanks, bool IsNorwegian)
{
    public (LedgerLine[] Rows, int Total) Read(LedgerLine[] lines, IReadOnlyDictionary<CharacterId, string> roster)
    {
        var matches = CharacterId is null ? lines : lines.Where(line => line.CharacterId == CharacterId).ToArray();
        var names = StringComparer.Create(CultureInfo.GetCultureInfo(IsNorwegian ? "nb-NO" : "en-US"), ignoreCase: true);
        var ordered = SortBy switch
        {
            "amount" => Sort(matches, line => line.SignedCopper),
            "category" => Sort(matches, line => CategoryRank(line.Category)),
            "character" => Sort(matches, line => line.CharacterId is { } id
                ? roster.GetValueOrDefault(id) ?? (IsNorwegian ? "Ukjent karakter" : "Unknown character")
                : IsNorwegian ? "Konto" : "Account", names),
            _ => Sort(matches, line => line.At)
        };
        return ([.. ordered.ThenBy(line => line.Key, StringComparer.Ordinal).Skip(Offset).Take(Limit)], matches.Length);
    }

    int CategoryRank(LedgerCategory category) => Array.IndexOf(CategoryRanks, ((int)category).ToString(CultureInfo.InvariantCulture)) is var rank && rank >= 0
        ? rank : CategoryRanks.Length + (int)category;

    IOrderedEnumerable<LedgerLine> Sort<T>(IEnumerable<LedgerLine> lines, Func<LedgerLine, T> key, IComparer<T>? comparer = null) =>
        Descending ? lines.OrderByDescending(key, comparer) : lines.OrderBy(key, comparer);
}

/// <summary>
/// Builds the ledger from realized facts. Sums are done here, in copper, never in the client.
/// </summary>
public static class LedgerMath
{
    // The newest lines are listed; totals cover all non-sample lines.
    const int ListedLines = 500;

    public static LedgerStatement Build(
        WorkspaceId workspaceId,
        IEnumerable<LedgerEntry> entries,
        IEnumerable<FarmSessionView> sessions,
        IEnumerable<PositionCashFlows>? trades = null,
        LedgerReconciliation? reconciliation = null,
        IEnumerable<AuctionMailOutcome>? auctionMail = null,
        IEnumerable<JournalatorCharacterLog>? journalator = null,
        IEnumerable<OwnMailTransfer>? ownTransfers = null,
        IEnumerable<CharacterDetail>? aliases = null,
        IReadOnlySet<CharacterId>? rulesetCharacters = null) =>
        BuildPaged(workspaceId, entries, sessions, trades, reconciliation, auctionMail, journalator, ownTransfers,
            aliases, rulesetCharacters, null, new Dictionary<CharacterId, string>());

    internal static LedgerStatement BuildPaged(
        WorkspaceId workspaceId, IEnumerable<LedgerEntry> entries, IEnumerable<FarmSessionView> sessions,
        IEnumerable<PositionCashFlows>? trades, LedgerReconciliation? reconciliation, IEnumerable<AuctionMailOutcome>? auctionMail,
        IEnumerable<JournalatorCharacterLog>? journalator, IEnumerable<OwnMailTransfer>? ownTransfers,
        IEnumerable<CharacterDetail>? aliases, IReadOnlySet<CharacterId>? rulesetCharacters, LedgerLinePage? page,
        IReadOnlyDictionary<CharacterId, string> roster)
    {
        var linked = (aliases ?? []).Where(row => row.LinkedInto is not null).ToDictionary(row => row.Id);
        var farmed = sessions.ToArray();
        var invoices = auctionMail?.ToArray() ?? [];
        var imported = JournalatorLedgerRows.Build(journalator ?? [], invoices, farmed);
        var remapped = CollectLines(entries, farmed, trades ?? [], reconciliation, invoices, imported.Cash, ownTransfers ?? [])
            .Select(line => RemapAlias(line, linked)).ToArray();
        var remappedSessions = farmed
            .Select(session => session.CharacterId is { } id && linked.TryGetValue(id, out var alias)
                ? session with { CharacterId = alias.LinkedInto }
                : session).ToArray();
        // Alias lines are attributed to the kept character first; the ruleset filter then applies to the kept character.
        var (visibleLines, visibleSessions, evidence) = FilterByRuleset(remapped, remappedSessions, imported.Evidence, rulesetCharacters);
        // Only counted lines are in a total: a linked duplicate, an internal transfer or a pending sale is listed but never summed.
        var lines = visibleLines.Where(IsCounted).ToArray();
        var actualSessions = visibleSessions.Where(session => !session.IsSample).ToArray();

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

        (LedgerLine[] Rows, int Total) listed = page?.Read(visibleLines, roster) ?? ([.. visibleLines.OrderByDescending(line => line.At).Take(ListedLines)], visibleLines.Length);
        return new(
            workspaceId,
            new(
                null,
                lines.Where(line => line.SignedCopper > 0).Sum(line => line.SignedCopper),
                -lines.Where(line => line.SignedCopper < 0).Sum(line => line.SignedCopper),
                lines.Sum(line => line.SignedCopper),
                estimates.Count == 0 ? null : estimates.Values.Sum()),
            characters,
            [.. ByCategory(lines)],
            listed.Rows,
            listed.Total,
            actualSessions.Sum(session => session.UnpricedLootLines),
            visibleSessions.Any(session => session.IsSample))
        {
            Offset = page?.Offset ?? 0,
            JournalatorEvidence = [.. evidence.OrderByDescending(row => row.At).ThenBy(row => row.Key).Take(ListedLines)],
            TotalJournalatorEvidence = evidence.Count
        };
    }

    // Keep duplicate and transfer decisions from the full workspace, then filter before totaling or capping rows.
    static (LedgerLine[] Lines, FarmSessionView[] Sessions, IReadOnlyList<JournalatorLedgerEvidence> Evidence) FilterByRuleset(
        LedgerLine[] lines, FarmSessionView[] sessions, IReadOnlyList<JournalatorLedgerEvidence> evidence, IReadOnlySet<CharacterId>? scope) =>
        scope is null ? (lines, sessions, evidence) : (
            [.. lines.Where(line => InRuleset(line.CharacterId, scope))],
            [.. sessions.Where(session => InRuleset(session.CharacterId, scope))],
            [.. evidence.Where(row => scope.Contains(row.CharacterId))]);

    internal static bool InRuleset(CharacterId? character, IReadOnlySet<CharacterId>? scope) =>
        scope is null || (character is not null && scope.Contains(character));

    internal static LedgerLine RemapAlias(LedgerLine line, IReadOnlyDictionary<CharacterId, CharacterDetail> aliases) =>
        line.CharacterId is { } id && aliases.TryGetValue(id, out var alias)
            ? line with { CharacterId = alias.LinkedInto, AliasOrigin = alias.Name.Value }
            : line;

    internal static bool IsCounted(LedgerLine line) => !line.IsSample && line.Status == LedgerLineStatus.Counted;

    internal static IEnumerable<LedgerCategoryTotal> ByCategory(IEnumerable<LedgerLine> lines) =>
        lines.GroupBy(line => (line.Category, line.Direction))
            .Select(group => new LedgerCategoryTotal(group.Key.Category, group.Key.Direction, group.Sum(line => Math.Abs(line.SignedCopper)), group.Count()))
            .OrderByDescending(total => total.Copper);

    /// <summary>
    /// Every realized cash flow of the workspace, each marked with whether it is counted. A link whose primary line no longer exists
    /// (a voided entry) excludes nothing, so the remaining record keeps the cash in the totals.
    /// </summary>
    public static LedgerLine[] Lines(
        IEnumerable<LedgerEntry> entries,
        IEnumerable<FarmSessionView> sessions,
        IEnumerable<PositionCashFlows> trades,
        LedgerReconciliation? reconciliation,
        IEnumerable<AuctionMailOutcome>? auctionMail = null,
        IEnumerable<JournalatorCharacterLog>? journalator = null,
        IEnumerable<OwnMailTransfer>? ownTransfers = null)
    {
        var invoices = auctionMail?.ToArray() ?? [];
        var farmed = sessions.ToArray();
        return CollectLines(entries, farmed, trades, reconciliation, invoices, JournalatorLedgerRows.Build(journalator ?? [], invoices, farmed).Cash, ownTransfers ?? []);
    }

    static LedgerLine[] CollectLines(
        IEnumerable<LedgerEntry> entries,
        IEnumerable<FarmSessionView> sessions,
        IEnumerable<PositionCashFlows> trades,
        LedgerReconciliation? reconciliation,
        IEnumerable<AuctionMailOutcome> auctionMail,
        IEnumerable<LedgerLine> importedCash,
        IEnumerable<OwnMailTransfer> ownTransfers)
    {
        LedgerLine[] raw =
        [
            .. entries.Where(entry => !entry.IsVoided).Select(FromEntry),
            .. sessions.SelectMany(FromSession),
            .. trades.SelectMany(FromTrades),
            .. FromAuctionMail(auctionMail),
            .. importedCash,
            .. ownTransfers.SelectMany(FromOwnMailTransfer)
        ];
        if (reconciliation is null)
        {
            return raw;
        }

        var byKey = raw.Where(line => !line.IsSample && line.Origin is not (LedgerOrigin.Gdkp or LedgerOrigin.GroupSplit or LedgerOrigin.OwnMailTransfer)).DistinctBy(line => line.Key).ToDictionary(line => line.Key);
        var primaries = reconciliation.Links
            .Where(link => byKey.ContainsKey(link.PrimaryKey) && byKey.ContainsKey(link.SecondaryKey))
            .GroupBy(link => link.SecondaryKey)
            .ToDictionary(group => group.Key, group => byKey[group.First().PrimaryKey]);
        var transfers = reconciliation.InternalTransfers.ToHashSet();

        return [.. raw.Select(line =>
        {
            // Pending sales are not cash yet. GDKP and observed own mail stay separate from manual reconciliation.
            if (!CanReconcile(line))
            {
                return line;
            }

            if (primaries.TryGetValue(line.Key, out var primary))
            {
                return line with
                {
                    Status = LedgerLineStatus.LinkedDuplicate,
                    LinkedKey = primary.Key,
                    Provenance = $"Same cash movement as a {Source(primary.Origin)} line from {primary.At.UtcDateTime:yyyy-MM-dd HH:mm} UTC, which is counted. You linked them."
                };
            }

            return transfers.Contains(line.Key)
                ? line with { Status = LedgerLineStatus.InternalTransfer, Provenance = "Transfer between your own characters. You marked it, so it is not income or expense." }
                : line;
        })];
    }

    static string Source(LedgerOrigin origin) => origin switch
    {
        LedgerOrigin.ManualEntry => "manual entry",
        LedgerOrigin.GroupSplit => "group split payout",
        LedgerOrigin.FarmSession => "farm session",
        LedgerOrigin.AuctionMail => "auction mail",
        LedgerOrigin.Journalator => "Journalator",
        _ => "market trade"
    };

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

    static bool CanReconcile(LedgerLine line) => !line.IsSample && line.Status != LedgerLineStatus.Pending &&
        line.Origin is not (LedgerOrigin.Gdkp or LedgerOrigin.GroupSplit or LedgerOrigin.OwnMailTransfer);

    static IEnumerable<LedgerLine> FromOwnMailTransfer(OwnMailTransfer transfer)
    {
        var receipt = transfer.Receipt;
        var items = receipt.Items.Length == 0 ? null : string.Join(", ", receipt.Items.GroupBy(item => item.ItemId)
            .OrderBy(group => group.Key).Select(group => FormattableString.Invariant($"{group.Sum(item => (long)item.Quantity)} × #{group.Key}")));
        const string Provenance = "Both sending and inbox pickup were observed. This move between your own characters is not income or expense.";
        var key = $"own-mail:{transfer.Id.Value:N}";
        yield return new($"{key}:sent", LedgerOrigin.OwnMailTransfer, transfer.Id.Value, transfer.Sender, receipt.CompletedAt,
            CashDirection.Expense, LedgerCategory.Mail, -receipt.Copper, items, Status: LedgerLineStatus.InternalTransfer, Provenance: Provenance);
        yield return new($"{key}:received", LedgerOrigin.OwnMailTransfer, transfer.Id.Value, transfer.Recipient, receipt.CompletedAt,
            CashDirection.Income, LedgerCategory.Mail, receipt.Copper, items, Status: LedgerLineStatus.InternalTransfer, Provenance: Provenance);
    }

    static LedgerLine FromEntry(LedgerEntry entry) => new(
        entry.Category == LedgerCategory.Gdkp ? CashFlowKeys.Gdkp(entry.Id.Value) : $"entry:{entry.Id.Value:N}",
        entry.Category switch
        {
            LedgerCategory.Gdkp => LedgerOrigin.Gdkp,
            LedgerCategory.GroupSplitPayout => LedgerOrigin.GroupSplit,
            _ => LedgerOrigin.ManualEntry
        },
        entry.Id.Value,
        entry.CharacterId,
        entry.HappenedAt,
        entry.Direction,
        entry.Category,
        entry.Direction == CashDirection.Income ? entry.Amount.Value : -entry.Amount.Value,
        entry.Description);

    static IEnumerable<LedgerLine> FromSession(FarmSessionView session) =>
        session.Cash.Select((cash, index) => new LedgerLine(
            CashFlowKeys.Farm(session.Id.Value, index),
            LedgerOrigin.FarmSession,
            session.Id.Value,
            session.CharacterId,
            cash.At,
            cash.Kind == FarmCashKind.Cost ? CashDirection.Expense : CashDirection.Income,
            Category(cash),
            cash.Kind == FarmCashKind.Cost ? -cash.Amount.Value : cash.Amount.Value,
            cash.Description ?? session.RouteName,
            session.IsSample) { ItemId = cash.ItemId, FarmCash = cash });

    static IEnumerable<LedgerLine> FromTrades(PositionCashFlows flows) =>
        flows.Lines.Select((trade, index) => new LedgerLine(
            CashFlowKeys.Trade(flows.Id.Value, index),
            LedgerOrigin.MarketTrade,
            flows.Id.Value,
            null,
            trade.At,
            trade.SignedCopper < 0 ? CashDirection.Expense : CashDirection.Income,
            trade.Side == TradeSide.Buy ? LedgerCategory.Purchase : LedgerCategory.Trade,
            trade.SignedCopper,
            $"{(trade.Side == TradeSide.Buy ? "Bought" : "Sold")} {trade.Quantity} × {trade.ItemName}")
        {
            ItemId = trade.ItemId, ItemQuantity = trade.Quantity, TradeSide = trade.Side
        });

    /// <summary>
    /// A sale is its net proceeds, a purchase its cost. A pending notice and the later invoice are two mails for one sale,
    /// so a notice is dropped once an invoice with the same character, item and amounts has been seen.
    /// </summary>
    static IEnumerable<LedgerLine> FromAuctionMail(IEnumerable<AuctionMailOutcome> outcomes)
    {
        var all = outcomes.OrderBy(outcome => outcome.ObservedAt).ThenBy(outcome => outcome.Id.Value).ToArray();
        var settled = all.Where(outcome => !outcome.IsPending).GroupBy(SaleOf).ToDictionary(group => group.Key, group => group.Count());
        foreach (var outcome in all)
        {
            if (outcome.IsPending && settled.GetValueOrDefault(SaleOf(outcome)) > 0)
            {
                settled[SaleOf(outcome)]--;
                continue;
            }

            yield return MailLine(outcome, outcome.Kind == AuctionMailKind.Sale);
        }
    }

    static LedgerLine MailLine(AuctionMailOutcome outcome, bool sale) => new(
        CashFlowKeys.Mail(outcome.Id.Value),
        LedgerOrigin.AuctionMail,
        outcome.Id.Value,
        outcome.CharacterId,
        outcome.ObservedAt,
        sale ? CashDirection.Income : CashDirection.Expense,
        sale ? LedgerCategory.AuctionSale : LedgerCategory.Purchase,
        outcome.SignedCopper,
        MailDescription(outcome, sale ? "Sold" : "Bought"),
        outcome.IsSample,
        outcome.IsPending ? LedgerLineStatus.Pending : LedgerLineStatus.Counted,
        Provenance: MailProvenance(outcome.IsPending, sale))
    {
        ItemId = outcome.ItemId?.Value, ItemQuantity = outcome.Quantity, ReturnedDepositCopper = sale ? outcome.DepositCopper : 0
    };

    static string? MailDescription(AuctionMailOutcome outcome, string verb) => outcome switch
    {
        { ItemName: null } => null,
        { Quantity: { } quantity } => $"{verb} {quantity} × {outcome.ItemName}",
        _ => $"{verb} {outcome.ItemName}"
    };

    static string MailProvenance(bool pending, bool sale)
    {
        if (pending)
        {
            return "The sale was still pending in the mailbox when the addon read it. The money had not arrived, so it is not counted.";
        }

        const string Read = "Read from an auction invoice in the mailbox, on the date the addon first saw it.";
        return sale ? $"{Read} The amount is what the mail delivered: price plus returned deposit minus the auction house cut." : Read;
    }

    static (Guid Character, AuctionMailKind Kind, string? Item, long Gross, long Deposit, long Fee) SaleOf(AuctionMailOutcome outcome) =>
        (outcome.CharacterId.Value, outcome.Kind, outcome.ItemName, outcome.GrossCopper, outcome.DepositCopper, outcome.FeeCopper);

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
