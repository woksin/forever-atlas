namespace ForeverAtlas.Market.Opportunities.Features;

/// <summary>Market regime for one item (MR-M2 contract, ADR 0234; spec §6).</summary>
internal enum MarketRegime { Unknown, Normal, ResetEpisode, SupplyShock, OwnRelist, SourceOutage }

/// <summary>
/// Reference price and regime for one item at one time (spec §4, §6, §7.1). Unknown values stay null; a thin history is "warming up".
/// Copper is integer; refill is units per hour estimated by RefillModelV1, null when unknown.
/// </summary>
internal sealed record MarketFeatureSnapshot(MarketKey Market, MarketItemId Item, DateTimeOffset AsOf,
    long? ReferenceUnitCopper, int ObservationCount, int DistinctDays, bool WarmingUp, MarketRegime Regime,
    long? CurrentLowestUnitCopper, decimal? DiscountToReferencePercent, decimal? RefillUnitsPerHour, string? RegimeReason);

/// <summary>Computed market features (implemented by M2b, read by M2c candidates and later milestones).</summary>
internal interface IMarketFeatures
{
    Task<MarketFeatureSnapshot?> Latest(MarketKey market, MarketItemId item, CancellationToken cancellationToken);

    Task<IReadOnlyList<MarketFeatureSnapshot>> LatestForMarket(MarketKey market, CancellationToken cancellationToken);
}
