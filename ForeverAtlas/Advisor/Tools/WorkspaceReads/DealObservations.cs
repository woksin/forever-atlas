using ForeverAtlas.Market.Deals.Finding;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    const int MaximumDealAssumptions = 8;
    const int MaximumDealReagents = 12;

    public async Task<DealObservations> Deals(WorkspaceToolScope scope, string marketKey, int page, CancellationToken token)
    {
        var result = await MarketDeals.DealsForWorkspace(scope.WorkspaceId, new(marketKey), _models, _clock).WaitAsync(token);
        var rows = result.Deals.Select(deal => Deal(deal, result.ComputedAt));
        return new(result.ScannedItems, result.StaleItems, result.HiddenDeals, result.Thresholds.MaxScanAgeHours, result.CutBasisPoints,
            Observations(rows, page, new("Forever Atlas workspace-owned auction scans", result.ComputedAt)));
    }

    static DealObservation Deal(MarketDeal deal, DateTimeOffset asOf) => new(
        Clip(deal.Kind), deal.ItemId, Clip(deal.ItemName), deal.AskCopper, deal.CompareCopper, deal.CostCopper, deal.ProfitCopper,
        deal.PercentOfTypical, Evidence(deal.Evidence, asOf), deal.VendorObservedAt,
        deal.Craft is { } craft ? Craft(craft, asOf) : null,
        [.. deal.Assumptions.Take(MaximumDealAssumptions).Select(assumption => Clip(assumption.Text))]);

    static DealScanObservation Evidence(DealEvidence evidence, DateTimeOffset asOf) => new(
        Clip(evidence.Source), Clip(evidence.FactType), evidence.ObservedAt, ScanAge(asOf, evidence.ObservedAt),
        evidence.IsStale, evidence.IsFixture, evidence.SampleCount, Clip(evidence.Confidence), evidence.UnitsListed);

    static DealCraftObservation Craft(DealCraft craft, DateTimeOffset asOf) => new(
        craft.RecipeId, Clip(craft.RecipeName), Clip(craft.ProfessionKey), craft.OutputQuantity, craft.TypicalUnitCopper, craft.Reagents.Length,
        [.. craft.Reagents.Take(MaximumDealReagents).Select(row => new DealReagentObservation(row.ItemId, Clip(row.ItemName), row.Quantity,
            row.UnitCopper, Clip(row.Source), Clip(row.FactType), row.ObservedAt, ScanAge(asOf, row.ObservedAt), row.IsStale, row.IsFixture))]);

    static long ScanAge(DateTimeOffset asOf, DateTimeOffset observedAt) => Math.Max(0, (long)(asOf - observedAt).TotalSeconds);
}

public sealed record DealObservations(int ScannedItems, int StaleItems, int HiddenDeals, int MaxScanAgeHours, int? CutBasisPoints,
    ObservationPage<DealObservation> Deals);
public sealed record DealObservation(string Kind, int ItemId, string ItemName, long? AskCopper, long CompareCopper, long CostCopper,
    long ComparisonGapCopper, double? PercentOfTypical, DealScanObservation Evidence, DateTimeOffset? VendorObservedAt,
    DealCraftObservation? Craft, string[] Assumptions);
public sealed record DealScanObservation(string Source, string FactType, DateTimeOffset ObservedAt, long ScanAgeSeconds, bool IsStale,
    bool IsFixture, int SampleCount, string Confidence, long? UnitsListed);
public sealed record DealCraftObservation(int RecipeId, string RecipeName, string ProfessionKey, int OutputQuantity, long TypicalUnitCopper,
    int ReagentCount, DealReagentObservation[] Reagents);
public sealed record DealReagentObservation(int ItemId, string ItemName, int Quantity, long UnitCopper, string Source, string FactType,
    DateTimeOffset ObservedAt, long ScanAgeSeconds, bool IsStale, bool IsFixture);
