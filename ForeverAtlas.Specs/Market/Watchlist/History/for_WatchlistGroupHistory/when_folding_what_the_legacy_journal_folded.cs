using Cratis.Chronicle.Events;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Market.Watchlist.History.for_WatchlistGroupHistory;

public class when_folding_what_the_legacy_journal_folded
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(1);
    static readonly Guid first = Guid.NewGuid();
    static readonly Guid second = Guid.NewGuid();

    StreamChanges? _legacy;
    WatchlistGroupHistory? _history;
    ulong _sequence = 2;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(WatchlistGroupsId.For(workspace)) with { Occurred = DateTimeOffset.UnixEpoch.AddMinutes(sequence), SequenceNumber = sequence };

    long Change(Guid group, string? name)
    {
        var changed = new WatchlistGroupChanged(workspace, group, name);
        var context = At(++_sequence);
        _legacy = StreamChanges.Reduce(changed, _legacy, context);
        _history = WatchlistGroupHistory.Reduce(changed, _history, context);
        return (long)_sequence;
    }

    void Marker(long changeId)
    {
        var undone = new StreamChangeUndone(changeId);
        _legacy = StreamChanges.Reduce(undone, _legacy);
        _history = WatchlistGroupHistory.Reduce(undone, _history, At(++_sequence));
    }

    void ShouldListWhatTheLegacyJournalListed()
    {
        var legacy = _legacy!.Entries.Select(entry => (entry.Id, entry.At, entry.Kind, entry.Label, entry.ItemId, entry.Undone, entry.UndoOf,
            Availability: _legacy.AvailabilityOf(entry, now), entry.CorrelationId, entry.BulkGroupId)).ToArray();
        var listed = _history!.ToChanges().Select(change => (change.Id, change.At, Kind: change.LegacyKind!.Value, change.Label, ItemId: change.ItemId?.Value,
            change.Undone, change.UndoOf, Availability: change.AvailabilityAt(now), change.CorrelationId, change.BulkGroupId)).ToArray();

        listed.SequenceEqual(legacy).ShouldBeTrue();
        _history.ToChanges().All(change => change.StreamId.Value == _legacy.Id.Value && change.Workspace == workspace && change.OwnerId is null).ShouldBeTrue();
    }

    [Fact]
    public void should_list_no_change_for_a_name_the_group_already_has()
    {
        Change(first, "Herbs");
        Change(first, "Herbs");
        Change(second, null);

        _history!.Entries.Length.ShouldEqual(1);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_keep_the_newest_entries_the_legacy_journal_kept()
    {
        for (var index = 0; index < StreamChanges.MaximumEntries + 3; index++) Change(index % 2 == 0 ? first : second, $"Group {index}");

        _history!.Entries.Length.ShouldEqual(StreamChanges.MaximumEntries);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_mark_the_undone_change_and_the_compensation_just_before_the_marker()
    {
        Change(first, "Herbs");
        var renamed = Change(first, "Flowers");
        Change(second, "Ore");
        var compensation = Change(first, "Herbs");
        Marker(renamed);

        // A marker for a change of another slice names nothing here and has no entry of this model just before it.
        Marker(1);

        _history!.Find(renamed)!.Undone.ShouldBeTrue();
        _history.Find(compensation)!.UndoOf.ShouldEqual(renamed);
        _history.Entries.Count(entry => entry.Undone || entry.UndoOf is not null).ShouldEqual(2);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_go_with_the_workspace_when_it_is_deleted()
    {
        Change(first, "Herbs");

        WatchlistGroupHistory.Reduce(new WorkspaceItemRemoved(), _history).ShouldBeNull();
    }
}
