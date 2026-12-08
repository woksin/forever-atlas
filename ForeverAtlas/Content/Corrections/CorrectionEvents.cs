using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Content.Corrections;

/// <summary>
/// One piece of support for a correction: a web link or the proposer's own short observation.
/// </summary>
/// <param name="Kind">Whether <paramref name="Value"/> is a link or a personal observation.</param>
/// <param name="Value">The http/https URL, or the observation note.</param>
public record CorrectionEvidence(CorrectionEvidenceKind Kind, string Value);

/// <summary>
/// Someone proposed a different value for a field of a catalog row. Nothing changes until a reviewer accepts it.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("knowledge-correction-proposed")]
public record KnowledgeCorrectionProposed(
    WorkspaceId WorkspaceId,
    ContentSubject Target,
    string FieldKey,
    string ProposedValue,
    IEnumerable<CorrectionEvidence> Evidence,
    string Proposer);

[OwnedBy(EventOwnership.ViaCorrection)]
[EventType("knowledge-correction-accepted")]
public record KnowledgeCorrectionAccepted(string Reviewer, CorrectionAcceptanceReason Reason);

[OwnedBy(EventOwnership.ViaCorrection)]
[EventType("knowledge-correction-rejected")]
public record KnowledgeCorrectionRejected(string Reviewer, CorrectionRejectionReason Reason);
