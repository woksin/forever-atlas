using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Sources.History;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Characters.Roster.Sources.History.for_SectionSourcePinHistory;

public class when_replaying_source_pin_changes
{
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // 3 pins gold to the addon, 4 pins bags to bagsync, 6 clears the gold pin, 8 pins gold again as the undo of 6, 9 is the marker.
    static SectionSourcePinHistory Replayed()
    {
        var history = SectionSourcePinHistory.Reduce(new SectionSourcePreferenceSet(SourcedSection.Gold, "addon"), null, At(3));
        history = SectionSourcePinHistory.Reduce(new SectionSourcePreferenceSet(SourcedSection.Bags, "bagsync"), history, At(4));
        history = SectionSourcePinHistory.Reduce(new SectionSourcePreferenceSet(SourcedSection.Gold, null), history, At(6));
        history = SectionSourcePinHistory.Reduce(new SectionSourcePreferenceSet(SourcedSection.Gold, "addon"), history, At(8));
        return SectionSourcePinHistory.Reduce(new StreamChangeUndone(6), history, At(9))!;
    }

    [Fact]
    public void should_keep_the_pins_as_the_changes_left_them()
    {
        var history = Replayed();

        history.Pinned(SourcedSection.Gold).ShouldEqual("addon");
        history.Pinned(SourcedSection.Bags).ShouldEqual("bagsync");
        history.Pinned(SourcedSection.Bank).ShouldBeNull();
    }

    [Fact]
    public void should_let_only_a_later_change_of_the_same_section_replace_a_change()
    {
        var history = Replayed();

        history.Entries.Select(entry => history.AvailabilityOf(entry, now)).SequenceEqual(
            [UndoAvailability.Available, UndoAvailability.Available, UndoAvailability.Undone, UndoAvailability.NotSupported]).ShouldBeTrue();
    }

    [Fact]
    public void should_name_the_section_in_the_key_and_the_source_in_the_label() =>
        Replayed().ToChanges().Select(change => (change.Change.Value, change.Label, change.LegacyKind)).SequenceEqual(
        [
            ("section-source-pin-set-gold", "addon", RecentChangeKind.SectionSourcePinned),
            ("section-source-pin-set-bags", "bagsync", RecentChangeKind.SectionSourcePinned),
            ("section-source-pin-cleared-gold", "addon", RecentChangeKind.SectionSourcePinCleared),
            ("section-source-pin-set-gold", "addon", (RecentChangeKind?)RecentChangeKind.SectionSourcePinned)
        ]).ShouldBeTrue();

    [Fact]
    public void should_take_the_prior_pin_a_live_event_names_over_the_one_it_followed()
    {
        var history = SectionSourcePinHistory.Reduce(
            new SectionSourcePreferenceSet(SourcedSection.Gold, null) { Before = new("legacy") }, null, At(3))!;

        history.Entries.Single().Before.ShouldEqual("legacy");
        history.Pinned(SourcedSection.Gold).ShouldBeNull();
    }

    [Fact]
    public void should_keep_no_history_for_an_event_that_changes_nothing() =>
        SectionSourcePinHistory.Reduce(new SectionSourcePreferenceSet(SourcedSection.Gold, null), null, At(3)).ShouldBeNull();
}
