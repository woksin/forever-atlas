// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Plans.Expiring;

[Command]
public record MarkOpportunityPlanStale(WorkspaceId WorkspaceId, OpportunityPlanId PlanId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, OpportunityPlans? plan, TimeProvider clock) =>
        PlanTransitions.Expire(workspace, WorkspaceId, plan, PlanId, clock.GetUtcNow());
}
