namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// An item of the catalog. A null price means the item has no such vendor price in this catalog version.
/// </summary>
/// <param name="IsDisenchantable">Whether the item can be disenchanted at all.</param>
/// <param name="Disenchant">The outcome table; null on a disenchantable item means the distribution is unknown.</param>
public record CatalogItem(
    int ItemId,
    string Name,
    long? VendorBuyCopper,
    long? VendorSellCopper,
    bool IsTradeable = true,
    bool IsDisenchantable = false,
    DisenchantTable? Disenchant = null);

public record DisenchantTable(int RequiredEnchantingSkill, IReadOnlyList<DisenchantOutcome> Outcomes);

public record DisenchantOutcome(int ItemId, decimal Probability, decimal AverageQuantity);
