using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Market.Watchlist.History.for_WantedItemHistory;

public class when_folding_what_the_legacy_journal_folded
{
    const int Cloth = 2589;
    const int Herb = 13463;
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId main = CharacterId.New();
    static readonly CharacterId alt = CharacterId.New();
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(1);

    RecentChanges? _legacy;
    WantedItemHistory? _history;
    ulong _sequence = 2;

    EventContext Next(Guid? group = null) =>
        EventContext.EmptyWithEventSourceId(workspace) with
        {
            Occurred = DateTimeOffset.UnixEpoch.AddMinutes(++_sequence),
            SequenceNumber = _sequence,
            Tags = group is { } id ? [BulkEditRecorded.TagFor(id)] : []
        };

    long Set(CharacterId owner, int item, long? target = null, string? note = null, Guid? group = null)
    {
        var set = new WantedItemSet(owner, item, target, note);
        var context = Next(group);
        _legacy = RecentChanges.Reduce(set, _legacy, context);
        _history = WantedItemHistory.Reduce(set, _history, context);
        return (long)_sequence;
    }

    long Remove(CharacterId owner, int item, Guid? group = null)
    {
        var removed = new WantedItemRemoved(owner, item);
        var context = Next(group);
        _legacy = RecentChanges.Reduce(removed, _legacy, context);
        _history = WantedItemHistory.Reduce(removed, _history, context);
        return (long)_sequence;
    }

    void Marker(long changeId)
    {
        var undone = new ChangeUndone(changeId);
        var context = Next();
        _legacy = RecentChanges.Reduce(undone, _legacy, context);
        _history = WantedItemHistory.Reduce(undone, _history, context);
    }

    void ShouldListWhatTheLegacyJournalListed()
    {
        var legacy = _legacy!.Entries.Select(entry => (entry.Id, entry.At, entry.Kind, entry.OwnerId, entry.ItemId, entry.Undone, entry.UndoOf,
            Availability: _legacy.AvailabilityOf(entry, now), entry.CorrelationId, entry.BulkGroupId, Touches: string.Join('|', entry.Touches))).ToArray();
        var listed = _history!.ToChanges().Select(change => (change.Id, change.At, Kind: change.LegacyKind!.Value, change.OwnerId, ItemId: change.ItemId?.Value,
            change.Undone, change.UndoOf, Availability: change.AvailabilityAt(now), change.CorrelationId, change.BulkGroupId,
            Touches: string.Join('|', change.Touches ?? []))).ToArray();

        listed.SequenceEqual(legacy).ShouldBeTrue();
        _history.ToChanges().All(change => change.StreamId.Value == workspace.Value && change.Workspace == workspace &&
            change.Refusals == RecentChangeRefusals.GoalsAndWantedItems).ShouldBeTrue();
        _history.Wanted.SequenceEqual(_legacy.Wanted).ShouldBeTrue();
    }

    [Fact]
    public void should_list_adds_changes_and_removals_with_the_superseded_ones()
    {
        Set(main, Cloth);
        Set(main, Cloth, 500, "for bandages");
        Set(alt, Cloth);
        Remove(main, Cloth);
        Set(main, Herb);

        ShouldListWhatTheLegacyJournalListed();
        _history!.ToChanges().Select(change => (change.LegacyKind, Availability: change.AvailabilityAt(now))).ShouldEqual(
        [
            (RecentChangeKind.WantedItemAdded, UndoAvailability.Superseded),
            (RecentChangeKind.WantedItemChanged, UndoAvailability.Superseded),
            (RecentChangeKind.WantedItemAdded, UndoAvailability.Available),
            (RecentChangeKind.WantedItemRemoved, UndoAvailability.Available),
            (RecentChangeKind.WantedItemAdded, UndoAvailability.Available)
        ]);
    }

    [Fact]
    public void should_leave_no_entry_when_removing_an_item_nobody_wants()
    {
        Set(main, Cloth);
        Remove(alt, Cloth);

        ShouldListWhatTheLegacyJournalListed();
        _history!.Entries.Length.ShouldEqual(1);
    }

    [Fact]
    public void should_mark_the_undone_change_and_the_compensation_before_the_marker()
    {
        Set(main, Cloth, 500);
        var removed = Remove(main, Cloth);
        Set(main, Cloth, 500);
        Marker(removed);

        ShouldListWhatTheLegacyJournalListed();
        _history!.Entries[1].Undone.ShouldBeTrue();
        _history.Entries[2].UndoOf.ShouldEqual(removed);
    }

    // The marker of another slice's undo names a change this history does not hold, and its compensation is not adjacent here.
    [Fact]
    public void should_not_tag_an_entry_for_a_marker_of_another_slices_undo()
    {
        Set(main, Cloth);
        var before = _history!.Entries.Single();
        _sequence += 3;

        var after = WantedItemHistory.Reduce(new ChangeUndone(1), _history, Next());

        after!.Entries.Single().ShouldEqual(before);
    }

    [Fact]
    public void should_carry_the_bulk_group_of_a_bulk_edit()
    {
        var group = Guid.NewGuid();
        Set(main, Cloth, 500, "for bandages");
        Remove(main, Cloth, group);
        Set(alt, Cloth, 500, "for bandages", group);

        ShouldListWhatTheLegacyJournalListed();
        _history!.Entries.Skip(1).All(entry => entry.BulkGroupId == group).ShouldBeTrue();
    }

    [Fact]
    public void should_keep_the_newest_entries_the_legacy_journal_keeps()
    {
        for (var item = 1; item <= WantedItemHistory.MaximumEntries + 5; item++) Set(main, item);

        ShouldListWhatTheLegacyJournalListed();
        _history!.Entries.Length.ShouldEqual(RecentChanges.MaximumEntries);
    }

    // An undo group is decided newest first: once the later change is undone, the earlier one is no longer superseded.
    [Fact]
    public void should_free_an_earlier_group_member_once_the_later_one_is_undone()
    {
        var first = Set(main, Cloth, 100);
        var second = Set(main, Cloth, 200);
        var simulated = long.MaxValue / 2;

        var after = _history!.After(new WantedItemSet(main, Cloth, 100, null), simulated, now).Undo(second, simulated + 1);

        _history.AvailabilityOf(_history.Find(first)!, now).ShouldEqual(UndoAvailability.Superseded);
        after.AvailabilityOf(after.Find(first)!, now).ShouldEqual(UndoAvailability.Available);
        after.Find(simulated)!.UndoOf.ShouldEqual(second);
    }
}
