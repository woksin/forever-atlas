namespace ForeverAtlas.Content.Corrections;

public enum CorrectionStatus
{
    Proposed,
    Accepted,
    Rejected
}

public enum CorrectionEvidenceKind
{
    /// <summary>An http or https link.</summary>
    Link,

    /// <summary>A short note about something the proposer saw in the game themselves.</summary>
    PersonalObservation
}

public enum CorrectionAcceptanceReason
{
    ConfirmedByLink,
    ConfirmedInGame,
    MatchesSeveralSources
}

public enum CorrectionRejectionReason
{
    InsufficientEvidence,
    ContradictedByEvidence,
    Duplicate,
    OutOfScope,
    Other
}

public enum CorrectionAuditAction
{
    Proposed,
    Accepted,
    Rejected
}
