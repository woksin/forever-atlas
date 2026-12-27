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
        var code = deal.Kind switch
        {
            DealKinds.BelowVendor => "DEAL_BELOW_VENDOR",
            DealKinds.CraftSpread => "DEAL_CRAFT_SPREAD",
            _ => "DEAL_BELOW_TYPICAL"
        };
        var (source, factType) = evidence.IsFixture ? ("Sample scan", FactTypes.Fixture) : ("Your scan", evidence.FactType);
        return new(
            $"market:deal:{marketKey}", ActivityKinds.MarketDeal, "Market", AdviceNotes.DealTitle(deal.ItemName), code,
            AdviceNotes.DealWhy(code, evidence.IsFixture, evidence.ObservedAt, deal.ProfitCopper),
            string.Create(CultureInfo.InvariantCulture, $"{deal.Kind}:{deal.ItemId}:{deal.Craft?.RecipeId}:{evidence.ObservedAt.UtcTicks}"),
            5, AdvisorConfidence.Estimated)
        {
            Prerequisites = [new("The item or required reagents are still listed at the observed prices", PrerequisiteStates.Unknown, "Check the auction house in game; a scan is a snapshot.")],
            GoldUnknownReason = AdviceNotes.DealReturn(),
            CostCopper = deal.CostCopper,
            ProgressPoints = 1,
            Risk = 0.2,
            RiskReason = AdviceNotes.DealRisk(deal.Kind == DealKinds.BelowVendor),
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
