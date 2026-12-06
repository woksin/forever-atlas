using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.PriceBands;

namespace ForeverAtlas.Market.Selling.PostingRules;

/// <summary>Manual posting guidance. A missing price is a hold; the candidate and floor remain evidence only.</summary>
public record PostingSuggestion(PostingRuleScope Scope, string Reason, long? UnitCopper, long? CandidateUnitCopper,
    string FloorSource, decimal? NetFloorUnitCopper, long? NetStackCopper, SellFeeEvidence? Fees, string? AskBand,
    int DurationHours, int StackSize, int PostCap, int KeepQuantity)
{
    public int SuggestedQuantity { get; init; }
    internal DateTimeOffset? ExpiresAt { get; init; }

    internal static PostingSuggestion Evaluate(PostingRule rule, int stackSize, SellQuote? market, bool comparable,
        decimal? sourceUnit, SellFeeEvidence? fees)
    {
        var floor = sourceUnit is { } basis ? Math.Ceiling(basis * rule.FloorBasisPoints / PostingRule.Scale) : (decimal?)null;
        var result = new PostingSuggestion(rule.Scope, "market-unknown", null, null, rule.FloorSource, floor is <= SellValuation.MaxSafeCopper ? floor : null, null, fees, null,
            rule.DurationHours, stackSize, rule.PostCap, rule.KeepQuantity);
        if (!comparable || market is null) return result;
        var empty = market.AskCopper is null && (market.Listings == 0 || market.AvailableQuantity == 0);
        if (!empty && (market.AskCopper is not > 0 || market.Listings == 0 || market.AvailableQuantity == 0)) return result;
        var target = empty ? rule.NormalUnitCopper : Target(rule, market.AskCopper!.Value);
        result = result with { CandidateUnitCopper = target, AskBand = ItemPriceBandHistory.BandOf(target, market.AskCopper) };
        if (floor is null) return result with { Reason = "floor-unknown" };
        if (floor > SellValuation.MaxSafeCopper) return result with { Reason = "floor-limit" };
        if (target <= 0) return result with { Reason = "below-floor" };
        var gross = (decimal)target * stackSize;
        if (gross > SellValuation.MaxSafeCopper) return result with { Reason = "price-limit" };
        if (fees?.DepositCopper is not { } deposit) return result with { Reason = "fees-unknown" };
        var net = AuctionFeeAssumptions.AfterCut((long)gross, fees.CutBasisPoints) - deposit;
        result = result with { NetStackCopper = net };
        return net <= 0 || net < floor * stackSize
            ? result with { Reason = "below-floor" }
            : result with { Reason = empty ? "rule-normal" : "rule-ask", UnitCopper = target };
    }

    static long Target(PostingRule rule, long ask) => rule.UndercutKind == "percent"
        ? Math.Min(rule.MaximumUnitCopper, (long)Math.Floor((decimal)ask * (PostingRule.Scale - rule.Undercut) / PostingRule.Scale))
        : Math.Min(rule.MaximumUnitCopper, Math.Max(0, ask - rule.Undercut));

    internal PostingSuggestion Hold(string reason) => this with { Reason = reason, UnitCopper = null, SuggestedQuantity = 0 };
}
