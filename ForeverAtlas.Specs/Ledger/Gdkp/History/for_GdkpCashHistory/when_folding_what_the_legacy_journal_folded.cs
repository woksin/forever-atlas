using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Ledger.Gdkp.History;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Ledger.Gdkp.History.for_GdkpCashHistory;

public class when_folding_what_the_legacy_journal_folded
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly Guid stream = Guid.NewGuid();
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(1);

    StreamChanges? _legacy;
    GdkpCashHistory? _history;
    ulong _sequence = 2;

    EventContext Next() => EventContext.EmptyWithEventSourceId(new EventSourceId(stream.ToString())) with
    {
        Occurred = DateTimeOffset.UnixEpoch.AddMinutes(++_sequence),
        SequenceNumber = _sequence
    };

    long Record(string raid = "Molten Core")
    {
        var recorded = new GdkpCashRecorded(workspace, character, new(raid), new("2031-06-01"), CashDirection.Income, new Copper(500));
        var context = Next();
        _legacy = StreamChanges.Reduce(recorded, _legacy, context);
        _history = GdkpCashHistory.Reduce(recorded, _history, context);
        return (long)_sequence;
    }

    long Revise(string raid, CharacterId? owner = null, long amount = 500)
    {
        var revised = new GdkpCashRevised(owner, new(raid), new("2031-06-01"), CashDirection.Income, new Copper(amount));
        var context = Next();
        _legacy = StreamChanges.Reduce(revised, _legacy, context);
        _history = GdkpCashHistory.Reduce(revised, _history, context);
        return (long)_sequence;
    }

    long Void()
    {
        var voided = new LedgerEntryVoided();
        var context = Next();
        _legacy = StreamChanges.Reduce(voided, _legacy, context);
        _history = GdkpCashHistory.Reduce(voided, _history, context);
        return (long)_sequence;
    }

    long Unvoid()
    {
        var unvoided = new GdkpCashUnvoided();
        var context = Next();
        _legacy = StreamChanges.Reduce(unvoided, _legacy, context);
        _history = GdkpCashHistory.Reduce(unvoided, _history, context);
        return (long)_sequence;
    }

    void Marker(long changeId)
    {
        var undone = new StreamChangeUndone(changeId);
        _legacy = StreamChanges.Reduce(undone, _legacy);
        _history = GdkpCashHistory.Reduce(undone, _history, Next());
    }

    void ShouldListWhatTheLegacyJournalListed()
    {
        var legacy = _legacy!.Entries.Select(entry => (entry.Id, entry.At, entry.Kind, entry.OwnerId, entry.Label, entry.ItemId, entry.Undone, entry.UndoOf,
            Availability: _legacy.AvailabilityOf(entry, now), entry.CorrelationId, entry.BulkGroupId)).ToArray();
        var listed = _history!.ToChanges().Select(change => (change.Id, change.At, Kind: change.LegacyKind!.Value, change.OwnerId, change.Label,
            ItemId: change.ItemId?.Value, change.Undone, change.UndoOf, Availability: change.AvailabilityAt(now), change.CorrelationId, change.BulkGroupId)).ToArray();

        listed.SequenceEqual(legacy).ShouldBeTrue();
        _history.ToChanges().All(change => change.StreamId.Value == _legacy.Id.Value && change.Workspace == workspace &&
            change.Refusals == RecentChangeRefusals.Coded && change.Touches!.SequenceEqual(_legacy.Entries[0].Touches)).ShouldBeTrue();
        _history.Entry.ShouldEqual(_legacy.State.Gdkp);
    }

    [Fact]
    public void should_list_each_kind_of_change_with_the_raid_and_owner_it_left()
    {
        Record();
        Revise("Blackwing Lair");
        Void();
        Unvoid();

        _history!.Entries.Select(entry => entry.Kind).SequenceEqual(
        [
            RecentChangeKind.GdkpCashRecorded, RecentChangeKind.GdkpCashRevised, RecentChangeKind.GdkpCashVoided, RecentChangeKind.GdkpCashUnvoided
        ]).ShouldBeTrue();
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_list_no_change_for_an_event_that_leaves_the_entry_as_it_was()
    {
        Record();
        Revise("Molten Core", character);
        Unvoid();
        Void();
        Void();
        Revise("Blackwing Lair");

        _history!.Entries.Length.ShouldEqual(2);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_hold_nothing_for_a_void_on_a_stream_without_a_gdkp_entry()
    {
        Void();

        _history.ShouldBeNull();
        _legacy.ShouldBeNull();
    }

    [Fact]
    public void should_keep_the_newest_entries_the_legacy_journal_kept()
    {
        Record();
        for (var index = 0; index < StreamChanges.MaximumEntries + 3; index++) Revise($"Raid {index}", character);

        _history!.Entries.Length.ShouldEqual(StreamChanges.MaximumEntries);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_mark_the_undone_change_and_the_compensation_just_before_the_marker()
    {
        Record();
        var revised = Revise("Blackwing Lair", character);
        var compensation = Revise("Molten Core", character);
        Marker(revised);

        // A marker for a change of another slice names nothing here and has no entry of this model just before it.
        Marker(1);

        _history!.Find(revised)!.Undone.ShouldBeTrue();
        _history.Find(compensation)!.UndoOf.ShouldEqual(revised);
        _history.Entries.Count(entry => entry.Undone || entry.UndoOf is not null).ShouldEqual(2);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_offer_only_the_newest_open_change_for_undo()
    {
        var recorded = Record();
        var revised = Revise("Blackwing Lair", character);

        _history!.AvailabilityOf(_history.Find(recorded)!, now).ShouldEqual(UndoAvailability.Superseded);
        _history.AvailabilityOf(_history.Find(revised)!, now).ShouldEqual(UndoAvailability.Available);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_report_the_target_gone_when_the_entry_is_not_as_the_change_left_it()
    {
        var recorded = Record();
        var moved = _history! with { Entry = _history.Entry with { Amount = new Copper(1) } };

        moved.AvailabilityOf(moved.Find(recorded)!, now).ShouldEqual(UndoAvailability.TargetGone);
    }

    [Fact]
    public void should_go_with_the_workspace_when_it_is_deleted()
    {
        Record();

        GdkpCashHistory.Reduce(new WorkspaceItemRemoved(), _history).ShouldBeNull();
    }
}
