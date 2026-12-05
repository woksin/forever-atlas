using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Corrections.KnowledgeCorrections;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Content.Corrections.Accepting;

/// <summary>
/// Accepts a proposed correction in its workspace. The value then shows as an override beside the original.
/// </summary>
[Command]
public record AcceptKnowledgeCorrection(WorkspaceId WorkspaceId, CorrectionId CorrectionId, string Reviewer, CorrectionAcceptanceReason Reason)
{
    public Task<Result<KnowledgeCorrection, ValidationResult>> Provide(IReadModels readModels) =>
        KnowledgeCorrection.ProposedInWorkspace(CorrectionId, WorkspaceId, readModels);

    // WorkspaceId is the first event source candidate, so the correction stream is named explicitly.
    public EventForEventSourceId Handle(KnowledgeCorrection correction) => new(CorrectionId, new KnowledgeCorrectionAccepted(Reviewer.Trim(), Reason));
}

public class AcceptKnowledgeCorrectionValidator : CommandValidator<AcceptKnowledgeCorrection>
{
    public AcceptKnowledgeCorrectionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CorrectionId).NotNull().NotEqual(CorrectionId.NotSet);
        RuleFor(command => command.Reviewer).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Reason).IsInEnum();
    }
}
