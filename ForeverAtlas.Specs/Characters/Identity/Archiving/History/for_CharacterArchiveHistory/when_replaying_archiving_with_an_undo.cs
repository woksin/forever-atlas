using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Archiving.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Characters.Identity.Archiving.History.for_CharacterArchiveHistory;

public class when_replaying_archiving_with_an_undo
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // 3 archives, 4 restores by hand, 6 archives again, 8 restores as the undo of 6, 9 is the marker, and 11 archives once more.
    static CharacterArchiveHistory Replayed()
    {
        var history = CharacterArchiveHistory.Reduce(new CharacterArchived(workspace), null, At(3));
        history = CharacterArchiveHistory.Reduce(new CharacterRestored(workspace), history, At(4));
        history = CharacterArchiveHistory.Reduce(new CharacterArchived(workspace), history, At(6));
        history = CharacterArchiveHistory.Reduce(new CharacterRestored(workspace), history, At(8));
        history = CharacterArchiveHistory.Reduce(new StreamChangeUndone(6), history, At(9));
        return CharacterArchiveHistory.Reduce(new CharacterArchived(workspace), history, At(11))!;
    }

    [Fact]
    public void should_keep_no_history_for_restoring_a_character_that_was_not_archived() =>
        CharacterArchiveHistory.Reduce(new CharacterRestored(workspace), null, At(2)).ShouldBeNull();

    [Fact]
    public void should_offer_undo_only_for_the_archiving_nothing_later_replaced()
    {
        var history = Replayed();

        history.Entries.Select(entry => history.AvailabilityOf(entry, now)).SequenceEqual(
        [
            UndoAvailability.Superseded, UndoAvailability.NotSupported, UndoAvailability.Undone, UndoAvailability.NotSupported,
            UndoAvailability.Available
        ]).ShouldBeTrue();
    }

    [Fact]
    public void should_contribute_the_rows_under_the_legacy_kinds_they_replace() =>
        Replayed().ToChanges().Select(change => (change.Change.Value, change.LegacyKind, change.Workspace, change.UndoOf)).SequenceEqual(
        [
            ("character-archived", RecentChangeKind.CharacterArchived, workspace, null),
            ("character-restored", RecentChangeKind.CharacterRestored, workspace, null),
            ("character-archived", RecentChangeKind.CharacterArchived, workspace, null),
            ("character-restored", RecentChangeKind.CharacterRestored, workspace, 6L),
            ("character-archived", (RecentChangeKind?)RecentChangeKind.CharacterArchived, (WorkspaceId?)workspace, (long?)null)
        ]).ShouldBeTrue();
}
