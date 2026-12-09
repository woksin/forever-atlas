namespace ForeverAtlas.Market.Providers;

public static class SourceCapabilities
{
    public const string MarketDiscovery = "market-discovery";
    public const string AggregateDepth = "aggregate-depth";
    public const string ExecutableLots = "executable-lots";
    public const string MarketSnapshots = "market-snapshots";
    public const string PriceHistory = "price-history";
    public const string RecipeCatalog = "recipe-catalog";
    public const string GameCatalog = "game-catalog";
    public const string LocalScanImport = "local-scan-import";

    public const string ItemSummary = "item-summary";
    public const string StableAuctionIds = "stable-auction-ids";
    public const string RemainingTimeBand = "remaining-time-band";
    public const string SnapshotCompleteness = "snapshot-completeness";
    public const string InferredSales = "inferred-sales";
    public const string VerifiedPersonalSales = "verified-personal-sales";
    public const string VendorPrices = "vendor-prices";
    public const string RecipeData = "recipe-data";
    public const string ObservedAt = "observed-at";
    public const string HistoricalRetention = "historical-retention";
    public const string DerivedPersistence = "derived-persistence";
    public const string ModelTraining = "model-training";
    public const string Redistribution = "redistribution";
    public const string AiDisclosure = "ai-disclosure";

    internal static IReadOnlyList<string> Matrix { get; } = Array.AsReadOnly(new[]
    {
        ItemSummary, PriceHistory, AggregateDepth, ExecutableLots, StableAuctionIds, RemainingTimeBand, SnapshotCompleteness,
        InferredSales, VerifiedPersonalSales, VendorPrices, RecipeData, ObservedAt, HistoricalRetention, DerivedPersistence,
        ModelTraining, Redistribution, AiDisclosure
    });
}

public static class SourceCapabilityStatuses
{
    public const string Supported = "supported";
    public const string Unavailable = "unavailable";
    public const string Restricted = "restricted";
    public const string Unverified = "unverified";
}
