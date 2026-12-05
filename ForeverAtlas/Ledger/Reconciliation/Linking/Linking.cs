using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation.Linking;

/// <summary>
/// Declares that two lines are the same cash movement seen in two sources. The secondary line stays in history and leaves the totals.
/// Nothing is linked unless the user asks for it.
/// </summary>
[Command]
public record LinkCashFlows(WorkspaceId WorkspaceId, string PrimaryKey, string SecondaryKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<CashFlowsLinked, ValidationResult> Handle(LedgerReconciliation? reconciliation)
    {
        if (PrimaryKey == SecondaryKey)
        {
            return ValidationResult.Error("A cash flow cannot be linked to itself.", [nameof(SecondaryKey)], state: "same-line");
        }

        if (reconciliation is not null && (reconciliation.IsLinked(PrimaryKey) || reconciliation.IsLinked(SecondaryKey)))
        {
            return ValidationResult.Error("One of the cash flows is already linked. Unlink it first.", [nameof(SecondaryKey)], state: "already-linked");
        }

        if (reconciliation is not null && (reconciliation.InternalTransfers.Contains(PrimaryKey) || reconciliation.InternalTransfers.Contains(SecondaryKey)))
        {
            return ValidationResult.Error("An internal transfer cannot also be a duplicate. Unmark the transfer first.", [nameof(SecondaryKey)], state: "is-transfer");
        }

        return new CashFlowsLinked(WorkspaceId, PrimaryKey, SecondaryKey);
    }
}

public class LinkCashFlowsValidator : CommandValidator<LinkCashFlows>
{
    public LinkCashFlowsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.PrimaryKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
        RuleFor(command => command.SecondaryKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
    }
}

/// <summary>Brings a linked secondary line back into the totals.</summary>
[Command]
public record UnlinkCashFlows(WorkspaceId WorkspaceId, string SecondaryKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<CashFlowsUnlinked, ValidationResult> Handle(LedgerReconciliation? reconciliation) =>
        reconciliation?.Links.FirstOrDefault(link => link.SecondaryKey == SecondaryKey) is { } link
            ? new CashFlowsUnlinked(WorkspaceId, link.PrimaryKey, link.SecondaryKey)
            : ValidationResult.Error("That cash flow is not linked.", [nameof(SecondaryKey)], state: "not-linked");
}

public class UnlinkCashFlowsValidator : CommandValidator<UnlinkCashFlows>
{
    public UnlinkCashFlowsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SecondaryKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
    }
}

[EventType("ledger-cash-flows-linked")]
public record CashFlowsLinked(WorkspaceId WorkspaceId, string PrimaryKey, string SecondaryKey);

[EventType("ledger-cash-flows-unlinked")]
public record CashFlowsUnlinked(WorkspaceId WorkspaceId, string PrimaryKey, string SecondaryKey);
