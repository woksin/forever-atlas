using ForeverAtlas.Market.Opportunities.Demand;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Features;

/// <summary>Market regime for one item (MR-M2 contract, ADR 0234; spec §6).</summary>
internal enum MarketRegime { Unknown, Normal, ResetEpisode, SupplyShock, OwnRelist, SourceOutage }

/// <summary>Which stored observations a derived figure rests on, so rights and workspace deletion follow it (spec §12.3).</summary>
internal sealed record FeatureLineage(IReadOnlyList<ProviderId> Sources, IReadOnlyList<string> SnapshotIds, DateTimeOffset OldestObservedAt,
    DateTimeOffset NewestObservedAt);

/// <summary>
/// Reference price and regime for one item at one time (spec §4, §6, §7.1). Unknown values stay null; a thin history is "warming up".
/// Copper is integer; refill is units per hour estimated by RefillModelV1, null when unknown.
/// </summary>
internal sealed record MarketFeatureSnapshot(WorkspaceId Workspace, MarketKey Market, MarketItemId Item, DateTimeOffset AsOf,
    long? ReferenceUnitCopper, int ObservationCount, int DistinctDays, bool WarmingUp, MarketRegime Regime,
    long? CurrentLowestUnitCopper, decimal? DiscountToReferencePercent, decimal? RefillUnitsPerHour, string? RegimeReason,
    FeatureLineage Lineage)
{
    public IReadOnlyList<DemandWindow> DemandWindows { get; init; } = [];
}

/// <summary>Computed market features (implemented by M2b, read by M2c candidates and later milestones).</summary>
internal interface IMarketFeatures
{
    Task<MarketFeatureSnapshot?> Latest(WorkspaceId workspace, MarketKey market, MarketItemId item, CancellationToken cancellationToken);

    Task<IReadOnlyList<MarketFeatureSnapshot>> LatestForMarket(WorkspaceId workspace, MarketKey market, CancellationToken cancellationToken);
}
