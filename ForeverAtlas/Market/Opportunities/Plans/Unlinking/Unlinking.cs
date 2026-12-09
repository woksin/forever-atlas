// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Opportunities.Plans.Unlinking;

[Command]
public record UnlinkOpportunityLedgerEntry(WorkspaceId WorkspaceId, OpportunityPlanId PlanId, CashFlowKey LedgerEntryId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, OpportunityPlans? plan)
    {
        if (!PlanTransitions.OwnsPlan(workspace, WorkspaceId, plan, PlanId))
            return ValidationResult.Error("Choose an opportunity plan in this workspace.", [nameof(PlanId)]);
        var key = LedgerEntryId.Value;
        return plan!.LedgerEntryIds.Contains(key, StringComparer.Ordinal)
            ? Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(PlanId, new OpportunityPlanLedgerUnlinked(key))])
            : PlanTransitions.Unchanged();
    }
}

public class UnlinkOpportunityLedgerEntryValidator : CommandValidator<UnlinkOpportunityLedgerEntry>
{
    public UnlinkOpportunityLedgerEntryValidator()
    {
        RuleFor(command => command.LedgerEntryId).Must(key => OpportunityLedgerCash.IsKey(key ?? string.Empty))
            .WithMessage("Choose a linked cash flow.");
    }
}

/// <summary>Releases only the specified flow so the player can correct the attribution.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("opportunity-plan-ledger-unlinked")]
[RemoveConstraint(OpportunityPlanLedgerLinked.ConstraintName, Properties = [nameof(OpportunityPlanLedgerUnlinked.LedgerEntryId)])]
public record OpportunityPlanLedgerUnlinked(string LedgerEntryId);
