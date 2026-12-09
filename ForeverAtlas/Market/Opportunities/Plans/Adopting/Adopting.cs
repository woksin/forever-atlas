// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Plans.Adopting;

[Command]
public record AdoptOpportunityPlan(WorkspaceId WorkspaceId, MarketKey MarketKey, OpportunityCandidateKey CandidateKey, string ExpectedVersion,
    OpportunityItemClaim[] ItemClaims, Copper GoldBudgetCopper) : ICanProvideEventSourceId
{
    long BudgetCopper => GoldBudgetCopper?.Value ?? 0L;

    public EventSourceId GetEventSourceId() => WorkspaceId is null || WorkspaceId == WorkspaceId.NotSet || !PlanInputs.IsCandidateKey(CandidateKey?.Value)
        ? EventSourceId.Unspecified : OpportunityPlanId.For(WorkspaceId, CandidateKey!.Value);

    [Unprotected("Candidate evidence, stock and spendable gold are advisory snapshots. The injected workspace and candidate plan guard this write; distinct plans can race on resource checks (ADR 0239).")]
    public async Task<Result<OpportunityPlanDecision, ValidationResult>> Provide(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, OpportunityPlans? existing, GenericOpportunities opportunities,
        IReadModels readModels, IItemPriceLookup prices, TimeProvider clock, IHttpContextAccessor requests, CancellationToken cancellationToken)
    {
        if (!PlanInputs.IsOwned(workspace, WorkspaceId))
            return ValidationResult.Error("Choose an active non-demo workspace.", [nameof(WorkspaceId)]);
        if (existing is not null) return AlreadyAdopted(existing);

        var page = await opportunities.Find(WorkspaceId, MarketKey, 0, null, null, CandidateKey.Value, ExpectedVersion, requests.HttpContext, cancellationToken);
        var candidate = page.Rows.SingleOrDefault();
        if (candidate is null || !CanAdopt(candidate, clock.GetUtcNow())) return ReevaluationRequired();

        var plans = await OpportunityPlans.Read(WorkspaceId, readModels);
        if (plans.Count() >= PlanInputs.MaxPlans)
            return ValidationResult.Error("This workspace holds as many opportunity plans as it can keep.", [nameof(WorkspaceId)]);

        if (await PlanCapacity.Validate(workspace!, MarketKey, ItemClaims, BudgetCopper, readModels, prices, clock) is { } refusal)
            return refusal;
        if (candidate.Evidence.ValidUntil <= clock.GetUtcNow()) return ReevaluationRequired();

        var scenario = new OpportunityPlanScenario(candidate.MarketKey, candidate.Strategy, candidate.ItemNumber, candidate.ModelVersion, candidate.EvaluatedAt);
        return new OpportunityPlanDecision([new(GetEventSourceId(), new OpportunityPlanAdopted(WorkspaceId, CandidateKey.Value, scenario,
            OpportunityPlanEvidence.From(candidate), candidate.Evidence.ValidUntil, ItemClaims, BudgetCopper))]);
    }

    public IEnumerable<EventForEventSourceId> Handle(OpportunityPlanDecision decision) => decision.Events;

    bool CanAdopt(OpportunityCandidate candidate, DateTimeOffset now) => !candidate.IsFixture && candidate.Version == ExpectedVersion &&
        candidate.Evidence.ValidUntil > now && OpportunityPlanEvidence.CanRetain(candidate.Evidence);

    static ValidationResult ReevaluationRequired() =>
        ValidationResult.Error("ReevaluationRequired: refresh the candidate and review its current evidence.", [nameof(ExpectedVersion)]);

    Result<OpportunityPlanDecision, ValidationResult> AlreadyAdopted(OpportunityPlans existing) =>
        existing.WorkspaceId == WorkspaceId && existing.Scenario.MarketKey == MarketKey && existing.CandidateKey == CandidateKey.Value &&
        existing.Evidence?.Version == ExpectedVersion && existing.GoldBudgetCopper == BudgetCopper &&
        existing.ItemClaims.Length == ItemClaims.Length && existing.ItemClaims.ToHashSet().SetEquals(ItemClaims)
            ? new OpportunityPlanDecision([])
            : ValidationResult.Error("This candidate already has a plan in this workspace.", [nameof(CandidateKey)]);
}

public record OpportunityPlanDecision(IEnumerable<EventForEventSourceId> Events);

public class AdoptOpportunityPlanValidator : CommandValidator<AdoptOpportunityPlan>
{
    public AdoptOpportunityPlanValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<MarketKey>(command => command.MarketKey).Must(market => market?.Value is { Length: <= 120 } && PlayerContext.IsCanonical(market));
        RuleFor<OpportunityCandidateKey>(command => command.CandidateKey).Must(key => PlanInputs.IsCandidateKey(key?.Value));
        RuleFor(command => command.ExpectedVersion).Must(version => Guid.TryParseExact(version, "D", out var id) && id != Guid.Empty);
        RuleFor(command => command.ItemClaims).Must(PlanInputs.AreClaimsValid);
        RuleFor<Copper>(command => command.GoldBudgetCopper).Must(budget => PlanInputs.IsBudget(budget?.Value ?? 0L));
    }
}
