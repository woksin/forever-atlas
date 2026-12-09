using Cratis.Chronicle.Events;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Market.Watchlist.History.for_WatchlistItemHistory;

public class when_folding_what_the_legacy_journal_folded
{
    const int Item = 2589;
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly MarketKey market = new("fixture-market");
    static readonly WatchlistEntryId stream = new(Guid.NewGuid());
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(1);

    StreamChanges? _legacy;
    WatchlistItemHistory? _history;
    ulong _sequence = 2;

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(stream) with { Occurred = DateTimeOffset.UnixEpoch.AddMinutes(sequence), SequenceNumber = sequence };

    static WatchlistOrganization Tagged(params string[] tags) => new([], tags);

    long Organize(WatchlistOrganization? organization)
    {
        var organized = new WatchlistItemOrganized(workspace, market, Item, organization);
        var context = At(++_sequence);
        _legacy = StreamChanges.Reduce(organized, _legacy, context);
        _history = WatchlistItemHistory.Reduce(organized, _history, context);
        return (long)_sequence;
    }

    void Add()
    {
        var added = new ItemAddedToWatchlist(workspace, market, Item);
        var context = At(++_sequence);
        _legacy = StreamChanges.Reduce(added, _legacy, context);
        _history = WatchlistItemHistory.Reduce(added, _history, context);
    }

    void Remove()
    {
        var removed = new ItemRemovedFromWatchlist(workspace, market, Item);
        var context = At(++_sequence);
        _legacy = StreamChanges.Reduce(removed, _legacy, context);
        _history = WatchlistItemHistory.Reduce(removed, _history, context);
    }

    void Marker(long changeId)
    {
        var undone = new StreamChangeUndone(changeId);
        _legacy = StreamChanges.Reduce(undone, _legacy);
        _history = WatchlistItemHistory.Reduce(undone, _history, At(++_sequence));
    }

    void ShouldListWhatTheLegacyJournalListed()
    {
        var legacy = _legacy!.Entries.Select(entry => (entry.Id, entry.At, entry.Kind, entry.Label, entry.ItemId, entry.Undone, entry.UndoOf,
            Availability: _legacy.AvailabilityOf(entry, now), entry.CorrelationId, entry.BulkGroupId)).ToArray();
        var listed = _history!.ToChanges().Select(change => (change.Id, change.At, Kind: change.LegacyKind!.Value, change.Label, ItemId: change.ItemId?.Value,
            change.Undone, change.UndoOf, Availability: change.AvailabilityAt(now), change.CorrelationId, change.BulkGroupId)).ToArray();

        listed.SequenceEqual(legacy).ShouldBeTrue();
        _history.ToChanges().All(change => change.StreamId.Value == _legacy.Id.Value && change.Workspace == workspace && change.OwnerId is null).ShouldBeTrue();
        WatchlistItemHistory.Same(_history.Watched, _legacy.State.WatchedItem).ShouldBeTrue();
    }

    [Fact]
    public void should_list_only_the_changes_to_groups_and_tags()
    {
        Add();
        Organize(Tagged("raid"));
        Organize(Tagged("raid"));
        Organize(Tagged("raid", "flask"));

        _history!.Entries.Length.ShouldEqual(2);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_start_watching_an_item_that_is_organized_before_it_is_added()
    {
        Organize(Tagged("raid"));
        Add();
        Organize(null);

        _history!.Watched.ShouldBeNull();
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_supersede_the_changes_made_before_the_item_was_removed_and_added_again()
    {
        Add();
        var organized = Organize(Tagged("raid"));
        Remove();
        Add();

        _history!.AvailabilityOf(_history.Find(organized)!, now).ShouldEqual(UndoAvailability.Superseded);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_keep_the_newest_entries_the_legacy_journal_kept()
    {
        Add();
        for (var index = 0; index < StreamChanges.MaximumEntries + 3; index++) Organize(Tagged($"tag {index}"));

        _history!.Entries.Length.ShouldEqual(StreamChanges.MaximumEntries);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_mark_the_undone_change_and_the_compensation_just_before_the_marker()
    {
        Add();
        Organize(Tagged("raid"));
        var changed = Organize(Tagged("flask"));
        var compensation = Organize(Tagged("raid"));
        Marker(changed);

        // A marker for a change of another slice names nothing here and has no entry of this model just before it.
        Marker(1);

        _history!.Find(changed)!.Undone.ShouldBeTrue();
        _history.Find(compensation)!.UndoOf.ShouldEqual(changed);
        _history.Entries.Count(entry => entry.Undone || entry.UndoOf is not null).ShouldEqual(2);
        ShouldListWhatTheLegacyJournalListed();
    }
}
