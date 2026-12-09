using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Market.Portfolio.Positions;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Portfolio.TradePerformance;

public record RealizedAuctionSales(
    int Invoices,
    long? UnitsSold,
    decimal GrossCopper,
    decimal FeesCopper,
    decimal ReturnedDepositCopper,
    decimal NetCopper,
    decimal? CostBasisCopper,
    decimal? MarginCopper);

public record CurrentManualHolding(
    long Quantity,
    long CostBasisCopper,
    decimal? UnrealizedCopper,
    DateTimeOffset? ReferenceObservedAt,
    bool IsFixture);

public record ItemTradingPerformance(
    string Key,
    string Market,
    int? ItemId,
    string ItemName,
    RealizedAuctionSales? Sales,
    int ListingsPastScheduledEnd,
    CurrentManualHolding? Holding);

/// <summary>Trading results by item and market, composed on read without changing the ledger or manual positions.</summary>
[ReadModel]
public record TradePerformance(string FromDate, string ThroughDate, IEnumerable<ItemTradingPerformance> Rows, string? InputError = null)
{
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<TradePerformance> TradePerformanceInWorkspace(
        WorkspaceId workspaceId, int days, string timeZoneId, IReadModels rm, TimeProvider clock)
    {
        if (days is not (7 or 30 or 90))
        {
            return new BehaviorSubject<TradePerformance>(new(string.Empty, string.Empty, [], "Choose 7, 30 or 90 days."));
        }

        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return new BehaviorSubject<TradePerformance>(new(string.Empty, string.Empty, [], "Enter a recognized time zone."));
        }

        var history = LedgerStatement.ObserveWorkspace(workspaceId, rm, (entries, sessions, trades, reconciliation, invoices, journalator) =>
            TradingHistory.FromLedger(entries, sessions, trades, reconciliation, invoices, journalator));
        var characters = rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null);
        return rm.Observe<Position>(position => position.WorkspaceId == workspaceId)
            .Publish(positions => Observable.CombineLatest(
                positions, positions.Select(HeldMarkets).DistinctUntilChanged(EqualityComparer<MarketKey[]>.Create((left, right) => left.SequenceEqual(right)))
                    .Select(markets => ObservePrices(markets, rm)).Switch(),
                characters, history, Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (holdings, prices, roster, cash, _) => TradingPerformanceMath.Build(days, zone, clock.GetUtcNow(), holdings, prices, roster, cash)))
            .AsLiveQuery();
    }

    static MarketKey[] HeldMarkets(IEnumerable<Position> positions) => positions.Where(position => position.Quantity > 0)
        .Select(position => position.MarketKey).Distinct().OrderBy(key => key.Value, StringComparer.Ordinal).ToArray();

    static IObservable<IEnumerable<ItemPrice>> ObservePrices(MarketKey[] markets, IReadModels rm) => markets.Length == 0
        ? Observable.Return(Enumerable.Empty<ItemPrice>())
        : Observable.CombineLatest<IEnumerable<ItemPrice>>(markets.Select(market => ItemPrice.ObservePricesInMarket(market, rm)))
            .Select(prices => prices.SelectMany(house => house));
}

internal record TradingHistory((PositionId PositionId, TradeCashLine Trade, int Index)[] Trades, AuctionMailOutcome[] Invoices)
{
    public (CharacterId Character, JournalatorLogRow Row)[] Journalator { get; init; } = [];

    public static TradingHistory FromLedger(
        IEnumerable<LedgerEntry> entries, IEnumerable<FarmSessionView> sessions, IEnumerable<PositionCashFlows> trades,
        LedgerReconciliation? reconciliation, IEnumerable<AuctionMailOutcome> invoices, IEnumerable<JournalatorCharacterLog>? journalator = null)
    {
        // Dismissing a candidate rejects a proposed match. Only ledger-confirmed links and transfers remove cash here.
        var counted = LedgerMath.Lines(entries, sessions, trades, reconciliation, invoices, journalator)
            .Where(LedgerMath.IsCounted).Select(line => line.Key).ToHashSet(StringComparer.Ordinal);
        return new TradingHistory(
            [.. trades.SelectMany(position => position.Lines.Select((trade, index) => (PositionId: position.Id, Trade: trade, Index: index)))
                .Where(line => counted.Contains(CashFlowKeys.Trade(line.PositionId.Value, line.Index)))],
            [.. invoices.Where(invoice => counted.Contains(CashFlowKeys.Mail(invoice.Id.Value)))])
        {
            Journalator = [.. (journalator ?? []).SelectMany(log => log.Rows
                .Where(row => counted.Contains(CashFlowKeys.Journalator(row.Key)))
                .Select(row => (log.CharacterId, row)))]
        };
    }
}

internal static class TradingPerformanceMath
{
    public static TradePerformance Build(
        int days, TimeZoneInfo zone, DateTimeOffset now, IEnumerable<Position> positions, IEnumerable<ItemPrice> prices,
        IEnumerable<CharacterDetail> characters, TradingHistory history)
    {
        var through = LocalDay(now, zone);
        var from = through.AddDays(1 - days);
        var manual = positions.ToDictionary(position => position.Id);
        var roster = characters.ToDictionary(character => character.Id);
        var movements = Movements(history, manual, roster).Where(move => move.At <= now).ToArray();
        var itemIds = movements.Where(move => move.ItemId is not null && move.Name.Length > 0)
            .Select(move => (move.Scope, move.Name, Id: move.ItemId!.Value))
            .Concat(manual.Values.Select(position => (Scope: MarketScope.Known(position.MarketKey), Name: position.ItemName.Trim(), Id: position.ItemId)))
            .ToLookup(item => (item.Scope, Name: NameKey(item.Name)), item => item.Id);
        var byItem = movements.ToLookup(move => ItemOf(move, itemIds));
        var held = manual.Values.Where(position => position.Quantity > 0)
            .ToDictionary(position => new ItemKey(MarketScope.Known(position.MarketKey), position.ItemId));
        var marks = prices.ToDictionary(price => (price.MarketKey, price.ItemId));
        var scheduledEnds = ScheduledEnds(roster.Values, from, zone, now);
        var keys = byItem.Select(group => group.Key).Union(held.Keys).Union(scheduledEnds.Keys);
        var rows = keys.Select(key =>
        {
            var position = held.GetValueOrDefault(key);
            var mark = position is null ? null : marks.GetValueOrDefault((position.MarketKey, position.ItemId));
            return new ItemTradingPerformance(
                key.RowKey, key.Scope.Label, key.Id, ItemNameOf(key, position, mark, byItem[key]),
                SumSales(byItem[key], from, zone, key.CanEstablishBasis),
                scheduledEnds.GetValueOrDefault(key), HoldingOf(position, mark));
        });
        return new(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), through.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            [.. rows.Where(row => row.Sales is not null || row.Holding is not null || row.ListingsPastScheduledEnd > 0)
                .OrderBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Key, StringComparer.Ordinal)]);
    }

    static string ItemNameOf(ItemKey key, Position? position, ItemPrice? mark, IEnumerable<Movement> movements) =>
        position?.ItemName ?? movements.Select(move => move.Name).FirstOrDefault(name => name.Length > 0)
            ?? mark?.ItemName ?? (key.Id is { } id ? $"Item #{id}" : "Unidentified item");

    static IEnumerable<Movement> Movements(
        TradingHistory history, IReadOnlyDictionary<PositionId, Position> positions, IReadOnlyDictionary<CharacterId, CharacterDetail> roster) =>
        history.Trades.Where(line => positions.ContainsKey(line.PositionId)).Select(line => new Movement(
            MarketScope.Known(positions[line.PositionId].MarketKey), line.Trade.ItemId, line.Trade.ItemName.Trim(), line.Trade.Side,
            line.Trade.Quantity, Math.Abs((decimal)line.Trade.SignedCopper), line.Trade.At, line.PositionId.Value, line.Index))
        .Concat(history.Invoices.Select(invoice => new Movement(
            MarketScope.Of(invoice.CharacterId, roster.GetValueOrDefault(invoice.CharacterId)), invoice.ItemId?.Value, invoice.ItemName?.Trim() ?? string.Empty,
            invoice.Kind == AuctionMailKind.Purchase ? TradeSide.Buy : TradeSide.Sell,
            invoice.Quantity, invoice.GrossCopper, invoice.ObservedAt, invoice.Id.Value, 0,
            new(invoice.GrossCopper, invoice.FeeCopper, invoice.DepositCopper, invoice.SignedCopper))))
        .Concat(history.Journalator.Select(entry => FromJournalator(entry.Character, entry.Row, roster)));

    static Movement FromJournalator(CharacterId character, JournalatorLogRow row, IReadOnlyDictionary<CharacterId, CharacterDetail> roster)
    {
        var signed = row.SignedCopper.GetValueOrDefault();
        var sale = signed > 0 ? new SaleAmounts(row.GrossCopper.GetValueOrDefault(), row.CutCopper.GetValueOrDefault(),
            row.Kind == JournalatorRowKind.AuctionSale ? row.DepositCopper.GetValueOrDefault() : 0, signed) : null;
        return new(MarketScope.Of(character, roster.GetValueOrDefault(character)), row.ItemId, row.ItemName ?? string.Empty,
            signed > 0 ? TradeSide.Sell : TradeSide.Buy, row.Quantity, Math.Abs(signed), row.At, row.Key, 0, sale);
    }

    static ItemKey ItemOf(Movement move, ILookup<(MarketScope, string), int> idsByName)
    {
        if (move.ItemId is { } id) return new(move.Scope, id);

        // Seller mail normally has only a name. Only match a unique exact name in the same market, never a fuzzy alias.
        var name = NameKey(move.Name);
        if (name.Length == 0) return new(move.Scope, null);
        var candidates = idsByName[(move.Scope, name)].Distinct().Take(2).ToArray();
        return candidates.Length == 1 ? new(move.Scope, candidates[0]) : new(move.Scope, null, name);
    }

    static RealizedAuctionSales? SumSales(IEnumerable<Movement> movements, DateOnly from, TimeZoneInfo zone, bool identified)
    {
        var basis = new WeightedBasis(identified);
        var sales = new List<(SaleAmounts Amounts, long? Quantity, decimal? Basis)>();
        // Earlier purchases and disposals still affect the opening basis. Manual sales consume units but aren't imported proceeds.
        foreach (var move in movements.OrderBy(move => move.At).ThenBy(move => move.SourceId).ThenBy(move => move.Index))
        {
            if (move.Side == TradeSide.Buy)
            {
                basis.Buy(move.Quantity, move.Copper);
                continue;
            }

            var cost = basis.Sell(move.Quantity);
            if (move.Sale is { } sale && LocalDay(move.At, zone) >= from) sales.Add((sale, move.Quantity, cost));
        }

        if (sales.Count == 0) return null;
        var net = sales.Sum(sale => (decimal)sale.Amounts.NetCopper);
        decimal? soldBasis = sales.Any(sale => sale.Basis is null) ? null : sales.Sum(sale => sale.Basis);
        return new(sales.Count, sales.Any(sale => sale.Quantity is null) ? null : sales.Sum(sale => (long)sale.Quantity!.Value),
            sales.Sum(sale => (decimal)sale.Amounts.GrossCopper), sales.Sum(sale => (decimal)sale.Amounts.FeesCopper),
            sales.Sum(sale => (decimal)sale.Amounts.ReturnedDepositCopper), net, soldBasis, net - soldBasis);
    }

    static Dictionary<ItemKey, int> ScheduledEnds(IEnumerable<CharacterDetail> characters, DateOnly from, TimeZoneInfo zone, DateTimeOffset now) =>
        characters.Where(character => !character.IsDemo && character.Auctions?.Completeness != SectionCompleteness.Unknown)
            .SelectMany(character => character.Auctions?.Listings?.Select(listing => (Scope: MarketScope.Of(character.Id, character), Listing: listing)) ?? [])
            .Where(row => row.Listing.Quantity > 0 && row.Listing.ExpiresAt is { } end && end <= now && LocalDay(end, zone) >= from)
            .GroupBy(row => new ItemKey(row.Scope, row.Listing.ItemId)).ToDictionary(group => group.Key, group => group.Count());

    static CurrentManualHolding? HoldingOf(Position? position, ItemPrice? mark) => position is null ? null : new(
        position.Quantity, position.CostBasisCopper, (decimal?)mark?.ReferenceCopper * position.Quantity - position.CostBasisCopper,
        mark?.ReferenceCopper is not null ? mark.ObservedAt : null, mark?.IsFixture == true);

    static DateOnly LocalDay(DateTimeOffset at, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    static string NameKey(string name) => name.ToUpperInvariant();

    readonly record struct ItemKey(MarketScope Scope, int? Id, string Name = "")
    {
        public string RowKey => $"{Scope.Key}:{Id?.ToString(CultureInfo.InvariantCulture) ?? $"name:{Name}"}";

        public bool CanEstablishBasis => Id is not null && Scope.IsMapped;
    }

    readonly record struct MarketScope(string Key, string Label, bool IsMapped)
    {
        public static MarketScope Known(MarketKey key) => new(key.Value, key.Value, true);

        public static MarketScope Of(CharacterId id, CharacterDetail? character) =>
            character is { Faction: { } faction } && IsKnown(faction) && IsKnown(character.Region.Value) && IsKnown(character.Ruleset.Value)
                ? Known(MarketKey.For(character.Region.Value, character.Ruleset.Value, faction))
                : new($"unmapped:{id.Value:N}", character is null ? "Unmapped market" : $"Unmapped · {character.Name.Value}", false);

        static bool IsKnown(string value) => !string.IsNullOrWhiteSpace(value) && !string.Equals(value.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase);
    }

    sealed record Movement(MarketScope Scope, int? ItemId, string Name, TradeSide Side, long? Quantity,
        decimal Copper, DateTimeOffset At, Guid SourceId, int Index, SaleAmounts? Sale = null);

    sealed record SaleAmounts(long GrossCopper, long FeesCopper, long ReturnedDepositCopper, long NetCopper);

    sealed class WeightedBasis(bool identified)
    {
        bool _known = identified;
        long _quantity;
        decimal _cost;

        public void Buy(long? quantity, decimal cost)
        {
            // An invoice with no stack size cannot be folded into a unit-weighted average.
            _known &= quantity is > 0;
            if (!_known) return;
            _quantity += quantity!.Value;
            _cost += cost;
        }

        public decimal? Sell(long? quantity)
        {
            _known &= quantity is > 0;
            if (!_known) return null;
            var sold = Math.Min(quantity!.Value, _quantity);
            var released = sold == _quantity ? _cost : Math.Round(_cost * sold / _quantity, MidpointRounding.ToEven);
            _quantity -= sold;
            _cost -= released;
            return sold == quantity ? released : null;
        }
    }
}
