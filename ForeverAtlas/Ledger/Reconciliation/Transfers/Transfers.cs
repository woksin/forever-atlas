using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation.Transfers;

/// <summary>
/// Marks a cash flow as a transfer between characters you own. It stays in history and is left out of income and expenses,
/// so moving gold between your own characters is not counted as earning or spending it.
/// </summary>
[Command]
public record MarkInternalTransfer(WorkspaceId WorkspaceId, string LineKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<InternalTransferMarked, ValidationResult> Handle(LedgerReconciliation? reconciliation)
    {
        if (reconciliation?.InternalTransfers.Contains(LineKey) == true)
        {
            return ValidationResult.Error("This cash flow is already marked as an internal transfer.", [nameof(LineKey)], state: "already-transfer");
        }

        return reconciliation?.IsLinked(LineKey) == true
            ? ValidationResult.Error("A linked cash flow cannot be an internal transfer. Unlink it first.", [nameof(LineKey)], state: "is-linked")
            : new InternalTransferMarked(WorkspaceId, LineKey);
    }
}

public class MarkInternalTransferValidator : CommandValidator<MarkInternalTransfer>
{
    public MarkInternalTransferValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.LineKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
    }
}

/// <summary>Brings a cash flow marked as an internal transfer back into income or expenses.</summary>
[Command]
public record UnmarkInternalTransfer(WorkspaceId WorkspaceId, string LineKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<InternalTransferUnmarked, ValidationResult> Handle(LedgerReconciliation? reconciliation) =>
        reconciliation?.InternalTransfers.Contains(LineKey) == true
            ? new InternalTransferUnmarked(WorkspaceId, LineKey)
            : ValidationResult.Error("This cash flow is not marked as an internal transfer.", [nameof(LineKey)], state: "not-transfer");
}

public class UnmarkInternalTransferValidator : CommandValidator<UnmarkInternalTransfer>
{
    public UnmarkInternalTransferValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.LineKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
    }
}

[EventType("ledger-internal-transfer-marked")]
public record InternalTransferMarked(WorkspaceId WorkspaceId, string LineKey);

[EventType("ledger-internal-transfer-unmarked")]
public record InternalTransferUnmarked(WorkspaceId WorkspaceId, string LineKey);
