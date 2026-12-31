using System.Globalization;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Localization;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// Vendor prices from the catalog combined with auction quotes, when a market source is registered.
/// Without a quote the auction price stays unknown; nothing is invented.
/// </summary>
public class PriceBook(IReadOnlyDictionary<int, ItemPriceQuote> quotes, IReadOnlyDictionary<int, long> owned)
{
    public const string DefaultMarketKey = "default";

    readonly HashSet<int> _consulted = [];

    public bool HasMarketPrices => quotes.Count > 0;

    public static Task<PriceBook> Load(IEnumerable<IItemPriceLookup> lookups, string? marketKey, IReadOnlyDictionary<int, long> owned) =>
        Load(lookups, marketKey, owned, []);

    internal static async Task<PriceBook> Load(
        IEnumerable<IItemPriceLookup> lookups, string? marketKey, IReadOnlyDictionary<int, long> owned, IEnumerable<int> observedItems,
        WorkspaceId? workspaceId = null)
    {
        var key = string.IsNullOrWhiteSpace(marketKey) ? DefaultMarketKey : marketKey.Trim();
        var itemIds = SyntheticCatalog.Items.Select(item => item.ItemId).Union(observedItems).ToArray();
        var quotes = new Dictionary<int, ItemPriceQuote>();
        foreach (var lookup in lookups)
        {
            var candidates = workspaceId is null
                ? await lookup.GetQuotes(key, itemIds)
                : await lookup.GetQuotes(key, itemIds, workspaceId);
            foreach (var (itemId, quote) in candidates)
            {
                quotes.TryAdd(itemId, quote);
            }
        }

        return new(quotes, owned);
    }

    public long Owned(int itemId) => owned.GetValueOrDefault(itemId);

    public ItemPriceQuote? Quote(int itemId)
    {
        var quote = quotes.GetValueOrDefault(itemId);
        if (quote?.SourceEvidence is not null)
        {
            _consulted.Add(itemId);
        }

        return quote;
    }

    // Kept in the existing assumptions channel, including for saved/recomputed production plans.
    internal IEnumerable<string> SourceEvidence() => SourceNotes().Select(note => note.Text);

    internal IEnumerable<EvidenceNote> SourceNotes() => _consulted.Order().Select(itemId =>
    {
        var quote = quotes[itemId];
        var reference = quote.ReferenceBasis ?? "reference price";
        var (key, basis) = (quote.AskCopper is not null, quote.ReferenceCopper is not null) switch
        {
            (true, true) => ("advice.workshop-quote-ask-reference", $"minimum ask and {reference}"),
            (true, false) => ("advice.workshop-quote-ask", "minimum ask"),
            _ => ("advice.workshop-quote-reference", reference)
        };
        var item = SyntheticCatalog.ItemLabel(itemId);
        var text = $"Selected quote considered for {item} (#{itemId}): {basis} · {quote.Source}" +
            $"{(quote.IsFixture ? " (synthetic fixture)" : "")} · {quote.ObservedAt:O} · {quote.SourceEvidence}.";
        string[] shared =
        [
            item, itemId.ToString(CultureInfo.InvariantCulture), quote.Source, quote.IsFixture ? "fixture" : string.Empty,
            $"{quote.ObservedAt:O}", quote.SourceEvidence ?? string.Empty
        ];
        return new EvidenceNote(key, text, quote.ReferenceCopper is null && quote.AskCopper is not null ? shared : [.. shared, reference]);
    });

    /// <summary>
    /// The cheapest known way to buy one more unit: vendor or auction ask. Unknown when neither exists.
    /// </summary>
    public UnitPrice Purchase(int itemId)
    {
        var vendor = SyntheticCatalog.Item(itemId)?.VendorBuyCopper;
        var quote = Quote(itemId);
        var ask = quote is { AvailableQuantity: null or > 0 } ? quote.AskCopper : null;
        if (ask is not null && (vendor is null || ask < vendor))
        {
            return new(ask, PriceBasis.Auction, quote!.AvailableQuantity, quote.ObservedAt, quote.IsFixture);
        }

        return vendor is null ? UnitPrice.Unknown : new(vendor, PriceBasis.Vendor);
    }

    /// <summary>
    /// The economic cost of using one unit. Falls back to the vendor sale value of stock already owned,
    /// which is the lowest opportunity cost of that stock and never zero by assumption.
    /// </summary>
    public UnitPrice Acquisition(int itemId)
    {
        var purchase = Purchase(itemId);
        if (purchase.Copper is not null)
        {
            return purchase;
        }

        var floor = SyntheticCatalog.Item(itemId)?.VendorSellCopper;
        var held = Owned(itemId);
        return floor is not null && held > 0 ? new(floor, PriceBasis.OwnedFloor, held) : UnitPrice.Unknown;
    }

    /// <summary>
    /// What one unit could return when disposed of: the auction reference when known, else the vendor sale value.
    /// The auction reference is gross and is not a realized sale.
    /// </summary>
    public UnitPrice Recoverable(int itemId)
    {
        var quote = Quote(itemId);
        if (quote?.ReferenceCopper is { } reference)
        {
            return new(reference, PriceBasis.Auction, quote.AvailableQuantity, quote.ObservedAt, quote.IsFixture);
        }

        var vendor = SyntheticCatalog.Item(itemId)?.VendorSellCopper;
        return vendor is null ? UnitPrice.Unknown : new(vendor, PriceBasis.Vendor);
    }
}
