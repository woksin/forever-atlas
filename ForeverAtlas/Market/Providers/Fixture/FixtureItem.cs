namespace ForeverAtlas.Market.Providers.Fixture;

/// <summary>
/// One synthetic catalog entry. <paramref name="BaseCopper"/> is an invented price level, not a measurement.
/// </summary>
/// <param name="ItemId">Item identifier.</param>
/// <param name="Name">Display name.</param>
/// <param name="Category">One of <see cref="ItemCategories"/>.</param>
/// <param name="BaseCopper">Invented typical unit price.</param>
/// <param name="TypicalQuantity">Invented typical quantity per price level.</param>
/// <param name="EmptyRate">Share of snapshots in which nothing is listed.</param>
public record FixtureItem(int ItemId, string Name, string Category, long BaseCopper, int TypicalQuantity, double EmptyRate);
