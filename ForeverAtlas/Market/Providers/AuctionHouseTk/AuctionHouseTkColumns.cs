namespace ForeverAtlas.Market.Providers.AuctionHouseTk;

/// <summary>
/// Names the adapter looks up in the provider's declared field list. The defaults are placeholders that were NOT verified
/// against the live API; confirm them against the provider documentation before enabling the adapter.
/// </summary>
public class AuctionHouseTkColumns
{
    public string ItemId { get; set; } = "id";
    public string Name { get; set; } = "name";
    public string MinAsk { get; set; } = "min";
    public string MedianAsk { get; set; } = "med";
    public string Quantity { get; set; } = "qty";
    public string Listings { get; set; } = "n";
}
