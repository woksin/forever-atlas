using System.Globalization;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Deals.Finding;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

/// <summary>
/// One hint for the largest deal the workspace's own fresh scans show. A deal from a stale scan never becomes a hint.
/// </summary>
internal static class DealAdvice
{
    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspaceId, string marketKey, IReadModels models, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(marketKey))
        {
            return [];
        }

        var deals = await MarketDeals.DealsForWorkspace(workspaceId, marketKey, models, clock);
        // The list is ordered fresh first, then by gap.
        return deals.Deals.FirstOrDefault(deal => !deal.Evidence.IsStale) is { } top ? [Candidate(top, marketKey)] : [];
    }

    static ActivityCandidate Candidate(MarketDeal deal, string marketKey)
    {
        var evidence = deal.Evidence;
        var (code, what) = deal.Kind switch
        {
            DealKinds.BelowVendor => ("DEAL_BELOW_VENDOR", "the cheapest ask was below the observed vendor sell price"),
            DealKinds.CraftSpread => ("DEAL_CRAFT_SPREAD", "the estimated reagent cost was below the output's typical ask value after the recorded cut"),
            _ => ("DEAL_BELOW_TYPICAL", "the cheapest ask was well below the item's typical price")
        };
        var (source, origin, factType) = evidence.IsFixture
            ? ("Sample scan", "In the sample scan", FactTypes.Fixture)
            : ("Your scan", "Observed in your scans", evidence.FactType);
        return new(
            $"market:deal:{marketKey}", ActivityKinds.MarketDeal, "Market", $"Check a possible deal: {deal.ItemName}", code,
            string.Create(CultureInfo.InvariantCulture, $"{origin} at {evidence.ObservedAt:u}: {what}. The comparison gap was {deal.ProfitCopper}c under the stated assumptions, not a return estimate."),
            string.Create(CultureInfo.InvariantCulture, $"{deal.Kind}:{deal.ItemId}:{deal.Craft?.RecipeId}:{evidence.ObservedAt.UtcTicks}"),
            5, AdvisorConfidence.Estimated)
        {
            Prerequisites = [new("The item or required reagents are still listed at the observed prices", PrerequisiteStates.Unknown, "Check the auction house in game; a scan is a snapshot.")],
            GoldUnknownReason = "A price gap in a scan is a signal, not a return estimate.",
            CostCopper = deal.CostCopper,
            ProgressPoints = 1,
            Risk = 0.2,
            RiskReason = deal.Kind == DealKinds.BelowVendor
                ? "The listing may be gone; verify the vendor sell price in game."
                : "Listings may be gone, and a sale at the typical ask is not guaranteed.",
            Evidence =
            [
                new($"{source} ({evidence.Source})", factType,
                    $"{evidence.Confidence} confidence from {evidence.SampleCount} earlier priced scans in 7 days.", evidence.ObservedAt, evidence.IsFixture)
            ],
            Assumptions = [.. deal.Assumptions.Select(assumption => assumption.Text), WorkspaceAdvice.TimeAssumption],
            Link = "/market?tab=deals",
            ItemId = deal.ItemId
        };
    }
}
