// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddOpportunityPlans()
        {
            if (export.OpportunityPlans is not { Length: > 0 } entries) return null;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            if (entries.Length > PlanInputs.MaxPlans || !entries.All(entry => IsValidPlan(entry) && keys.Add(entry.CandidateKey)))
                return $"The opportunity plans section {Invalid}";

            foreach (var entry in entries)
            {
                var id = OpportunityPlanId.For(workspace, entry.CandidateKey);
                // Backups don't prove that market evidence or free holdings still apply, particularly after a merge.
                // Restore the intentions as history and never activate claims through the backup path.
                Events.Add(new(id, new OpportunityPlanAdopted(workspace, entry.CandidateKey, entry.Scenario, null,
                    entry.ValidUntil ?? entry.AdoptedAt, OpportunityClaims(entry), entry.GoldBudgetCopper, entry.AdoptedAt)));
                if (entry.EvidenceExpired || entry.State == OpportunityPlanState.Saved)
                    Events.Add(new(id, new OpportunityPlanEvidenceExpired()));
                if (entry.State == OpportunityPlanState.Abandoned) Events.Add(new(id, new OpportunityPlanAbandoned()));
                if (entry.State == OpportunityPlanState.Completed) Events.Add(new(id, new OpportunityPlanCompleted()));
                if (entry.State == OpportunityPlanState.Saved && !entry.EvidenceExpired)
                    Warn(WorkspaceImportWarnings.OpportunityPlanRestoredStale);
            }
            Sections.Add(new(WorkspaceImportSections.OpportunityPlans, entries.Length, 0));
            return null;
        }

        OpportunityItemClaim[] OpportunityClaims(OpportunityPlanExport plan)
        {
            var claims = new List<OpportunityItemClaim>(plan.ItemClaims.Length);
            foreach (var claim in plan.ItemClaims)
            {
                if (claim.CharacterId is not { } source)
                {
                    claims.Add(claim);
                    continue;
                }
                if (Entered(source.Value) is { } owner && IsActiveOwner(owner) &&
                    !claims.Exists(row => row.ItemId == claim.ItemId && row.CharacterId == owner))
                    claims.Add(claim with { CharacterId = owner });
                else
                    Warn(WorkspaceImportWarnings.OpportunityClaimCharacterUnavailable);
            }
            return [.. claims];
        }

        static bool IsValidPlan(OpportunityPlanExport? plan) =>
            plan is { Scenario: { ItemNumber: null or > 0, ModelVersion: "generic-v1" } scenario } &&
            scenario.MarketKey?.Value is { Length: <= 120 } && PlayerContext.IsCanonical(scenario.MarketKey) &&
            PlanInputs.IsCandidateKey(plan.CandidateKey, scenario.Strategy) && (scenario.ItemNumber is not { } item ||
                plan.CandidateKey.StartsWith($"{MarketItemId.For(scenario.MarketKey, item).Value:D}~", StringComparison.Ordinal)) &&
            scenario.EvaluatedAt != default && plan.AdoptedAt >= scenario.EvaluatedAt && (plan.ValidUntil is not { } until || plan.AdoptedAt < until) &&
            Enum.IsDefined(plan.State) && PlanInputs.AreClaimsValid(plan.ItemClaims) && PlanInputs.IsBudget(plan.GoldBudgetCopper);
    }
}
