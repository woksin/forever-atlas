using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.History;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workshop;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Valuation.Liquidation;

/// <summary>Potential proceeds for available items, separate from cash. Unknown prices do not contribute to either end.</summary>
[ReadModel]
public record LiquidationEstimate(
    bool IsDemo, int CutBasisPoints, long? LowCopper, long? HighCopper, int PricedItems, int VendorOnlyItems,
    int UnpricedItems, int ExcludedItems, DateTimeOffset? OldestPriceAt, LiquidationContributor[] Contributors)
{
    static readonly TimeSpan _evidenceTimeout = TimeSpan.FromSeconds(15);

    public static async Task<LiquidationEstimate?> LiquidationForWorkspace(
        WorkspaceId workspaceId, CharacterId? characterId, MarketKey? marketKey, IReadModels models, TimeProvider clock,
        IVendorPriceLookup vendorPrices)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (workspace is not { IsDeleted: false } || workspace.Id != workspaceId) return null;
        if (characterId is not null && !WorkspaceContents.OwnsCharacter(workspace, characterId)) return null;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        if (characterId is not null && !snapshot.Characters.Any(character => character.Id == characterId)) return null;
        var stock = AvailableStock(snapshot, characterId);
        var heldIds = stock.Quantities.Keys.ToArray();
        if (heldIds.Length == 0)
            return new(workspace.IsDemo, AuctionFeeAssumptions.Default.CutBasisPoints, null, null, 0, 0, 0, stock.Excluded, null, []);

        var prices = await LoadPrices(workspace, marketKey, heldIds, snapshot.Now, models);
        var floors = await WorkshopVendorFloors.Load(workspaceId, heldIds, models, vendorPrices);
        var rates = workspace.IsDemo || marketKey is null ? [] : await SellThrough(workspaceId, marketKey, prices, snapshot, models);
        var estimate = LiquidationCalculation.Estimate(stock, prices.ToDictionary(price => price.Key, price => price.Value.Quote), floors, rates, workspace.IsDemo);
        return estimate with { Contributors = await NameContributors(workspaceId, workspace.IsDemo, estimate.Contributors, models) };
    }

    static LiquidationStock AvailableStock(AccountSnapshot snapshot, CharacterId? characterId)
    {
        if (characterId is not null)
            snapshot = snapshot with { Holdings = [.. snapshot.Holdings.Where(holding => holding.CharacterId == characterId)] };

        var bound = snapshot.Holdings.Where(holding => snapshot.IsAvailableStock(holding) && holding.BoundQuantity > 0)
            .GroupBy(holding => holding.ItemId).ToDictionary(group => group.Key, group => group.Sum(holding => holding.BoundQuantity));
        var eligible = new Dictionary<int, long>();
        var excluded = 0;
        foreach (var (itemId, quantity) in snapshot.AvailableTotals())
        {
            var tradeable = SyntheticCatalog.Item(itemId)?.IsTradeable != false ? quantity - bound.GetValueOrDefault(itemId) : 0;
            if (tradeable < quantity) excluded++;
            if (tradeable > 0) eligible[itemId] = tradeable;
        }
        return new(eligible, excluded);
    }

    // Blended market prices include imports from other workspaces; use only explicitly scoped scans for real holdings.
    static async Task<Dictionary<int, ScopedPrice>> LoadPrices(
        WorkspaceContents workspace, MarketKey? market, int[] heldIds, DateTimeOffset now, IReadModels models)
    {
        if (market is null || market == MarketKey.NotSet) return [];

        var prices = new Dictionary<int, ScopedPrice>();
        foreach (var id in heldIds)
        {
            var sources = await SourcesFor(workspace, market, id, models);
            var latest = sources.Where(source => source.IsFixture == workspace.IsDemo &&
                    (!workspace.IsDemo || source.ProviderId.Value == FixtureMarketProvider.Id))
                .Select(source => (Source: source, Quote: source.FreshQuote(id, now, TimeSpan.MaxValue)))
                .Where(candidate => candidate.Quote is { AskCopper: > 0 }).OrderByDescending(candidate => candidate.Source.ObservedAt)
                .ThenBy(candidate => candidate.Source.ProviderId.Value, StringComparer.Ordinal).FirstOrDefault();
            if (latest.Quote is not null) prices.Add(id, new(latest.Quote, latest.Source));
        }
        return prices;
    }

    static async Task<AuctionSourceObservation[]> SourcesFor(WorkspaceContents workspace, MarketKey market, int id, IReadModels models)
    {
        if (workspace.IsDemo)
        {
            return await FixtureSources(market, id, models);
        }

        var scan = await models.GetInstanceById<WorkspaceItemScan>(WorkspaceScanItemId.For(workspace.Id, market, id).Value);
        return scan?.WorkspaceId == workspace.Id && scan.MarketKey == market && scan.ItemId == id ? scan.Sources : [];
    }

    static async Task<AuctionSourceObservation[]> FixtureSources(MarketKey market, int id, IReadModels models)
    {
        if (market != FixtureMarketProvider.AllianceMarketKey && market != FixtureMarketProvider.HordeMarketKey) return [];
        var fixture = await models.GetInstanceById<ItemSourceObservations>(MarketItemId.For(market, id).Value);
        return fixture?.MarketKey == market && fixture.ItemId == id ? fixture.Sources : [];
    }

    static async Task<Dictionary<int, decimal>> SellThrough(
        WorkspaceId workspaceId, MarketKey market, Dictionary<int, ScopedPrice> prices, AccountSnapshot snapshot, IReadModels models)
    {
        if (prices.Count == 0) return [];

        try
        {
            var evidence = await AuctionOutcomeHistory.Evidence(workspaceId, models).FirstAsync().Timeout(_evidenceTimeout);
            var selection = AuctionOutcomeHistory.Select(evidence, new(null, null), snapshot.Now);
            var sufficient = selection.Outcomes.Where(outcome => outcome.Item.Id is { } id && prices.ContainsKey(id))
                .GroupBy(outcome => outcome.Item.Id!.Value).Where(group => group.Count() >= AuctionOutcomeHistory.Minimum).ToArray();
            if (sufficient.Length == 0) return [];

            var logs = await models.Current<ObservedListingLog>(log => log.WorkspaceId == workspaceId && !log.IsSample);
            return Rates(market, prices, sufficient, snapshot, selection, logs);
        }
        catch (TimeoutException)
        {
            return [];
        }
    }

    static Dictionary<int, decimal> Rates(MarketKey market, Dictionary<int, ScopedPrice> prices,
        IEnumerable<IGrouping<int, AuctionOutcomeHistory.IdentifiedOutcome>> sufficient, AccountSnapshot snapshot,
        AuctionOutcomeHistory.OutcomeSelection selection, IEnumerable<ObservedListingLog> logs)
    {
        var rates = new Dictionary<int, decimal>();
        var postings = selection.Postings.ToLookup(posting => posting.ItemId);
        var characters = snapshot.Characters.Where(character => OwnAuction.MarketOf(character) == market).ToArray();
        var members = characters.Select(character => character.Id).ToHashSet();
        var marketLogs = logs.Where(log => members.Contains(log.Id)).ToArray();
        foreach (var outcomes in sufficient)
        {
            var id = outcomes.Key;
            var source = prices[id].Source;
            // Use just this workspace's retained scan points to classify past asks; no shared/aggregated imports.
            var points = source.Window.Select(point => new HistoryPoint(point.ObservedAt, point.AskCopper, point.MedianCopper, null, null, source.ProviderId));
            var history = new ItemPriceHistory(MarketItemId.For(market, id).Value, market, id, string.Empty, string.Empty, false, points, null, null, []);
            var own = new AuctionOutcomeHistory.OutcomeSelection(
                [.. outcomes.Where(outcome => members.Contains(outcome.Row.CharacterId))],
                [.. postings[id].Where(posting => members.Contains(posting.CharacterId))]);
            var bands = ItemPriceBandHistory.Summarize(id, own, new(marketLogs, characters, [history])).Bands;
            if (bands.FirstOrDefault(band => band.Band == ItemPriceBandHistory.Near)?.SellThrough is { } rate) rates.Add(id, rate);
        }
        return rates;
    }

    static async Task<LiquidationContributor[]> NameContributors(
        WorkspaceId workspaceId, bool isDemo, LiquidationContributor[] contributors, IReadModels models)
    {
        if (isDemo) return contributors;

        var named = new List<LiquidationContributor>();
        foreach (var contributor in contributors)
        {
            var info = await models.GetInstanceById<ItemInfo>(ItemInfoId.For(workspaceId, contributor.ItemId).Value);
            named.Add(info?.WorkspaceId == workspaceId && info.Observation.ItemId == contributor.ItemId
                ? contributor with { ItemName = info.Observation.Name } : contributor);
        }
        return [.. named];
    }

    sealed record ScopedPrice(ItemPriceQuote Quote, AuctionSourceObservation Source);
}

public record LiquidationContributor(int ItemId, long Quantity, long LowCopper, long HighCopper, string? ItemName);

sealed record LiquidationStock(IReadOnlyDictionary<int, long> Quantities, int Excluded);

static class LiquidationCalculation
{
    internal static LiquidationEstimate Estimate(
        LiquidationStock stock, IReadOnlyDictionary<int, ItemPriceQuote> quotes, IReadOnlyDictionary<int, VendorFloorQuote> floors,
        IReadOnlyDictionary<int, decimal> rates, bool isDemo)
    {
        var cut = AuctionFeeAssumptions.Default.CutBasisPoints;
        var valued = stock.Quantities.Select(pair => ValueItem(pair.Key, pair.Value, quotes.GetValueOrDefault(pair.Key),
                floors.GetValueOrDefault(pair.Key), rates.GetValueOrDefault(pair.Key), isDemo, cut))
            .OfType<ValuedItem>().ToArray();
        var priced = valued.Count(item => item.Priced);
        var high = valued.Sum(item => (decimal)item.Contributor.HighCopper);
        var hasRange = valued.Length > 0 && high <= VendorFloorQuote.MaxSafeCopper;
        return new(isDemo, cut, hasRange ? valued.Sum(item => item.Contributor.LowCopper) : null, hasRange ? (long)high : null,
            priced, valued.Length - priced, stock.Quantities.Count - valued.Length, stock.Excluded, valued.Min(item => item.OldestPriceAt),
            [.. valued.Select(item => item.Contributor).OrderByDescending(item => item.HighCopper).ThenBy(item => item.ItemId).Take(10)]);
    }

    static ValuedItem? ValueItem(int itemId, long units, ItemPriceQuote? quote, VendorFloorQuote? floor, decimal rate, bool isDemo, int cut)
    {
        var vendor = floor is not null && floor.IsFixture == isDemo ? floor.TotalFor(units) : null;
        var netAsk = quote?.IsFixture == isDemo ? AuctionProceeds(quote, units, cut) : null;
        if (vendor is null && netAsk is null) return null;

        // Unsold copies retain their vendor floor. Do not also count that floor on copies expected to sell.
        var vendorCopper = vendor ?? 0;
        var high = Math.Max(vendorCopper, netAsk ?? 0);
        var low = vendorCopper + (long)decimal.Floor((high - vendorCopper) * rate);
        var oldest = new[] { vendor is not null ? floor?.ObservedAt : null, netAsk is not null ? quote?.ObservedAt : null }.Min();
        return new(new(itemId, units, low, high, isDemo ? SyntheticCatalog.ItemName(itemId) : null), netAsk is not null, oldest);
    }

    static long? AuctionProceeds(ItemPriceQuote? quote, long units, int cut) =>
        quote is { AskCopper: > 0, AvailableQuantity: null or > 0 } && quote.AskCopper <= VendorFloorQuote.MaxSafeCopper / units
            ? AuctionFeeAssumptions.AfterCut(quote.AskCopper.Value * units, cut) : null;

    sealed record ValuedItem(LiquidationContributor Contributor, bool Priced, DateTimeOffset? OldestPriceAt);
}
