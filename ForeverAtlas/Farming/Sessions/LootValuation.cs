using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Pricing;

namespace ForeverAtlas.Farming.Sessions;

public record LootUnitPrice(int ItemId, Copper? VendorUnit, Copper? ReferenceUnit);

/// <summary>
/// The unit prices a session's loot was valued at. An estimate from a named table, never a realized sale.
/// </summary>
public record LootValuation(string PriceTableVersion, DateTimeOffset PriceTableAsOf, IEnumerable<LootUnitPrice> Prices)
{
    /// <summary>
    /// Values the given items against the current reference table. Items the table does not know stay unpriced.
    /// </summary>
    /// <param name="itemIds">Items held by the session.</param>
    /// <returns>The valuation decision to record.</returns>
    public static LootValuation AgainstReferenceTable(IEnumerable<int> itemIds) => new(
        ReferencePriceTable.Version,
        ReferencePriceTable.AsOf,
        [.. itemIds.Distinct().Select(ReferencePriceTable.Find).OfType<ReferencePriceEntry>()
            .Select(entry => new LootUnitPrice(entry.ItemId, entry.VendorUnit, entry.ReferenceUnit))]);
}
