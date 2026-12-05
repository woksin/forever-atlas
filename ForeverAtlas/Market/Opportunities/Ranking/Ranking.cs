using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Ranking;

/// <summary>A bounded, on-read comparison; neither the window nor its selections reserve anything.</summary>
[ReadModel]
public record PersonalOpportunityPage(string? Reason, string? SpendableCopper, bool Truncated, PersonalOpportunity[] Rows)
{
    public static Task<PersonalOpportunityPage> PersonalOpportunities(WorkspaceId workspaceId, MarketKey marketKey,
        PersonalOpportunityReader reader, IHttpContextAccessor requests, CancellationToken cancellationToken) =>
        reader.Find(workspaceId, marketKey, requests.HttpContext, cancellationToken);
}

public record PersonalOpportunity(OpportunityCandidate Candidate, string Id, string Strategy, CharacterId? CharacterId, string? CharacterName,
    long? Units, string? AcquisitionCopper, string? RequiredCopper, string? EconomicCostCopper, string? ScoreCopper,
    long? CompetitorUnits, decimal? MarketSharePercent, decimal? CashRecoveryHours, decimal? ActiveHours,
    int? Rank, int? Selection, string Exclusion, string Status, string? Reason, string ManualPurchase,
    PersonalGate[] Gates, PersonalEvidenceRights Rights, PersonalScenarios? Scenarios);

public record PersonalGate(string Gate, string Status, int? ItemId);

public record PersonalEvidenceRights(bool Retention, bool Export, bool AiDisclosure);

public record PersonalScenarios(string InputSource, int HorizonHours, string TargetCopper, string FallbackCopper,
    int FeeBasisPoints, string LostDepositCopper, string OpenDepositCopper, long? MinimumTargetUnits,
    string? BreakEvenCopper, string WorstLossCopper, decimal? BaseRoiPercent, PersonalOutcome[] Outcomes);

public record PersonalOutcome(string Kind, long TargetUnits, string CashDeltaCopper, string ResidualCopper, string EconomicGainCopper);

internal sealed record EvaluatedOpportunity(OpportunityCandidate Candidate, PortfolioOffer Offer, PersonalCandidate? Personal,
    RiskAssessment? Assessment, string Strategy, string? Reason, long? Units, PositionCost? Cost, PersonalScenarios? Scenarios, long? CompetitorUnits = null)
{
    internal PersonalOpportunity ToRow(PortfolioDecision decision, PlayerContext? player) => new(Candidate, Offer.Id, Strategy, Offer.Character,
        Offer.Character is { } character ? player?.NameOf(character) : null, Units,
        Copper(Cost?.CashCopper), Copper(Offer.CashCopper), Copper(Cost?.EconomicCopper),
        decision.Rank is not null ? Copper(Offer.Metrics?.Score) : null,
        CompetitorUnits, Offer.Speculative && CompetitorUnits is > 0 ? Units / (decimal)CompetitorUnits.Value * 100m : null,
        Offer.Metrics?.CashRecoveryHours, Offer.Metrics?.ActiveHours, decision.Rank, decision.Selection,
        decision.Exclusion.ToString(), Offer.Eligibility.ToString(), Reason,
        (Assessment?.ManualPurchase ?? OpportunityStatus.NotApplicable).ToString(),
        Assessment?.Findings.Select(finding => new PersonalGate(finding.Gate.ToString(), finding.Status.ToString(), finding.ItemId)).ToArray() ?? [],
        PersonalEvaluation.RightsFor(Candidate), Scenarios);

    internal static string? Copper(decimal? amount) => amount?.ToString(CultureInfo.InvariantCulture);
}
