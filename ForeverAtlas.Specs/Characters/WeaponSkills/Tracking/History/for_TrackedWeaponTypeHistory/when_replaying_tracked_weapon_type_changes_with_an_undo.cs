using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Characters.WeaponSkills.Tracking.History;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Characters.WeaponSkills.Tracking.History.for_TrackedWeaponTypeHistory;

public class when_replaying_tracked_weapon_type_changes_with_an_undo
{
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // 2 clears nothing, 3 tracks Bows, 6 tracks Guns, 8 puts Bows back as the undo of 6, and 9 is the undo's marker.
    static TrackedWeaponTypeHistory Replayed()
    {
        var history = TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet(null), null, At(2));
        history = TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet("Bows"), history, At(3));
        history = TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet("Guns"), history, At(6));
        history = TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet("Bows"), history, At(8));
        return TrackedWeaponTypeHistory.Reduce(new StreamChangeUndone(6), history, At(9))!;
    }

    [Fact]
    public void should_keep_no_history_for_an_event_that_changes_nothing() =>
        TrackedWeaponTypeHistory.Reduce(new TrackedWeaponTypeSet(null), null, At(2)).ShouldBeNull();

    [Fact]
    public void should_keep_the_type_before_each_change() =>
        Replayed().Entries.Select(entry => (entry.Id, entry.Before)).SequenceEqual([(3L, null), (6L, "Bows"), (8L, "Guns")]).ShouldBeTrue();

    [Fact]
    public void should_mark_the_undone_change_and_its_compensation()
    {
        var history = Replayed();

        history.Entries.Select(entry => history.AvailabilityOf(entry, now)).SequenceEqual(
            [UndoAvailability.Available, UndoAvailability.Undone, UndoAvailability.NotSupported]).ShouldBeTrue();
        history.Entries[2].UndoOf.ShouldEqual(6L);
    }

    [Fact]
    public void should_contribute_the_rows_under_the_legacy_kind_they_replace() =>
        Replayed().ToChanges().All(change => change.LegacyKind == RecentChangeKind.TrackedWeaponTypeChanged && change.OwnerId == character &&
            change.Change.Value == "tracked-weapon-type-changed").ShouldBeTrue();
}
