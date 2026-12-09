using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Ledger.Reconciliation.Transfers;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation.Unmarking;

/// <summary>Brings a cash flow marked as an internal transfer back into income or expenses.</summary>
[Command]
public record UnmarkInternalTransfer(WorkspaceId WorkspaceId, CashFlowKey LineKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<InternalTransferUnmarked, ValidationResult> Handle(LedgerReconciliation? reconciliation) =>
        LineKey is not null && reconciliation?.InternalTransfers.Contains(LineKey.Value) == true
            ? new InternalTransferUnmarked(WorkspaceId, LineKey.Value)
            : ValidationResult.Error("This cash flow is not marked as an internal transfer.", [nameof(LineKey)], state: "not-transfer");
}

public class UnmarkInternalTransferValidator : CommandValidator<UnmarkInternalTransfer>
{
    public UnmarkInternalTransferValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.LineKey == null ? null : command.LineKey.Value)
            .Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.")
            .OverridePropertyName(nameof(UnmarkInternalTransfer.LineKey));
    }
}
