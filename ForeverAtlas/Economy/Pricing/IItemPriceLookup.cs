namespace ForeverAtlas.Economy.Pricing;

public interface IItemPriceLookup
{
    Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds);
}
