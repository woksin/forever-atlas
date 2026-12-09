// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Plans;

internal static class PlanTransitions
{
    internal static Result<IEnumerable<EventForEventSourceId>, ValidationResult> Close(WorkspaceContents? workspace,
        WorkspaceId workspaceId, OpportunityPlans? plan, OpportunityPlanId id, OpportunityPlanState state, object closed)
    {
        if (!OwnsPlan(workspace, workspaceId, plan, id))
            return ValidationResult.Error("Choose an opportunity plan in this workspace.", ["PlanId"]);
        if (plan!.State == state) return Unchanged();
        if (plan.State != OpportunityPlanState.Saved)
            return ValidationResult.Error("This opportunity plan is already closed.", ["PlanId"]);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(id, closed)]);
    }

    internal static Result<IEnumerable<EventForEventSourceId>, ValidationResult> Expire(WorkspaceContents? workspace,
        WorkspaceId workspaceId, OpportunityPlans? plan, OpportunityPlanId id, DateTimeOffset now)
    {
        if (!OwnsPlan(workspace, workspaceId, plan, id))
            return ValidationResult.Error("Choose an opportunity plan in this workspace.", ["PlanId"]);
        if (plan!.EvidenceExpired) return Unchanged();
        if (plan.State != OpportunityPlanState.Saved || plan.ValidUntil > now)
            return ValidationResult.Error("Only a saved plan with expired evidence can be marked stale.", ["PlanId"]);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(id, new OpportunityPlanEvidenceExpired())]);
    }

    internal static bool OwnsPlan(WorkspaceContents? workspace, WorkspaceId workspaceId, OpportunityPlans? plan, OpportunityPlanId id) =>
        PlanInputs.IsOwned(workspace, workspaceId) && id is not null && id.Value != Guid.Empty && plan is not null &&
        plan.Id == id && plan.WorkspaceId == workspaceId;

    internal static Result<IEnumerable<EventForEventSourceId>, ValidationResult> Unchanged() =>
        Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
}
