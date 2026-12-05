using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content.Timeline.Cancellation;
using ForeverAtlas.Content.Timeline.Rescheduling;

namespace ForeverAtlas.Content.Timeline.Listing;

/// <summary>
/// A recorded source link. Evidence for the facts that cite it.
/// </summary>
[ReadModel]
public record ContentAnnouncement(
    AnnouncementId Id,
    string SourceUrl,
    string HeadlineKey,
    DateTimeOffset? PublishedAt,
    DateTimeOffset ObservedAt,
    GameRegion Region,
    GameRuleset Ruleset,
    string? ContentHash,
    bool IsFixture)
{
    public static ISubject<IEnumerable<ContentAnnouncement>> AllAnnouncements(IReadModels readModels) =>
        readModels.Observe<ContentAnnouncement>(null);

    public static ContentAnnouncement Reduce(ContentAnnouncementObserved observed, ContentAnnouncement? current, EventContext context) =>
        current ?? new(new AnnouncementId(Guid.Parse(context.EventSourceId.Value)), observed.SourceUrl, observed.HeadlineKey, observed.PublishedAt,
            observed.ObservedAt, observed.Region, observed.Ruleset, observed.ContentHash, observed.IsFixture);
}

public enum FactAuditAction
{
    Proposed,
    Verified,
    Rejected,
    Rescheduled,
    Cancelled
}

/// <summary>
/// One review step on a fact: what happened, who did it and when it was recorded.
/// </summary>
public record FactAuditEntry(FactAuditAction Action, string By, DateTimeOffset At, string? Note);

/// <summary>
/// One structured fact on the content timeline with its review state and audit trail.
/// </summary>
[ReadModel]
public record ContentTimelineEntry(
    FactId Id,
    AnnouncementId AnnouncementId,
    ContentFactKind Kind,
    string Assertion,
    IEnumerable<ContentSubject> Subjects,
    FactProposer Proposer,
    ConfidenceClass Confidence,
    ContentFactStatus Status,
    DateTimeOffset? ProposedEffectiveAt,
    DateTimeOffset? EffectiveAt,
    DateTimeOffset? PreviousEffectiveAt,
    DateTimeOffset? VerifiedAt,
    string? RegionalRule,
    FactRejectionReason? RejectionReason,
    bool IsFixture,
    IEnumerable<FactAuditEntry> Audit)
{
    public static ISubject<IEnumerable<ContentTimelineEntry>> Timeline(IReadModels readModels) =>
        readModels.Observe<ContentTimelineEntry>(null);

    public static async Task<ContentTimelineEntry?> FactById(FactId id, IReadModels readModels) =>
        await readModels.GetInstanceById<ContentTimelineEntry>(id.Value);

    public static ContentTimelineEntry Reduce(ContentFactProposed proposed, ContentTimelineEntry? current, EventContext context) =>
        current ?? new(
            new FactId(Guid.Parse(context.EventSourceId.Value)),
            proposed.AnnouncementId,
            proposed.Kind,
            proposed.Assertion,
            proposed.Subjects,
            proposed.Proposer,
            proposed.Confidence,
            ContentFactStatus.Tentative,
            proposed.ProposedEffectiveAt,
            null,
            null,
            null,
            null,
            null,
            proposed.IsFixture,
            [new(FactAuditAction.Proposed, proposed.Proposer.ToString(), context.Occurred, null)]);

    public static ContentTimelineEntry? Reduce(ContentFactVerified verified, ContentTimelineEntry? current, EventContext context) =>
        current is not { Status: ContentFactStatus.Tentative } ? current : current with
        {
            Status = ContentFactStatus.Confirmed,
            EffectiveAt = verified.EffectiveAt,
            VerifiedAt = verified.VerifiedAt,
            Audit = [.. current.Audit, new(FactAuditAction.Verified, verified.Verifier, context.Occurred, null)]
        };

    public static ContentTimelineEntry? Reduce(ContentFactRejected rejected, ContentTimelineEntry? current, EventContext context) =>
        current is not { Status: ContentFactStatus.Tentative } ? current : current with
        {
            Status = ContentFactStatus.Rejected,
            RejectionReason = rejected.Reason,
            Audit = [.. current.Audit, new(FactAuditAction.Rejected, rejected.Reviewer, context.Occurred, rejected.Reason.ToString())]
        };

    public static ContentTimelineEntry? Reduce(ContentReleaseRescheduled rescheduled, ContentTimelineEntry? current, EventContext context) =>
        current is null || !current.Status.DrivesPlans() ? current : current with
        {
            Status = ContentFactStatus.Rescheduled,
            PreviousEffectiveAt = rescheduled.PreviousEffectiveAt,
            EffectiveAt = rescheduled.NewEffectiveAt,
            RegionalRule = rescheduled.RegionalRule,
            Audit = [.. current.Audit, new(FactAuditAction.Rescheduled, rescheduled.Reviewer, context.Occurred, rescheduled.Reason ?? rescheduled.RegionalRule)]
        };

    public static ContentTimelineEntry? Reduce(ContentReleaseCancelled cancelled, ContentTimelineEntry? current, EventContext context) =>
        current is null || !current.Status.DrivesPlans() ? current : current with
        {
            Status = ContentFactStatus.Cancelled,
            Audit = [.. current.Audit, new(FactAuditAction.Cancelled, cancelled.Reviewer, context.Occurred, cancelled.Reason)]
        };
}
