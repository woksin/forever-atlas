using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Farming.Pricing.Reference;

/// <summary>
/// One row of the price table loot is valued against. Null prices are unknown, not zero.
/// </summary>
[ReadModel]
public record ReferencePrice(
    ItemKey ItemId,
    string ItemName,
    Copper? VendorUnitCopper,
    Copper? ReferenceUnitCopper,
    string TableVersion,
    DateTimeOffset TableAsOf,
    bool IsSyntheticFixture)
{
    public static IEnumerable<ReferencePrice> AllReferencePrices() =>
        ReferencePriceTable.Entries.Select(entry => new ReferencePrice(
            entry.ItemId,
            entry.ItemName,
            entry.VendorUnit,
            entry.ReferenceUnit,
            ReferencePriceTable.Version,
            ReferencePriceTable.AsOf,
            true));
}
