using ForeverAtlas.Market.Selling.PostingRules;

namespace ForeverAtlas.Market.Deals.BuyRules;

/// <summary>A passive unit-price ceiling and a desired minimum stack size. No source in a rule authorizes a purchase.</summary>
public record BuyRule(PostingRuleScope Scope, string PriceBasis, long? MaxUnitCopper, int? MaxBasisPoints, int MinimumQuantity, string? Purpose)
{
    internal const int MaximumRules = 100;
    internal const long MaximumCopper = 100_000_000_000;
    internal const int Scale = 10_000;
    internal const string Fixed = "fixed";
    internal const string ScanMedian = "scan-median";
    internal const string EarlierTypical = "earlier-typical";

    internal bool IsValid => Scope is { IsValid: true } && MinimumQuantity is >= 1 and <= 10_000 &&
        Purpose is null or "goal" or "restock" or "craft" &&
        (PriceBasis == Fixed && MaxUnitCopper is >= 1 and <= MaximumCopper && MaxBasisPoints is null ||
            PriceBasis is ScanMedian or EarlierTypical && MaxUnitCopper is null && MaxBasisPoints is >= 1 and <= 10 * Scale);

    internal long? Ceiling(long? reference) => PriceBasis == Fixed ? MaxUnitCopper
        : reference is > 0 and <= MaximumCopper && MaxBasisPoints is { } points ? reference.Value * points / Scale : null;

    internal static BuyRule[] WithRule(BuyRule[]? rules, PostingRuleScope scope, BuyRule? after)
    {
        var others = (rules ?? []).Where(rule => rule.Scope != scope);
        return [.. after is null ? others : others.Append(after)];
    }
}
