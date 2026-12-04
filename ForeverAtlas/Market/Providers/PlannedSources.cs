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
            TermsStatuses.Unreviewed,
            TermsReviewedOn: null,
            "Client credentials from a registered application; none configured.",
            "Unknown until the application is registered.",
            "Unknown.",
            "Not stored.",
            "Blizzard Entertainment",
            "Register an application, confirm the endpoints and terms, then add an adapter."),
        "No adapter. Endpoint availability for this game version is not confirmed.");

    public static readonly SourceDescriptor AuctionatorScan = new(
        "auctionator-scan",
        "Auctionator scan import",
        "Local SavedVariables file",
        FactTypes.Observed,
        "none",
        IsFixture: false,
        HasAdapter: false,
        [new(SourceCapabilities.LocalScanImport, false, "Import the player's own in-game scan with its market context and scan time.")],
        new(
            Enabled: false,
            TermsStatuses.Unreviewed,
            TermsReviewedOn: null,
            "None. The file is the player's own local data.",
            "Manual import only.",
            "Whenever the player scans in game.",
            "Local only.",
            "Auctionator",
            "Pin the addon's saved data format and add an import adapter."),
        "No adapter. A scan is only as fresh as the player's last visit to the auction house.");
}
