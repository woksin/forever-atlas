using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation.Unlinking;

/// <summary>Brings a linked secondary line back into the totals.</summary>
[Command]
public record UnlinkCashFlows(WorkspaceId WorkspaceId, CashFlowKey SecondaryKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<CashFlowsUnlinked, ValidationResult> Handle(LedgerReconciliation? reconciliation) =>
        reconciliation?.Links.FirstOrDefault(link => link.SecondaryKey == SecondaryKey?.Value) is { } link
            ? new CashFlowsUnlinked(WorkspaceId, link.PrimaryKey, link.SecondaryKey)
            : ValidationResult.Error("That cash flow is not linked.", [nameof(SecondaryKey)], state: "not-linked");
}

public class UnlinkCashFlowsValidator : CommandValidator<UnlinkCashFlows>
{
    public UnlinkCashFlowsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SecondaryKey == null ? null : command.SecondaryKey.Value)
            .Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.")
            .OverridePropertyName(nameof(UnlinkCashFlows.SecondaryKey));
    }
}
