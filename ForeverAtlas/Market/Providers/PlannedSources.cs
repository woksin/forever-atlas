namespace ForeverAtlas.Market.Providers;

/// <summary>
/// Candidate sources from spec §9.1 that have no adapter yet. Listed so the policy matrix in the application is complete and honest.
/// </summary>
public static class PlannedSources
{
    public static readonly SourceDescriptor BlizzardGameData = new(
        "blizzard-game-data",
        "Blizzard developer API",
        "https://develop.battle.net/",
        FactTypes.Official,
        "none",
        IsFixture: false,
        HasAdapter: false,
        [
            new(SourceCapabilities.GameCatalog, false, "Official item and recipe catalog, if the Forever namespaces are documented."),
            new(SourceCapabilities.MarketSnapshots, false, "Auction data only if an official endpoint exists for this game version.")
        ],
        new(
            Enabled: false,
            TermsStatuses.Unverified,
            TermsReviewedOn: null,
            "Client credentials from a registered application; none configured.",
            "Unknown until the application is registered.",
            "Unknown.",
            "Not stored.",
            "Blizzard Entertainment",
            "Register an application, confirm the endpoints and terms, then add an adapter."),
        "No adapter. Endpoint availability for this game version is not confirmed.");

    public static readonly SourceDescriptor AuctionHouseFyi = Planned(
        "auctionhouse-fyi", "auctionhouse.fyi", "https://auctionhouse.fyi/docs/api",
        [Unverified(SourceCapabilities.ItemSummary), Unverified(SourceCapabilities.AggregateDepth), Unverified(SourceCapabilities.PriceHistory)],
        "No adapter. Supported markets, coverage and retention terms are unverified.");

    public static readonly SourceDescriptor AhLedger = Planned(
        "ahledger", "ahledger.com", "https://ahledger.com/developers",
        [
            Unverified(SourceCapabilities.ItemSummary), Unverified(SourceCapabilities.PriceHistory),
            Restricted(SourceCapabilities.HistoricalRetention), Restricted(SourceCapabilities.DerivedPersistence),
            Restricted(SourceCapabilities.ModelTraining), Restricted(SourceCapabilities.Redistribution), Restricted(SourceCapabilities.AiDisclosure)
        ],
        "No adapter. Review the December 10, 2026 terms and attribution before considering transient access. No durable evidence.");

    static SourceDescriptor Planned(string id, string name, string origin, IReadOnlyList<SourceCapability> capabilities, string limitations) =>
        new(id, name, origin, FactTypes.Community, "none", IsFixture: false, HasAdapter: false, capabilities,
            new(false, TermsStatuses.Unverified, null, "Not configured.", "Unknown.", "Unknown.", "Not stored.", name,
                "Verify capabilities and permitted use before adding an adapter."), limitations);

    static SourceCapability Unverified(string name) => new(name, false, "") { Status = SourceCapabilityStatuses.Unverified };

    static SourceCapability Restricted(string name) => new(name, false, "") { Status = SourceCapabilityStatuses.Restricted };
}
