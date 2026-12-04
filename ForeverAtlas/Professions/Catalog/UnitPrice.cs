namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// A unit price with its evidence. <see cref="Copper"/> is null when no price is known.
/// </summary>
public record UnitPrice(long? Copper, string Basis, long? AvailableQuantity = null, DateTimeOffset? ObservedAt = null, bool IsFixture = true)
{
    public static readonly UnitPrice Unknown = new(null, PriceBasis.Unknown);
}
