namespace ForeverAtlas.Market.Deals;

/// <summary>
/// The kinds of deal the finder can report. A kind is what a workspace switches on or off.
/// </summary>
public static class DealKinds
{
    /// <summary>The minimum ask is below the observed vendor sell price.</summary>
    public const string BelowVendor = "below-vendor";

    /// <summary>The minimum ask is below a share of the item's own typical price.</summary>
    public const string BelowTypical = "below-typical";

    /// <summary>Buying the reagents of a known recipe costs less than the output's typical price after the auction-house cut.</summary>
    public const string CraftSpread = "craft-spread";

    /// <summary>
    /// A large gap between the cheapest listing and the next one. Not computed: no local scan source retains
    /// more than one price per item, so the next ask is unknown (ADR 0130).
    /// </summary>
    public const string FlipCandidate = "flip-candidate";

    /// <summary>The kinds the finder computes. <see cref="FlipCandidate"/> is not among them.</summary>
    public static readonly string[] Computed = [BelowVendor, BelowTypical, CraftSpread];
}
