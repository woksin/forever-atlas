using ForeverAtlas.Economy.Pricing;

namespace ForeverAtlas.Market.Prices.Current;

/// <summary>
/// Answers price quotes from the current price read model. An item without an observation in the market is absent from the answer:
/// unknown stays unknown, and a quote's fields stay null where nothing was observed.
/// </summary>
public class ItemPriceLookup(IReadModels readModels) : IItemPriceLookup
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
                itemId, price.AskCopper, price.ReferenceCopper, price.AvailableQuantity, price.ObservedAt, price.ProviderId.Value, price.IsFixture);
        }

        return quotes;
    }
}
