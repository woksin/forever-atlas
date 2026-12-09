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
    HeadlineKey HeadlineKey,
    DateTimeOffset? PublishedAt,
    DateTimeOffset ObservedAt,
    GameRegion Region,
    GameRuleset Ruleset,
    string? ContentHash,
    bool IsFixture)
{
    public static ISubject<IEnumerable<ContentAnnouncement>> AllAnnouncements(IReadModels readModels) =>
        readModels.Observe<ContentAnnouncement>(null);

    // The first observation owns the whole row. Per-field SetOnce would let a duplicate fill in a null date or hash.
    public static ContentAnnouncement Reduce(ContentAnnouncementObserved observed, ContentAnnouncement? current, EventContext context) =>
        current ?? new(new AnnouncementId(Guid.Parse(context.EventSourceId.Value)), observed.SourceUrl, new(observed.HeadlineKey), observed.PublishedAt,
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
        ContentTimelineEntryFold.Propose(proposed, current, context);

    public static ContentTimelineEntry? Reduce(ContentFactVerified verified, ContentTimelineEntry? current, EventContext context) =>
        ContentTimelineEntryFold.Verify(verified, current, context);

    public static ContentTimelineEntry? Reduce(ContentFactRejected rejected, ContentTimelineEntry? current, EventContext context) =>
        ContentTimelineEntryFold.Reject(rejected, current, context);

    public static ContentTimelineEntry? Reduce(ContentReleaseRescheduled rescheduled, ContentTimelineEntry? current, EventContext context) =>
        ContentTimelineEntryFold.Reschedule(rescheduled, current, context);

    public static ContentTimelineEntry? Reduce(ContentReleaseCancelled cancelled, ContentTimelineEntry? current, EventContext context) =>
        ContentTimelineEntryFold.Cancel(cancelled, current, context);
}
