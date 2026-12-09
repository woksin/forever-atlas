using System.Collections.Immutable;
using System.Globalization;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Content.Corrections.KnowledgeCorrections;

/// <summary>The source-scoped state needed to decide whether a correction can still be reviewed.</summary>
[ReadModel]
public record CorrectionReview([Key] CorrectionId Id, WorkspaceId? WorkspaceId, EventSequenceNumber? ProposalSequence)
{
    public ImmutableDictionary<string, string> OutcomesBySequence { get; init; } = ImmutableDictionary<string, string>.Empty;

    internal static ValidationResult? ReviewRefusal(CorrectionReview? review, WorkspaceId workspaceId)
    {
        if (review is not { ProposalSequence: { } proposal } || !review.BelongsTo(workspaceId))
        {
            return ValidationResult.Error("The correction does not exist.", [nameof(CorrectionId)], state: "unknown-correction");
        }

        if (review.FirstOutcomeAfter(proposal.Value) is { } status)
        {
            return ValidationResult.Error($"Only a proposed correction can be reviewed; this one is {status}.", [nameof(CorrectionId)], state: "not-proposed");
        }

        return null;
    }

    bool BelongsTo(WorkspaceId workspaceId) => Id != CorrectionId.NotSet && WorkspaceId == workspaceId;

    string? FirstOutcomeAfter(ulong proposalSequence) => OutcomesBySequence
        .Select(entry => (Sequence: ulong.Parse(entry.Key, CultureInfo.InvariantCulture), Outcome: entry.Value))
        .Where(entry => entry.Sequence > proposalSequence)
        .DefaultIfEmpty()
        .MinBy(entry => entry.Sequence).Outcome;
}

public class CorrectionReviewProjection : IProjectionFor<CorrectionReview>
{
    // The old fold ignored terminal facts before the first proposal, then kept the first outcome.
    // Record only outcome names and sequence numbers so the decision can preserve that ordering on replay.
    public void Define(IProjectionBuilderFor<CorrectionReview> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<KnowledgeCorrectionProposed>(from => from
            .SetOnce(review => review.WorkspaceId).To(proposed => proposed.WorkspaceId)
            .SetOnce(review => review.ProposalSequence).ToEventContextProperty(context => context.SequenceNumber.Value))
        .From<KnowledgeCorrectionAccepted>(from => from
            .Set<string>(review => review.OutcomesBySequence, context => context.SequenceNumber.Value).ToValue(nameof(CorrectionStatus.Accepted)))
        .From<KnowledgeCorrectionRejected>(from => from
            .Set<string>(review => review.OutcomesBySequence, context => context.SequenceNumber.Value).ToValue(nameof(CorrectionStatus.Rejected)))
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CorrectionRemovedWithWorkspace>();
}
