using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.Reconciliation.Dismissing;

/// <summary>
/// Declares that two similar cash flows are different movements. The pair is not suggested again; both lines stay in the totals.
/// </summary>
[Command]
public record DismissDuplicateCandidate(WorkspaceId WorkspaceId, CashFlowKey FirstKey, CashFlowKey SecondKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public async Task<Result<DuplicateCandidateDismissed, ValidationResult>> Handle(
        LedgerReconciliation? reconciliation, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (!await CashFlowMembership.Confirm(WorkspaceId, pipeline, cancellationToken, FirstKey.Value, SecondKey.Value))
            return ValidationResult.Error("Cash flow not found in this workspace.");

        var pair = CashFlowKeys.PairKey(FirstKey.Value, SecondKey.Value);
        return reconciliation?.DismissedPairs.Contains(pair) == true
            ? ValidationResult.Error("This pair is already dismissed.", [nameof(SecondKey)], state: "already-dismissed")
            : new DuplicateCandidateDismissed(WorkspaceId, pair);
    }
}

public class DismissDuplicateCandidateValidator : CommandValidator<DismissDuplicateCandidate>
{
    public DismissDuplicateCandidateValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.FirstKey == null ? null : command.FirstKey.Value)
            .Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.")
            .OverridePropertyName(nameof(DismissDuplicateCandidate.FirstKey));
        RuleFor(command => command.SecondKey == null ? null : command.SecondKey.Value)
            .Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.")
            .OverridePropertyName(nameof(DismissDuplicateCandidate.SecondKey));
        RuleFor(command => command.SecondKey).NotEqual(command => command.FirstKey)
            .WithMessage("A cash flow cannot be compared with itself.").WithState(_ => "same-line")
            .When(command => CashFlowKeys.IsValid(command.FirstKey?.Value) && CashFlowKeys.IsValid(command.SecondKey?.Value));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("ledger-duplicate-candidate-dismissed")]
public record DuplicateCandidateDismissed(WorkspaceId WorkspaceId, string PairKey);
