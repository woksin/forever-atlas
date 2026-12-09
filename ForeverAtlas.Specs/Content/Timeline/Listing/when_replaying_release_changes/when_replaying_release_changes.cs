using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Timeline.Cancellation;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Content.Timeline.Rescheduling;

namespace ForeverAtlas.Specs.Content.Timeline.Listing.when_replaying_release_changes;

public class when_replaying_release_changes : Specification
{
    readonly ReadModelScenario<ContentTimelineEntry> _scenario = new();
    readonly FactId _fact = FactId.New();
    readonly DateTimeOffset _original = new(2026, 1, 2, 12, 0, 0, TimeSpan.Zero);
    readonly DateTimeOffset _moved = new(2026, 1, 9, 12, 0, 0, TimeSpan.Zero);
    ContentTimelineEntry _entry = null!;

    async Task Because()
    {
        await _scenario.ProcessAppendedEvents([
            Appended(new ContentFactProposed(AnnouncementId.New(), ContentFactKind.Release, "Launch", [], _original, FactProposer.Human, ConfidenceClass.Medium, false), 0),
            Appended(new ContentFactVerified("Aster", _original, _original), 1),
            Appended(new ContentReleaseRescheduled(_original, _moved, null, "Aster", "Delayed"), 2),
            Appended(new ContentReleaseCancelled("Briar", "Withdrawn"), 3),
            Appended(new ContentReleaseRescheduled(_moved, _moved.AddDays(1), null, "Aster", "Late change"), 4)
        ]);
        _entry = _scenario.InstanceForEventSourceId(_fact)!;
    }

    AppendedEvent Appended(object content, ulong sequence) => new(EventContext.EmptyWithEventSourceId(_fact) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(content.GetType()),
        SequenceNumber = sequence,
        Occurred = _original.AddMinutes(sequence)
    }, content);

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_no_longer_drive_plans() => _entry.Status.DrivesPlans().ShouldBeFalse();

    [Fact]
    public void should_keep_both_effective_dates() => (_entry.PreviousEffectiveAt, _entry.EffectiveAt)
        .ShouldEqual(((DateTimeOffset?)_original, (DateTimeOffset?)_moved));

    [Fact]
    public void should_keep_the_release_change_audit_in_order() => _entry.Audit.Skip(2).ToArray().ShouldEqual(new[]
    {
        new FactAuditEntry(FactAuditAction.Rescheduled, "Aster", _original.AddMinutes(2), "Delayed"),
        new FactAuditEntry(FactAuditAction.Cancelled, "Briar", _original.AddMinutes(3), "Withdrawn")
    });
}
