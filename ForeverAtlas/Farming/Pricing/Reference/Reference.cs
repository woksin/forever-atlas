namespace ForeverAtlas.Farming.Pricing.Reference;

/// <summary>
/// One row of the price table loot is valued against. Null prices are unknown, not zero.
/// </summary>
[ReadModel]
public record ReferencePrice(
    int ItemId,
    string ItemName,
    long? VendorUnitCopper,
    long? ReferenceUnitCopper,
    string TableVersion,
    DateTimeOffset TableAsOf,
    bool IsSyntheticFixture)
{
    public static IEnumerable<ReferencePrice> AllReferencePrices() =>
        ReferencePriceTable.Entries.Select(entry => new ReferencePrice(
            entry.ItemId,
            entry.ItemName,
            entry.VendorUnit?.Value,
            entry.ReferenceUnit?.Value,
            ReferencePriceTable.Version,
            ReferencePriceTable.AsOf,
            true));
}
