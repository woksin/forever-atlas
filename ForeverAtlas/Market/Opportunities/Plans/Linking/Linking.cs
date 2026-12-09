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
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Opportunities.Plans.Linking;

[Command]
public record LinkOpportunityLedgerEntry(WorkspaceId WorkspaceId, OpportunityPlanId PlanId, CashFlowKey LedgerEntryId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    [Unprotected("Ledger lines are advisory snapshots; outcomes always recheck current counted status. The plan and workspace are guarded and Chronicle enforces exclusive flow ownership.")]
    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, OpportunityPlans? plan, IReadModels models, CancellationToken cancellationToken)
    {
        if (!PlanTransitions.OwnsPlan(workspace, WorkspaceId, plan, PlanId))
            return ValidationResult.Error("Choose an opportunity plan in this workspace.", [nameof(PlanId)]);
        var key = LedgerEntryId.Value;
        if (plan!.LedgerEntryIds.Contains(key, StringComparer.Ordinal)) return PlanTransitions.Unchanged();

        var lines = await LedgerStatement.ReadLines(WorkspaceId, models, cancellationToken);
        if (!lines.Any(line => line.Key == key && OpportunityLedgerCash.CanAttribute(line)))
            return ValidationResult.Error("Choose an existing cash flow in this workspace.", [nameof(LedgerEntryId)]);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([new(PlanId, new OpportunityPlanLedgerLinked(key))]);
    }
}

public class LinkOpportunityLedgerEntryValidator : CommandValidator<LinkOpportunityLedgerEntry>
{
    public LinkOpportunityLedgerEntryValidator()
    {
        RuleFor(command => command.LedgerEntryId).Must(key => OpportunityLedgerCash.IsKey(key ?? string.Empty))
            .WithMessage("Choose an existing cash flow in this workspace.");
    }
}

/// <summary>Claims an existing Ledger cash-flow key on the plan's stream. No economic fact is copied.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("opportunity-plan-ledger-linked")]
public record OpportunityPlanLedgerLinked(
    [property: Unique(OpportunityPlanLedgerLinked.ConstraintName, Mode = UniqueConstraintMode.PerValue)] string LedgerEntryId)
{
    internal const string ConstraintName = "opportunity-plan-ledger-entry-owner";
}
