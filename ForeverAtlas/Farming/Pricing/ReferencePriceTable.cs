using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Farming.Pricing;

public record ReferencePriceEntry(int ItemId, string ItemName, Copper? VendorUnit, Copper? ReferenceUnit);

/// <summary>
/// Synthetic vendor and reference prices used to value farm loot until a market provider is connected.
/// Item ids and names are invented; nothing here is observed market data.
/// </summary>
public static class ReferencePriceTable
{
    public const string Version = "synthetic-fixture-1";

    public static readonly DateTimeOffset AsOf = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly IReadOnlyList<ReferencePriceEntry> Entries =
    [
        new(900001, "Sample Coarse Cloth", 13, 240),
        new(900002, "Sample Fine Cloth", 40, 900),
        new(900003, "Sample Rough Ore", 25, 1150),
        new(900004, "Sample Dense Ore", 150, 4200),
        new(900005, "Sample Wild Herb", 20, 1800),
        new(900006, "Sample Rare Herb", 125, 9500),
        new(900007, "Sample Thick Hide", 110, 2600),
        new(900008, "Sample Raw Fish", 4, 650),
        new(900009, "Sample Elemental Mote", 400, 32000),
        new(900010, "Sample Grey Trinket", 2437, null),
        new(900011, "Sample Bound Relic", null, null),
        new(900012, "Sample Rare Pattern", 2500, 850000)
    ];

    static readonly Dictionary<int, ReferencePriceEntry> _byItem = Entries.ToDictionary(entry => entry.ItemId);

    public static ReferencePriceEntry? Find(int itemId) => _byItem.GetValueOrDefault(itemId);
}
