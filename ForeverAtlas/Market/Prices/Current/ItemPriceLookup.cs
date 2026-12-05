using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Prices.Current;

/// <summary>
/// Answers price quotes from the current price read model. An item without an observation in the market is absent from the answer:
/// unknown stays unknown, and a quote's fields stay null where nothing was observed.
/// </summary>
public class ItemPriceLookup(IReadModels readModels, TimeProvider clock) : IItemPriceLookup
{
    public async Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds)
    {
        var quotes = new Dictionary<int, ItemPriceQuote>();
        if (string.IsNullOrWhiteSpace(marketKey))
        {
            return quotes;
        }

        MarketKey key = marketKey;
        foreach (var itemId in itemIds.Distinct())
        {
            var price = await readModels.GetInstanceById<ItemPrice>(MarketItemId.For(key, itemId).Value);
            if (price is null || price.MarketKey != key)
            {
                continue;
            }

            quotes[itemId] = new(
                itemId, price.AskCopper, price.SupportedReference(), price.AvailableQuantity, price.ObservedAt, price.ProviderId.Value, price.IsFixture)
            {
                HistoryDepth = price.HistoryDepth()
            };
        }

        return quotes;
    }

    public async Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds, WorkspaceId workspaceId)
    {
        var preferenceId = PriceSourcePreferenceId.For(workspaceId);
        var preference = await readModels.GetInstanceById<PriceSourcePreference>(preferenceId.Value);
        if (preference is null)
        {
            return await GetQuotes(marketKey, itemIds);
        }

        if (string.IsNullOrWhiteSpace(marketKey) ||
            await readModels.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false })
        {
            return new Dictionary<int, ItemPriceQuote>();
        }

        return await GetPreferredQuotes(marketKey, itemIds, preference);
    }

    async Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetPreferredQuotes(MarketKey key, IEnumerable<int> itemIds, PriceSourcePreference preference)
    {
        var quotes = new Dictionary<int, ItemPriceQuote>();
        var now = clock.GetUtcNow();
        foreach (var itemId in itemIds.Distinct())
        {
            var observations = await readModels.GetInstanceById<ItemSourceObservations>(MarketItemId.For(key, itemId).Value);
            if (observations is null || observations.MarketKey != key)
            {
                continue;
            }

            if (SelectQuote(observations, preference, now) is { } quote)
            {
                quotes.Add(itemId, quote);
            }
        }

        return quotes;
    }

    static ItemPriceQuote? SelectQuote(ItemSourceObservations observations, PriceSourcePreference preference, DateTimeOffset now)
    {
        foreach (var rule in preference.Sources)
        {
            var source = observations.Sources.SingleOrDefault(source => source.ProviderId == rule.ProviderId &&
                source.IsFixture == (rule.ProviderId.Value == FixtureMarketProvider.Id));
            if (source?.FreshQuote(observations.ItemId, now, TimeSpan.FromHours(rule.MaxAgeHours)) is { } quote)
            {
                return quote;
            }
        }

        return null;
    }
}
