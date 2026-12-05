using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Content.Corrections.KnowledgeCorrections;

/// <summary>
/// One step in a correction's life: what happened, who did it and when it was recorded.
/// </summary>
public record CorrectionAuditEntry(CorrectionAuditAction Action, string By, DateTimeOffset At, string? Note);

/// <summary>
/// A proposed correction to a catalog row with its review state and audit trail. Accepted corrections are
/// overrides shown beside <see cref="OriginalValue"/>; the fixture catalogs themselves are never changed, and no
/// other feature recomputes from them yet. Other features may consult <see cref="AcceptedOverrides"/> later.
/// </summary>
[ReadModel]
public record KnowledgeCorrection(
    CorrectionId Id,
    WorkspaceId WorkspaceId,
    ContentSubject Target,
    string FieldKey,
    string? OriginalValue,
    string ProposedValue,
    IEnumerable<CorrectionEvidence> Evidence,
    CorrectionStatus Status,
    string Proposer,
    DateTimeOffset ProposedAt,
    string? Reviewer,
    DateTimeOffset? ReviewedAt,
    CorrectionAcceptanceReason? AcceptanceReason,
    CorrectionRejectionReason? RejectionReason,
    IEnumerable<CorrectionAuditEntry> Audit)
{
    public static KnowledgeCorrection? Reduce(WorkspaceItemRemoved removed, KnowledgeCorrection? current) => null;

    /// <summary>Every correction of the workspace, for the review queue and audit.</summary>
    public static ISubject<IEnumerable<KnowledgeCorrection>> CorrectionsInWorkspace(WorkspaceId workspaceId, IReadModels readModels) =>
        readModels.Observe<KnowledgeCorrection>(correction => correction.WorkspaceId == workspaceId);

    /// <summary>Accepted overrides of the workspace, the read model other features consult.</summary>
    public static ISubject<IEnumerable<KnowledgeCorrection>> AcceptedOverrides(WorkspaceId workspaceId, IReadModels readModels) =>
        readModels.Observe<KnowledgeCorrection>(correction => correction.WorkspaceId == workspaceId && correction.Status == CorrectionStatus.Accepted);

    public static KnowledgeCorrection Reduce(KnowledgeCorrectionProposed proposed, KnowledgeCorrection? current, EventContext context) =>
        current ?? new(
            new CorrectionId(Guid.Parse(context.EventSourceId.Value)),
            proposed.WorkspaceId,
            proposed.Target,
            proposed.FieldKey,
            FixtureCatalogValues.Original(proposed.Target, proposed.FieldKey),
            proposed.ProposedValue,
            proposed.Evidence,
            CorrectionStatus.Proposed,
            proposed.Proposer,
            context.Occurred,
            null,
            null,
            null,
            null,
            [new(CorrectionAuditAction.Proposed, proposed.Proposer, context.Occurred, null)]);

    public static KnowledgeCorrection? Reduce(KnowledgeCorrectionAccepted accepted, KnowledgeCorrection? current, EventContext context) =>
        current is not { Status: CorrectionStatus.Proposed } ? current : current with
        {
            Status = CorrectionStatus.Accepted,
            Reviewer = accepted.Reviewer,
            ReviewedAt = context.Occurred,
            AcceptanceReason = accepted.Reason,
            Audit = [.. current.Audit, new(CorrectionAuditAction.Accepted, accepted.Reviewer, context.Occurred, accepted.Reason.ToString())]
        };

    public static KnowledgeCorrection? Reduce(KnowledgeCorrectionRejected rejected, KnowledgeCorrection? current, EventContext context) =>
        current is not { Status: CorrectionStatus.Proposed } ? current : current with
        {
            Status = CorrectionStatus.Rejected,
            Reviewer = rejected.Reviewer,
            ReviewedAt = context.Occurred,
            RejectionReason = rejected.Reason,
            Audit = [.. current.Audit, new(CorrectionAuditAction.Rejected, rejected.Reviewer, context.Occurred, rejected.Reason.ToString())]
        };

    /// <summary>
    /// Loads a correction only when it belongs to the workspace; a correction of another workspace is reported as unknown.
    /// </summary>
    internal static async Task<Result<KnowledgeCorrection, ValidationResult>> ProposedInWorkspace(CorrectionId id, WorkspaceId workspaceId, IReadModels readModels)
    {
        var correction = await readModels.GetInstanceById<KnowledgeCorrection>(id.Value);
        if (correction is null || correction.Id == CorrectionId.NotSet || correction.WorkspaceId != workspaceId)
        {
            return ValidationResult.Error("The correction does not exist.", [nameof(CorrectionId)], state: "unknown-correction");
        }

        if (correction.Status != CorrectionStatus.Proposed)
        {
            return ValidationResult.Error($"Only a proposed correction can be reviewed; this one is {correction.Status}.", [nameof(CorrectionId)], state: "not-proposed");
        }

        return correction;
    }
}

/// <summary>
/// Proposes a correction to a field of a fixture catalog row. It stays proposed until a reviewer decides; nothing is auto-accepted.
/// </summary>
[Command]
public record ProposeKnowledgeCorrection(
    WorkspaceId WorkspaceId,
    ContentSubject Target,
    string FieldKey,
    string ProposedValue,
    IEnumerable<CorrectionEvidence> Evidence,
    string Proposer)
{
    public (CorrectionId, KnowledgeCorrectionProposed) Handle([GeneratedValue] CorrectionId id) =>
        (id, new(WorkspaceId, Target, FieldKey.Trim().ToLowerInvariant(), ProposedValue.Trim(), [.. Evidence.Select(e => e with { Value = e.Value.Trim() })], Proposer.Trim()));
}

public class ProposeKnowledgeCorrectionValidator : CommandValidator<ProposeKnowledgeCorrection>
{
    public const int MaxFieldKeyLength = 40;
    public const int MaxValueLength = 200;
    public const int MaxEvidence = 5;
    public const int MaxLinkLength = 500;
    public const int MaxObservationLength = 300;

    public ProposeKnowledgeCorrectionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Target).NotNull().DependentRules(() =>
        {
            RuleFor(command => command.Target.Kind).IsInEnum();
            RuleFor(command => command.Target.Key).NotNull().Must(key => !string.IsNullOrWhiteSpace(key?.Value));
        });
        RuleFor(command => command.Target)
            .Must(target => target is not null && FixtureCatalogValues.Exists(target))
            .WithMessage("The catalog row does not exist.");
        RuleFor(command => command.FieldKey).NotEmpty().MaximumLength(MaxFieldKeyLength)
            .Matches("^[A-Za-z][A-Za-z0-9-]*$").WithMessage("A field key is letters, digits and hyphens, starting with a letter.");
        RuleFor(command => command.ProposedValue).NotEmpty().MaximumLength(MaxValueLength);
        RuleFor(command => command.Proposer).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Evidence)
            .Must(evidence => evidence is not null && evidence.Take(MaxEvidence + 1).Count() is >= 1 and <= MaxEvidence)
            .WithMessage($"A correction cites 1 to {MaxEvidence} pieces of evidence.")
            .DependentRules(() => RuleForEach(command => command.Evidence).NotNull().ChildRules(evidence =>
            {
                evidence.RuleFor(value => value.Kind).IsInEnum();
                evidence.RuleFor(value => value.Value).NotEmpty();
                evidence.RuleFor(value => value)
                    .Must(IsValidEvidence)
                    .WithMessage($"A link is an http or https address of at most {MaxLinkLength} characters; an observation is at most {MaxObservationLength} characters.");
            }));
    }

    static bool IsValidEvidence(CorrectionEvidence evidence)
    {
        var value = evidence.Value?.Trim() ?? string.Empty;
        return evidence.Kind switch
        {
            CorrectionEvidenceKind.Link => value.Length <= MaxLinkLength
                && Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
            CorrectionEvidenceKind.PersonalObservation => value.Length is > 0 and <= MaxObservationLength,
            _ => false
        };
    }
}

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
