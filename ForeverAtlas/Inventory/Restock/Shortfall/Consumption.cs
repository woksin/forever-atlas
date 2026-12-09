using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Restock.History;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Restock.Shortfall;

/// <summary>Workspace-scoped evidence, kept separate from the shortfall calculation used by shopping exports.</summary>
internal sealed record RestockConsumptionEvidence(
    IReadOnlyDictionary<CharacterId, RestockHistory> History,
    ILookup<CharacterId, (int ItemId, DateTimeOffset At)> Movements,
    ILookup<int, DateTimeOffset> Trades)
{
    internal static IObservable<RestockConsumptionEvidence> Observe(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<RestockHistory>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterOutgoingMail>(row => row.WorkspaceId == workspaceId),
            ObserveAuctions(workspaceId, models),
            models.Observe<PositionCashFlows>(row => row.WorkspaceId == workspaceId),
            (history, mail, auctions, trades) => new RestockConsumptionEvidence(
                history.ToDictionary(row => row.Id),
                Outgoing(mail).Concat(auctions).ToLookup(row => row.CharacterId, row => (row.ItemId, row.At)),
                // Manual trades are workspace positions, not character records. Treat a match as possible movement only.
                trades.SelectMany(position => position.Lines).ToLookup(trade => trade.ItemId, trade => trade.At)));

    internal RestockConsumptionRates For(CharacterDetail character, DateTimeOffset now)
    {
        var history = History.GetValueOrDefault(character.Id);
        var sightings = (history?.Sightings ?? []).SelectMany(sighting => sighting.ItemIds.Select(item => (ItemId: item, sighting.At)));
        var characterMovements = sightings.Concat(Movements[character.Id]).ToLookup(row => row.ItemId, row => row.At);
        return new(history?.Stock ?? [], new(characterMovements, Trades), character, now);
    }

    static IObservable<IEnumerable<(CharacterId CharacterId, int ItemId, DateTimeOffset At)>> ObserveAuctions(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<AuctionMailOutcome>(row => row.WorkspaceId == workspaceId),
            models.Observe<ReturnedAuctionMail>(row => row.WorkspaceId == workspaceId),
            models.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
            AuctionMovements);

    static IEnumerable<(CharacterId CharacterId, int ItemId, DateTimeOffset At)> Outgoing(IEnumerable<CharacterOutgoingMail> logs) =>
        from log in logs
        from record in log.Records
        from item in record.Items
        select (log.Id, item.ItemId, record.SentAt);

    static IEnumerable<(CharacterId CharacterId, int ItemId, DateTimeOffset At)> AuctionMovements(
        IEnumerable<AuctionMailOutcome> invoices, IEnumerable<ReturnedAuctionMail> returns, IEnumerable<JournalatorLogBook> journals) =>
        invoices.Select(invoice => (invoice.CharacterId, ItemId: invoice.ItemId?.Value, At: invoice.ObservedAt))
            .Concat(returns.Select(mail => (mail.CharacterId, mail.ItemId, At: mail.ObservedAt)))
            .Concat(from book in journals from log in book.Logs from row in log.Rows select (log.CharacterId, row.ItemId, row.At))
            .Where(row => row.ItemId is > 0).Select(row => (row.CharacterId, row.ItemId!.Value, row.At));
}

internal sealed record RestockItemMovements(ILookup<int, DateTimeOffset> Character, ILookup<int, DateTimeOffset> WorkspaceTrades)
{
    internal IEnumerable<DateTimeOffset> For(int itemId) => Character[itemId].Concat(WorkspaceTrades[itemId]);
}

internal sealed class RestockConsumptionRates
{
    const int MinimumSamples = 3;
    static readonly TimeSpan Lookback = TimeSpan.FromDays(90);
    static readonly TimeSpan MinimumInterval = TimeSpan.FromDays(1);
    static readonly TimeSpan MaximumInterval = TimeSpan.FromDays(30);

    readonly StockInterval[] _intervals;
    readonly RestockItemMovements _movements;
    readonly bool _hasComparableStock;

    internal RestockConsumptionRates(RestockStockSnapshot[] stock, RestockItemMovements movements, CharacterDetail character, DateTimeOffset now)
    {
        var recent = stock.Where(snapshot => snapshot.BeganAt >= now - Lookback && snapshot.At <= now).ToArray();
        var latest = recent.LastOrDefault();
        _intervals = Intervals(recent.Where(snapshot => snapshot.Source == latest?.Source)).ToArray();
        _hasComparableStock = latest is not null && HasComparableStock(character, latest, now);
        _movements = movements;
    }

    internal RestockConsumption Estimate(RestockLine line)
    {
        var (samples, excluded) = SamplesFor(line.ItemId);
        if (samples.Count == 0) return new(0, excluded);

        var estimate = new RestockConsumption(samples.Count, excluded)
        {
            OldestSampleAt = samples.Min(sample => sample.Interval.Start.BeganAt),
            NewestSampleAt = samples.Max(sample => sample.Interval.End.At)
        };
        if (samples.Count < MinimumSamples) return estimate;

        var low = samples.Min(sample => sample.Rate);
        var high = samples.Max(sample => sample.Rate);
        return estimate with
        {
            MinimumPerWeek = low,
            MaximumPerWeek = high,
            TargetDays = DaysFor(line.TargetQuantity, low, high),
            ObservedDays = _hasComparableStock && line.ObservedQuantity is { } quantity ? DaysFor(quantity, low, high) : null
        };
    }

    (List<(double Rate, StockInterval Interval)> Samples, int Excluded) SamplesFor(int itemId)
    {
        List<(double Rate, StockInterval Interval)> samples = [];
        var excluded = 0;
        var movements = _movements.For(itemId).ToArray();
        foreach (var interval in _intervals)
        {
            var decrease = interval.Decrease(itemId);
            if (decrease == 0) continue;
            if (movements.Any(interval.Contains)) excluded++;
            else if (decrease > 0) samples.Add((decrease * 7 / interval.Days, interval));
        }
        return (samples, excluded);
    }

    static bool HasComparableStock(CharacterDetail character, RestockStockSnapshot latest, DateTimeOffset now)
    {
        if (character.Bags is not { Completeness: SectionCompleteness.Complete, ObservedAt: { } bagsAt } bags ||
            character.Bank is not { Completeness: SectionCompleteness.Complete, ObservedAt: { } bankAt } bank) return false;

        return bags.Source == latest.Source && bank.Source == latest.Source &&
            (bagsAt <= bankAt ? (bagsAt, bankAt) : (bankAt, bagsAt)) == (latest.BeganAt, latest.At) &&
            Knowledge.Of(SectionCompleteness.Complete, latest.BeganAt, now) == Knowledge.Known;
    }

    static RestockDays DaysFor(long quantity, double low, double high) => new(quantity * 7 / high, quantity * 7 / low);

    static IEnumerable<StockInterval> Intervals(IEnumerable<RestockStockSnapshot> stock)
    {
        StockEndpoint? start = null;
        foreach (var snapshot in stock)
        {
            if (start is not null && snapshot.At - start.At < MinimumInterval) continue;
            var end = new StockEndpoint(snapshot.BeganAt, snapshot.At, snapshot.Items.ToDictionary(item => item.ItemId, item => item.Quantity));
            if (start is not null && end.At - start.At <= MaximumInterval) yield return new(start, end);
            start = end;
        }
    }

    sealed record StockEndpoint(DateTimeOffset BeganAt, DateTimeOffset At, IReadOnlyDictionary<int, long> Items);

    sealed record StockInterval(StockEndpoint Start, StockEndpoint End)
    {
        internal double Days => (End.At - Start.At).TotalDays;

        internal long Decrease(int item) => Start.Items.GetValueOrDefault(item) - End.Items.GetValueOrDefault(item);

        internal bool Contains(DateTimeOffset at) => at >= Start.BeganAt && at <= End.At;
    }
}
