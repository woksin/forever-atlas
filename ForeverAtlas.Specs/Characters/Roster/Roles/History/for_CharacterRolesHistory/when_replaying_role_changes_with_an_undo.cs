using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.Roster.Roles.History;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Characters.Roster.Roles.History.for_CharacterRolesHistory;

public class when_replaying_role_changes_with_an_undo
{
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // 3 sets Main, 4 repeats it, 6 sets Banker, 8 puts Main back as the undo of 6, and 9 is the undo's marker.
    static CharacterRolesHistory Replayed()
    {
        var history = CharacterRolesHistory.Reduce(new CharacterRolesSet([CharacterRole.Main]), null, At(3));
        history = CharacterRolesHistory.Reduce(new CharacterRolesSet([CharacterRole.Main]), history, At(4));
        history = CharacterRolesHistory.Reduce(new CharacterRolesSet([CharacterRole.Banker]), history, At(6));
        history = CharacterRolesHistory.Reduce(new CharacterRolesSet([CharacterRole.Main]), history, At(8));
        return CharacterRolesHistory.Reduce(new StreamChangeUndone(6), history, At(9))!;
    }

    [Fact]
    public void should_keep_one_entry_for_each_change_of_the_roles() =>
        Replayed().Entries.Select(entry => entry.Id).SequenceEqual([3L, 6L, 8L]).ShouldBeTrue();

    [Fact]
    public void should_keep_the_roles_before_each_change() =>
        Replayed().Entries.Select(entry => entry.Before.SingleOrDefault()).SequenceEqual([default, CharacterRole.Main, CharacterRole.Banker]).ShouldBeTrue();

    [Fact]
    public void should_mark_the_undone_change_and_its_compensation()
    {
        var entries = Replayed().Entries;

        entries[1].Undone.ShouldBeTrue();
        entries[2].UndoOf.ShouldEqual(6L);
    }

    [Fact]
    public void should_offer_undo_only_for_the_change_no_later_change_replaced()
    {
        var history = Replayed();

        history.Entries.Select(entry => history.AvailabilityOf(entry, now)).SequenceEqual(
            [UndoAvailability.Available, UndoAvailability.Undone, UndoAvailability.NotSupported]).ShouldBeTrue();
    }

    [Fact]
    public void should_contribute_the_rows_under_the_legacy_kind_they_replace() =>
        Replayed().ToChanges().All(change => change.LegacyKind == RecentChangeKind.CharacterRolesSet && change.OwnerId == character &&
            change.StreamId.Value == character.Value && change.Change.Value == "character-roles-set").ShouldBeTrue();
}
