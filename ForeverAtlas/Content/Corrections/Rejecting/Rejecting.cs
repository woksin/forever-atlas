using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Corrections.KnowledgeCorrections;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Content.Corrections.Rejecting;

/// <summary>
/// Rejects a proposed correction in its workspace. It stays in the audit trail as rejected.
/// </summary>
[Command]
public record RejectKnowledgeCorrection(WorkspaceId WorkspaceId, CorrectionId CorrectionId, ContentReviewer? Reviewer, CorrectionRejectionReason Reason)
{
    public Result<EventForEventSourceId, ValidationResult> Handle([LookUpBy(nameof(CorrectionId))] CorrectionReview? correction)
    {
        if (CorrectionReview.ReviewRefusal(correction, WorkspaceId) is { } refusal)
        {
            return refusal;
        }

        return new EventForEventSourceId(CorrectionId, new KnowledgeCorrectionRejected(Reviewer!.Value.Trim(), Reason));
    }
}

public class RejectKnowledgeCorrectionValidator : CommandValidator<RejectKnowledgeCorrection>
{
    public RejectKnowledgeCorrectionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CorrectionId).NotNull().NotEqual(CorrectionId.NotSet);
        RuleFor(command => command.Reviewer == null ? null : command.Reviewer.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(RejectKnowledgeCorrection.Reviewer));
        RuleFor(command => command.Reason).IsInEnum();
    }
}
