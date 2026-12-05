using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Corrections.KnowledgeCorrections;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Content.Corrections.Rejecting;

/// <summary>
/// Rejects a proposed correction in its workspace. It stays in the audit trail as rejected.
/// </summary>
[Command]
public record RejectKnowledgeCorrection(WorkspaceId WorkspaceId, CorrectionId CorrectionId, string Reviewer, CorrectionRejectionReason Reason)
{
    public Task<Result<KnowledgeCorrection, ValidationResult>> Provide(IReadModels readModels) =>
        KnowledgeCorrection.ProposedInWorkspace(CorrectionId, WorkspaceId, readModels);

    public EventForEventSourceId Handle(KnowledgeCorrection correction) => new(CorrectionId, new KnowledgeCorrectionRejected(Reviewer.Trim(), Reason));
}

public class RejectKnowledgeCorrectionValidator : CommandValidator<RejectKnowledgeCorrection>
{
    public RejectKnowledgeCorrectionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CorrectionId).NotNull().NotEqual(CorrectionId.NotSet);
        RuleFor(command => command.Reviewer).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Reason).IsInEnum();
    }
}
