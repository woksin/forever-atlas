using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Specs.Content.Timeline.Listing.when_replaying_duplicate_announcements;

public class when_replaying_duplicate_announcements : Specification
{
    readonly ReadModelScenario<ContentAnnouncement> _scenario = new();
    readonly AnnouncementId _id = AnnouncementId.New();
    readonly DateTimeOffset _observedAt = new(2026, 1, 2, 12, 0, 0, TimeSpan.Zero);
    ContentAnnouncement _announcement = null!;

    async Task Because()
    {
        await _scenario.ProcessAppendedEvents([
            Appended(new("https://example.invalid/original", " Original key ", null, _observedAt,
                GameRegion.Unknown, GameRuleset.Unknown, null, false), 0),
            Appended(new("https://example.invalid/duplicate", "Replacement", _observedAt.AddDays(-2), _observedAt.AddDays(-1),
                new("EU"), new("PvP"), "later-hash", true), 1)
        ]);
        _announcement = _scenario.InstanceForEventSourceId(_id)!;
    }

    AppendedEvent Appended(ContentAnnouncementObserved observation, ulong sequence) => new(EventContext.EmptyWithEventSourceId(_id) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(typeof(ContentAnnouncementObserved)),
        SequenceNumber = sequence,
        Occurred = _observedAt.AddMinutes(sequence + 1)
    }, observation);

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_keep_the_first_observation_unchanged() => _announcement.ShouldEqual(new ContentAnnouncement(
        _id, "https://example.invalid/original", new(" Original key "), null, _observedAt, GameRegion.Unknown, GameRuleset.Unknown, null, false));
}
