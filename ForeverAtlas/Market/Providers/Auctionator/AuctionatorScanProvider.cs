namespace ForeverAtlas.Market.Providers.Auctionator;

/// <summary>
/// The player's own Auctionator scan, read from a SavedVariables file they chose. It is a registry entry and a policy, not a feed:
/// nothing is discovered or fetched, so data enters only through the import command with the file and an explicit market mapping.
/// </summary>
public class AuctionatorScanProvider : IMarketProvider
{
    public const string Id = "auctionator-scan";

    /// <summary>The layout was never checked against the addon's source or a file from a WoW Forever client.</summary>
    public const string SchemaVersion = "unverified-0";

    /// <summary>The label every observation from this source is shown under.</summary>
    public const string Label = "Auctionator scan (user's own client), unverified format";

    public SourceDescriptor Descriptor { get; } = new(
        Id,
        Label,
        "Local SavedVariables file chosen by the player (Auctionator.lua)",
        FactTypes.Observed,
        SchemaVersion,
        IsFixture: false,
        HasAdapter: true,
        [
            new(SourceCapabilities.LocalScanImport, true, "Minimum buyout per item from the player's own in-game scan, for the realm and faction keys the player maps to a market."),
            new(SourceCapabilities.MarketDiscovery, false, "Realm and faction keys are never turned into a market automatically; the player maps each one."),
            new(SourceCapabilities.PriceHistory, false, "The addon's per-day high and low values are not imported.")
        ],
        new(
            Enabled: true,
            TermsStatuses.Unreviewed,
            TermsReviewedOn: null,
            "None. The file is the player's own local data and is read only when they choose it or configure it in the local Connector.",
            "Manual import or opt-in local Connector watch.",
            "When the player imports the file or the Connector sees it change after the game writes it.",
            "Imported prices are kept as local market observations until the application data is deleted. The file itself is not stored.",
            "Auctionator (the player's own scan)",
            "Verify the saved data layout against a consented file from a WoW Forever client and review the addon's licence, then pin the schema."),
        "Unverified format: the layout is an assumption and unknown shapes are rejected. Asks only (minimum buyout), never sales. "
        + "A price is only as fresh as the player's last scan of that item; when the scan day cannot be determined the file time is used and the price is never shown as fresh.");
}
