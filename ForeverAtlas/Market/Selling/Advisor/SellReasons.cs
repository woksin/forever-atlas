using ForeverAtlas.Localization;

namespace ForeverAtlas.Market.Selling.Advisor;

/// <summary>
/// The reasons of the sell or keep advice. The page's catalog in <c>sellReasonText.ts</c> must have every key.
/// </summary>
static class SellReasons
{
    internal static EvidenceNote KeepList() => Note("sell-advice.keep-list",
        "On the workspace keep-list.");

    internal static EvidenceNote PlanReagent() => Note("sell-advice.plan-reagent",
        "Reagent for an unfinished saved production plan.");

    internal static EvidenceNote RaidPrep() => Note("sell-advice.raid-prep",
        "Required by a raid prep template or assignment.");

    internal static EvidenceNote Reserve() => Note("sell-advice.reserve",
        "Protected by the workspace reserve (whole stack).");

    internal static EvidenceNote GearSet(string set) => Note("sell-advice.gear-set", $"In gear set {set}.", set);

    internal static EvidenceNote QuestNeed() => Note("sell-advice.quest-need",
        "Needed for an observed quest objective.");

    internal static EvidenceNote Restock() => Note("sell-advice.restock",
        "Restock target: kept up to this character's target quantity (whole stack).");

    internal static EvidenceNote StaleHolding() => Note("sell-advice.stale-holding",
        "The holding is stale or undated; refresh the inventory observation.");

    internal static EvidenceNote BoundToCharacter() => Note("sell-advice.bound",
        "Observed as bound to this character, so it cannot be posted on the auction house.");

    internal static EvidenceNote MarketUnknown() => Note("sell-advice.market-unknown",
        "The character's market scope is unknown.");

    internal static EvidenceNote NoAuctionObservation() => Note("sell-advice.no-observation",
        "No auction observation in the character's market; liquidity is unknown.");

    internal static EvidenceNote VendorForBound() => Note("sell-advice.bound-vendor",
        "Use the observed vendor value for this bound stack.");

    internal static EvidenceNote BoundWithoutVendorPrice() => Note("sell-advice.bound-no-vendor",
        "This bound stack cannot be listed, and no usable vendor price is known.");

    internal static EvidenceNote FixtureExcluded() => Note("sell-advice.fixture-excluded",
        "Synthetic fixture quotes are excluded.");

    internal static EvidenceNote QuoteNotAccepted() => Note("sell-advice.quote-not-accepted",
        "The auction quote is not backed by an accepted observation.");

    internal static EvidenceNote QuoteStale() => Note("sell-advice.quote-stale",
        "The auction observation is stale or in the future.");

    internal static EvidenceNote NoSupplyUseVendor() => Note("sell-advice.no-supply-vendor",
        "The fresh auction observation explicitly shows no listings or units; use the observed vendor value.");

    internal static EvidenceNote NoSupplyNoVendor() => Note("sell-advice.no-supply",
        "No listings or units were reported, and no usable real vendor comparison is available.");

    internal static EvidenceNote NoUsableAsk() => Note("sell-advice.no-ask",
        "There is no usable current ask; liquidity is unknown.");

    internal static EvidenceNote ConfidenceTooLow() => Note("sell-advice.low-confidence",
        "The auction confidence is below the workspace minimum.");

    internal static EvidenceNote PriceOutOfRange() => Note("sell-advice.price-out-of-range",
        "The stack price is outside the supported range.");

    internal static EvidenceNote NoCutEstimate() => Note("sell-advice.no-cut",
        "No auction-house cut could be estimated for this market.");

    internal static EvidenceNote VendorBeatsNet() => Note("sell-advice.vendor-beats-net",
        "The observed vendor value exceeds net auction proceeds.");

    internal static EvidenceNote VendorBeatsUpperBound() => Note("sell-advice.vendor-beats-upper-bound",
        "The observed vendor value exceeds auction proceeds even before any deposit loss.");

    internal static EvidenceNote NoPositiveProceeds() => Note("sell-advice.no-proceeds",
        "No positive net auction proceeds are supported by the fee evidence.");

    internal static EvidenceNote UnknownDeposit() => Note("sell-advice.unknown-deposit",
        "Unknown deposit loss prevents a net comparison with the vendor.");

    internal static EvidenceNote PostNetUnknown() => Note("sell-advice.post-net-unknown",
        "Fresh qualifying ask after the estimated cut; net proceeds are unknown without a deposit estimate.");

    internal static EvidenceNote PostPositive() => Note("sell-advice.post",
        "Fresh qualifying ask supports a positive after-fee scenario; a sale is not guaranteed.");

    internal static EvidenceNote VendorProceedsOnly() => Note("sell-advice.vendor-proceeds",
        "Proceeds use the observed vendor value.");

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);
}
