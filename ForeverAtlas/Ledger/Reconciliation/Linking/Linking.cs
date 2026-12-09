using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.Reconciliation.Linking;

/// <summary>
/// Declares that two lines are the same cash movement seen in two sources. The secondary line stays in history and leaves the totals.
/// Nothing is linked unless the user asks for it.
/// </summary>
[Command]
public record LinkCashFlows(WorkspaceId WorkspaceId, CashFlowKey PrimaryKey, CashFlowKey SecondaryKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public async Task<Result<CashFlowsLinked, ValidationResult>> Handle(
        LedgerReconciliation? reconciliation, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (!await CashFlowMembership.Confirm(WorkspaceId, pipeline, cancellationToken, PrimaryKey.Value, SecondaryKey.Value))
            return ValidationResult.Error("Cash flow not found in this workspace.");

        if (reconciliation is not null && (reconciliation.IsLinked(PrimaryKey.Value) || reconciliation.IsLinked(SecondaryKey.Value)))
        {
            return ValidationResult.Error("One of the cash flows is already linked. Unlink it first.", [nameof(SecondaryKey)], state: "already-linked");
        }

        if (reconciliation is not null && (reconciliation.InternalTransfers.Contains(PrimaryKey.Value) || reconciliation.InternalTransfers.Contains(SecondaryKey.Value)))
        {
            return ValidationResult.Error("An internal transfer cannot also be a duplicate. Unmark the transfer first.", [nameof(SecondaryKey)], state: "is-transfer");
        }

        return new CashFlowsLinked(WorkspaceId, PrimaryKey.Value, SecondaryKey.Value);
    }
}

public class LinkCashFlowsValidator : CommandValidator<LinkCashFlows>
{
    public LinkCashFlowsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PrimaryKey == null ? null : command.PrimaryKey.Value)
            .Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.")
            .OverridePropertyName(nameof(LinkCashFlows.PrimaryKey));
        RuleFor(command => command.SecondaryKey == null ? null : command.SecondaryKey.Value)
            .Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.")
            .OverridePropertyName(nameof(LinkCashFlows.SecondaryKey));
        RuleFor(command => command.SecondaryKey).NotEqual(command => command.PrimaryKey)
            .WithMessage("A cash flow cannot be linked to itself.").WithState(_ => "same-line")
            .When(command => CashFlowKeys.IsValid(command.PrimaryKey?.Value) && CashFlowKeys.IsValid(command.SecondaryKey?.Value));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("ledger-cash-flows-linked")]
public record CashFlowsLinked(WorkspaceId WorkspaceId, string PrimaryKey, string SecondaryKey);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("ledger-cash-flows-unlinked")]
public record CashFlowsUnlinked(WorkspaceId WorkspaceId, string PrimaryKey, string SecondaryKey);
