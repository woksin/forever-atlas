using System.Text.Json.Serialization;
using ForeverAtlas.Market.Opportunities.Demand;
using ForeverAtlas.Market.Opportunities.Backtesting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Candidates;

/// <summary>Bounded, unranked research results for one workspace and market, or a single current evidence version.</summary>
[ReadModel]
public record GenericOpportunityPage(string Status, string? Reason, OpportunityCandidate[] Rows, bool HasMore)
{
    public static Task<GenericOpportunityPage> GenericOpportunitiesInMarket(WorkspaceId workspaceId, MarketKey marketKey,
        int pageIndex, string? strategy, string? sort, string? candidateId, string? expectedVersion,
        GenericOpportunities opportunities, IHttpContextAccessor requests, CancellationToken cancellationToken) =>
        opportunities.Find(workspaceId, marketKey, pageIndex, strategy, sort, candidateId, expectedVersion, requests.HttpContext, cancellationToken);
}

public record OpportunityCandidate(string Id, string Version, WorkspaceId WorkspaceId, MarketKey MarketKey, MarketItemId ItemId,
    string Strategy, string Status, string Reason, DateTimeOffset EvaluatedAt, string ModelVersion, bool IsFixture,
    CandidateEvidence Evidence, CandidateAsk? ObservedAsk, string? ReferenceCopper, decimal? DiscountPercent, string? SummaryMedianCopper,
    decimal? RefillUnitsPerHour, int ObservationCount, bool WarmingUp, CandidateAcquisition? Acquisition)
{
    public int? ItemNumber { get; init; }
    public string? ItemName { get; init; }
    public OpportunityCalibration? Calibration { get; init; }
}

public record CandidateEvidence(string Source, string SnapshotId, string GameBuild, string Coverage, DateTimeOffset ObservedAt,
    DateTimeOffset RetrievedAt, DateTimeOffset ValidUntil, string[] Sources, string[] SnapshotIds, DateTimeOffset OldestObservedAt,
    bool AiDisclosurePermitted)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DemandWindow[]? DemandWindows { get; init; }
}

public record CandidateAsk(string TotalCopper, long Units, string? WholeUnitCopper);

public record CandidateAcquisition(string BuyoutCopper, long Units, int? PrefixTiers, CandidateAsk AverageAsk,
    CandidateAsk MarginalAsk, CandidateAsk? NextAsk, decimal? GapPercent, decimal? ReferencePremiumPercent);
