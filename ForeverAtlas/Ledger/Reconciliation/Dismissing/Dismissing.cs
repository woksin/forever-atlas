using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation.Dismissing;

/// <summary>
/// Declares that two similar cash flows are different movements. The pair is not suggested again; both lines stay in the totals.
/// </summary>
[Command]
public record DismissDuplicateCandidate(WorkspaceId WorkspaceId, string FirstKey, string SecondKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null
        ? ReconciliationId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public async Task<Result<DuplicateCandidateDismissed, ValidationResult>> Handle(LedgerReconciliation? reconciliation, IDecisionReads reads)
    {
        if (!await CashFlowKeys.BelongTo(WorkspaceId, reads, FirstKey, SecondKey))
            return ValidationResult.Error("Cash flow not found in this workspace.");

        if (FirstKey == SecondKey)
        {
            return ValidationResult.Error("A cash flow cannot be compared with itself.", [nameof(SecondKey)], state: "same-line");
        }

        var pair = CashFlowKeys.PairKey(FirstKey, SecondKey);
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
        RuleFor(command => command.FirstKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
        RuleFor(command => command.SecondKey).Must(CashFlowKeys.IsValid).WithMessage("Choose a cash flow from the ledger.");
    }
}

[EventType("ledger-duplicate-candidate-dismissed")]
public record DuplicateCandidateDismissed(WorkspaceId WorkspaceId, string PairKey);
