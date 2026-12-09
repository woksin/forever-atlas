using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Selling.ListingValues;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Workshop.Comparison.Compare;

internal sealed class CraftListingValues(IEnumerable<IItemPriceLookup> lookups, IReadModels models, TimeProvider clock, MarketAnalyticsStore? analytics)
{
    static readonly TimeSpan _maxQuoteAge = TimeSpan.FromHours(24);

    internal async Task<IEnumerable<RecipeComparison>> AddTo(IEnumerable<RecipeComparison> recipes, WorkspaceId workspaceId, MarketKey market)
    {
        var preferences = await SellPreferences.Load(workspaceId, models);
        var now = clock.GetUtcNow();
        var fees = await AuctionFeeEstimates.Load(workspaceId, preferences, models, now);

        var rows = recipes.ToArray();
        var itemIds = rows.Where(IsListable).Select(recipe => recipe.OutputItemId).Distinct().ToArray();
        var prices = new Dictionary<int, ItemPriceQuote>();
        foreach (var lookup in lookups)
        {
            foreach (var (id, price) in await lookup.GetQuotes(market.Value, itemIds, workspaceId)) prices.TryAdd(id, price);
        }

        var quotes = rows.Select(recipe => QuoteFor(recipe, prices.GetValueOrDefault(recipe.OutputItemId),
            fees.For(market.Value, recipe.OutputItemId, recipe.OutputQuantity), now)).ToArray();
        var estimates = await ListingValueCalculator.ForQuotes(workspaceId, quotes, models, now, analytics);
        return rows.Select((recipe, index) => recipe with { SellThroughValue = estimates[index] }).ToArray();
    }

    static bool IsListable(RecipeComparison recipe) => recipe.OutputItemId > 0 && recipe.OutputQuantity > 0 &&
        SyntheticCatalog.Item(recipe.OutputItemId)?.IsTradeable != false;

    static ListingQuote? QuoteFor(RecipeComparison recipe, ItemPriceQuote? price, SellFeeEvidence fees, DateTimeOffset now)
    {
        if (!IsListable(recipe) || price is not { IsFixture: false, ReferenceCopper: { } unit and > 0 }) return null;
        if (!IsFresh(price.ObservedAt, now) || unit > VendorFloorQuote.MaxSafeCopper / recipe.OutputQuantity) return null;

        var gross = unit * recipe.OutputQuantity;
        var afterCut = AuctionFeeAssumptions.AfterCut(gross, fees.CutBasisPoints);
        return new(recipe.OutputItemId, unit, price.AskCopper, afterCut, fees.DepositCopper) { HistoryDepth = price.HistoryDepth };
    }

    static bool IsFresh(DateTimeOffset? observedAt, DateTimeOffset now) => observedAt <= now && observedAt >= now - _maxQuoteAge;
}
