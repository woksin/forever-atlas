using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.Sessions.Journal;

public record SourceYieldRow(
    string SourceKind, long ReceivedUnits, long UnpricedUnits, long LootedCopper,
    long? LowCopperPerHour, long? HighCopperPerHour, DateTimeOffset? OldestAskAt, DateTimeOffset? OldestVendorFloorAt);

/// <summary>Estimated contributions of confirmed receipts and loot coin to a whole session's yield.</summary>
[ReadModel]
public record FarmSourceYield(FarmLootCapture? Capture, SourceYieldRow[] Rows)
{
    public static async Task<FarmSourceYield?> SourceYieldForSession(
        WorkspaceId workspaceId, FarmSessionId sessionId, IReadModels models,
        IItemPriceLookup marketPrices, IVendorPriceLookup vendorPrices, TimeProvider clock)
    {
        var session = await models.GetInstanceById<FarmSession>(sessionId.Value);
        if (session is not { Source: FarmSessionSource.AddonTelemetry, State: FarmSessionState.Ended, IsSample: false } ||
            session.WorkspaceId != workspaceId) return null;

        var items = session.Loot.Where(line => line.ConfirmedReceipts is { Length: > 0 }).ToArray();
        var ids = items.Select(line => line.ItemId).ToArray();
        var prices = new ReceiptPrices(await ReadAsks(session, ids, models, marketPrices), clock.GetUtcNow());
        var floorIds = ids.Where(id => !prices.Asks.ContainsKey(id)).ToArray();
        if (floorIds.Length > 0) prices.Floors = await vendorPrices.GetQuotes(workspaceId, floorIds);
        var receipts = items.SelectMany(line => line.ConfirmedReceipts!.Select(receipt => (line.ItemId, Receipt: receipt)))
            .ToLookup(row => row.Receipt.SourceKind);
        var coin = session.CoinMovement?.Rows.FirstOrDefault(row => row.Kind == CoinWindowKind.Loot)?.LootSources ?? [];
        var coins = coin.ToLookup(row => LootSourceKind.Normalize(row.SourceKind), row => row.InCopper);
        var kinds = receipts.Select(group => group.Key).Union(coins.Select(group => group.Key)).Order(StringComparer.Ordinal);
        var seconds = FarmSessionMath.ActiveSeconds(session);

        return new(session.LootCapture, [.. kinds.Select(kind =>
            Summarize(kind, receipts[kind].Select(row => prices.Value(row.ItemId, row.Receipt.Quantity)), coins[kind].Sum(), seconds))]);
    }

    static async Task<Dictionary<int, AuctionSourceObservation>> ReadAsks(
        FarmSession session, int[] ids, IReadModels models, IItemPriceLookup prices)
    {
        var asks = new Dictionary<int, AuctionSourceObservation>();
        if (ids.Length == 0 || await MarketFor(session, models) is not { } market) return asks;

        var quotes = await prices.GetQuotes(market.Value, ids, session.WorkspaceId);
        foreach (var quote in quotes.Values.Where(quote => !quote.IsFixture && quote.AskCopper is > 0))
        {
            var observations = await models.GetInstanceById<ItemSourceObservations>(MarketItemId.For(market, quote.ItemId).Value);
            var ask = observations?.Sources.FirstOrDefault(source => IsSameAsk(source, quote));
            if (ask is not null) asks.Add(quote.ItemId, ask);
        }
        return asks;
    }

    static async Task<MarketKey?> MarketFor(FarmSession session, IReadModels models)
    {
        if (session.CharacterId is not { } owner) return null;
        var character = await models.GetInstanceById<CharacterDetail>(owner.Value);
        return character is { IsDemo: false } && character.WorkspaceId == session.WorkspaceId ? OwnAuction.MarketOf(character) : null;
    }

    static bool IsSameAsk(AuctionSourceObservation source, ItemPriceQuote quote) =>
        !source.IsFixture && source.ProviderId.Value == quote.Source && source.ObservedAt == quote.ObservedAt &&
        source.MinAskCopper == quote.AskCopper && source.Quantity is null or > 0 &&
        source.FactType is FactTypes.Official or FactTypes.Observed or FactTypes.Community;

    static SourceYieldRow Summarize(
        string kind, IEnumerable<ReceiptValue> receipts, long coin, long? seconds)
    {
        var priced = receipts.ToArray();
        var oldestAsk = priced.Min(row => row.AskAt);
        var oldestFloor = priced.Min(row => row.FloorAt);
        var known = coin > 0 || priced.Any(row => row.Low is not null);
        return new(kind, priced.Sum(row => (long)row.Quantity), priced.Where(row => row.Low is null).Sum(row => (long)row.Quantity), coin,
            Rate(coin + priced.Sum(row => row.Low ?? 0), known, seconds),
            Rate(coin + priced.Sum(row => row.High ?? 0), known, seconds), oldestAsk, oldestFloor);
    }

    sealed class ReceiptPrices(Dictionary<int, AuctionSourceObservation> asks, DateTimeOffset now)
    {
        internal IReadOnlyDictionary<int, AuctionSourceObservation> Asks { get; } = asks
            .Where(pair => pair.Value.ObservedAt <= now).ToDictionary();
        internal IReadOnlyDictionary<int, VendorFloorQuote> Floors { get; set; } = new Dictionary<int, VendorFloorQuote>();

        internal ReceiptValue Value(int id, int quantity)
        {
            if (Asks.GetValueOrDefault(id) is { MinAskCopper: long min } ask)
                return new(quantity, (decimal)min * quantity, (decimal)Math.Max(min, ask.MedianAskCopper ?? min) * quantity, ask.ObservedAt, null);
            if (Floors.GetValueOrDefault(id) is { IsFixture: false, ObservedAt: { } at, UnitCopper: >= 0 } floor && at <= now)
                return new(quantity, (decimal)floor.UnitCopper * quantity, (decimal)floor.UnitCopper * quantity, null, at);
            return new(quantity, null, null, null, null);
        }
    }

    static long? Rate(decimal copper, bool known, long? seconds)
    {
        if (!known || seconds is not > 0) return null;
        var perSecond = copper / seconds.Value;
        if (perSecond > ((decimal)VendorFloorQuote.MaxSafeCopper + 1) / 3600) return null;
        var rounded = Math.Round(perSecond * 3600);
        return rounded <= VendorFloorQuote.MaxSafeCopper ? (long)rounded : null;
    }

    sealed record ReceiptValue(int Quantity, decimal? Low, decimal? High, DateTimeOffset? AskAt, DateTimeOffset? FloorAt);
}
