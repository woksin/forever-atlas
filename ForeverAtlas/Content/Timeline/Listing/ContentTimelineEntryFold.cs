using ForeverAtlas.Content.Timeline.Cancellation;
using ForeverAtlas.Content.Timeline.Rescheduling;

namespace ForeverAtlas.Content.Timeline.Listing;

internal static class ContentTimelineEntryFold
{
    internal static ContentTimelineEntry Propose(ContentFactProposed proposed, ContentTimelineEntry? current, EventContext context) =>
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

    internal static ContentTimelineEntry? Verify(ContentFactVerified verified, ContentTimelineEntry? current, EventContext context) =>
        current is not { Status: ContentFactStatus.Tentative } ? current : current with
        {
            Status = ContentFactStatus.Confirmed,
            EffectiveAt = verified.EffectiveAt,
            VerifiedAt = verified.VerifiedAt,
            Audit = [.. current.Audit, new(FactAuditAction.Verified, verified.Verifier, context.Occurred, null)]
        };

    internal static ContentTimelineEntry? Reject(ContentFactRejected rejected, ContentTimelineEntry? current, EventContext context) =>
        current is not { Status: ContentFactStatus.Tentative } ? current : current with
        {
            Status = ContentFactStatus.Rejected,
            RejectionReason = rejected.Reason,
            Audit = [.. current.Audit, new(FactAuditAction.Rejected, rejected.Reviewer, context.Occurred, rejected.Reason.ToString())]
        };

    internal static ContentTimelineEntry? Reschedule(ContentReleaseRescheduled rescheduled, ContentTimelineEntry? current, EventContext context) =>
        current is null || !current.Status.DrivesPlans() ? current : current with
        {
            Status = ContentFactStatus.Rescheduled,
            PreviousEffectiveAt = rescheduled.PreviousEffectiveAt,
            EffectiveAt = rescheduled.NewEffectiveAt,
            RegionalRule = rescheduled.RegionalRule,
            Audit = [.. current.Audit, new(FactAuditAction.Rescheduled, rescheduled.Reviewer, context.Occurred, rescheduled.Reason ?? rescheduled.RegionalRule)]
        };

    internal static ContentTimelineEntry? Cancel(ContentReleaseCancelled cancelled, ContentTimelineEntry? current, EventContext context) =>
        current is null || !current.Status.DrivesPlans() ? current : current with
        {
            Status = ContentFactStatus.Cancelled,
            Audit = [.. current.Audit, new(FactAuditAction.Cancelled, cancelled.Reviewer, context.Occurred, cancelled.Reason)]
        };
}
