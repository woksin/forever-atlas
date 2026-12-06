using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

/// <summary>Keep raw observations readable elsewhere without using a failed feed to plan new work.</summary>
internal sealed class AvailablePriceLookup(IItemPriceLookup lookup, SourceOutages outages) : IItemPriceLookup
{
    public async Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds) =>
        Available(marketKey, await lookup.GetQuotes(marketKey, itemIds));

    public async Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds, WorkspaceId workspaceId) =>
        Available(marketKey, await lookup.GetQuotes(marketKey, itemIds, workspaceId));

    IReadOnlyDictionary<int, ItemPriceQuote> Available(string market, IReadOnlyDictionary<int, ItemPriceQuote> quotes) =>
        quotes.Where(entry => entry.Value.IsFixture || !outages.Affects(market, entry.Value.Source)).ToDictionary(entry => entry.Key, entry => entry.Value);
}
