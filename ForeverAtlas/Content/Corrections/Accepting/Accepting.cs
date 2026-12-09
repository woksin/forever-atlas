using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Corrections.KnowledgeCorrections;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Content.Corrections.Accepting;

/// <summary>
/// Accepts a proposed correction in its workspace. The value then shows as an override beside the original.
/// </summary>
[Command]
public record AcceptKnowledgeCorrection(WorkspaceId WorkspaceId, CorrectionId CorrectionId, ContentReviewer? Reviewer, CorrectionAcceptanceReason Reason)
{
    public Result<EventForEventSourceId, ValidationResult> Handle([LookUpBy(nameof(CorrectionId))] CorrectionReview? correction)
    {
        if (CorrectionReview.ReviewRefusal(correction, WorkspaceId) is { } refusal)
        {
            return refusal;
        }

        // WorkspaceId is the first event source candidate, so the correction stream is named explicitly.
        return new EventForEventSourceId(CorrectionId, new KnowledgeCorrectionAccepted(Reviewer!.Value.Trim(), Reason));
    }
}

public class AcceptKnowledgeCorrectionValidator : CommandValidator<AcceptKnowledgeCorrection>
{
    public AcceptKnowledgeCorrectionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CorrectionId).NotNull().NotEqual(CorrectionId.NotSet);
        RuleFor(command => command.Reviewer == null ? null : command.Reviewer.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(AcceptKnowledgeCorrection.Reviewer));
        RuleFor(command => command.Reason).IsInEnum();
    }
}
