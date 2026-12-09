using Cratis.Chronicle.Events;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.History;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Removing;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Market.Selling.History.for_SellSettingsHistory;

public class when_folding_what_the_legacy_journal_folded
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(1);
    static readonly PostingRuleScope item = new(2589, null, null);
    static readonly PostingRuleScope category = new(null, 7, null);

    StreamChanges? _legacy;
    SellSettingsHistory? _history;
    ulong _sequence = 2;

    static PostingRule Rule(PostingRuleScope scope, int stack) => new(scope, "copper", 1, "fixed", 100, 0, 500, 900, 24, stack, 5, 0);

    EventContext Next() => EventContext.EmptyWithEventSourceId(SellPreferencesId.For(workspace)) with
    {
        Occurred = DateTimeOffset.UnixEpoch.AddMinutes(++_sequence),
        SequenceNumber = _sequence
    };

    long Keep(int itemId, bool keep)
    {
        var changed = new SellKeepItemChanged(itemId, keep);
        var context = Next();
        _legacy = StreamChanges.Reduce(changed, _legacy, context);
        _history = SellSettingsHistory.Reduce(changed, _history, context);
        return (long)_sequence;
    }

    long Assume(AuctionFeeAssumptions? assumptions)
    {
        var context = Next();
        if (assumptions is null)
        {
            _legacy = StreamChanges.Reduce(new AuctionFeeAssumptionsCleared(), _legacy, context);
            _history = SellSettingsHistory.Reduce(new AuctionFeeAssumptionsCleared(), _history, context);
        }
        else
        {
            _legacy = StreamChanges.Reduce(new AuctionFeeAssumptionsSet(assumptions), _legacy, context);
            _history = SellSettingsHistory.Reduce(new AuctionFeeAssumptionsSet(assumptions), _history, context);
        }

        return (long)_sequence;
    }

    long SetRule(PostingRule rule)
    {
        var set = new AuctionPostingRuleSet(rule);
        var context = Next();
        _legacy = StreamChanges.Reduce(set, _legacy, context);
        _history = SellSettingsHistory.Reduce(set, _history, context);
        return (long)_sequence;
    }

    long RemoveRule(PostingRuleScope scope)
    {
        var removed = new AuctionPostingRuleRemoved(scope);
        var context = Next();
        _legacy = StreamChanges.Reduce(removed, _legacy, context);
        _history = SellSettingsHistory.Reduce(removed, _history, context);
        return (long)_sequence;
    }

    void Marker(long changeId)
    {
        var undone = new StreamChangeUndone(changeId);
        _legacy = StreamChanges.Reduce(undone, _legacy);
        _history = SellSettingsHistory.Reduce(undone, _history, Next());
    }

    void ShouldListWhatTheLegacyJournalListed()
    {
        var legacy = _legacy!.Entries.Select(entry => (entry.Id, entry.At, entry.Kind, entry.Label, entry.ItemId, entry.Undone, entry.UndoOf,
            Availability: _legacy.AvailabilityOf(entry, now), entry.CorrelationId, entry.BulkGroupId)).ToArray();
        var listed = _history!.ToChanges(workspace).Select(change => (change.Id, change.At, Kind: change.LegacyKind!.Value, change.Label, ItemId: change.ItemId?.Value,
            change.Undone, change.UndoOf, Availability: change.AvailabilityAt(now), change.CorrelationId, change.BulkGroupId)).ToArray();

        listed.SequenceEqual(legacy).ShouldBeTrue();
        _history.ToChanges(workspace).All(change => change.StreamId.Value == _legacy.Id.Value && change.Workspace == workspace && change.OwnerId is null).ShouldBeTrue();
        _history.KeepItemIds.SequenceEqual(_legacy.State.KeepItemIds ?? []).ShouldBeTrue();
        _history.AuctionAssumptions.ShouldEqual(_legacy.State.AuctionAssumptions);
        _history.PostingRules.SequenceEqual(_legacy.State.PostingRules ?? []).ShouldBeTrue();
    }

    [Fact]
    public void should_list_no_change_for_a_setting_that_already_stands()
    {
        Keep(2589, true);
        Keep(2589, true);
        Keep(13, false);
        Assume(null);
        Assume(new(500, AuctionFeeAssumptions.VendorValue, 15, 0));
        Assume(new(500, AuctionFeeAssumptions.VendorValue, 15, 0));
        SetRule(Rule(item, 20));
        SetRule(Rule(item, 20));
        RemoveRule(category);

        _history!.Entries.Length.ShouldEqual(3);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_supersede_only_the_earlier_changes_to_the_same_setting()
    {
        var kept = Keep(2589, true);
        var other = Keep(13, true);
        var first = SetRule(Rule(item, 20));
        SetRule(Rule(category, 5));
        Keep(2589, false);
        SetRule(Rule(item, 10));

        _history!.AvailabilityOf(_history.Find(kept)!, now).ShouldEqual(UndoAvailability.Superseded);
        _history.AvailabilityOf(_history.Find(first)!, now).ShouldEqual(UndoAvailability.Superseded);
        _history.AvailabilityOf(_history.Find(other)!, now).ShouldEqual(UndoAvailability.Available);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_keep_the_newest_entries_the_legacy_journal_kept()
    {
        for (var index = 0; index < StreamChanges.MaximumEntries + 3; index++) Keep(100 + index, true);

        _history!.Entries.Length.ShouldEqual(StreamChanges.MaximumEntries);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_mark_the_undone_change_and_the_compensation_just_before_the_marker()
    {
        Assume(new(500, AuctionFeeAssumptions.VendorValue, 15, 0));
        var changed = Assume(new(250, AuctionFeeAssumptions.VendorValue, 15, 0));
        Keep(2589, true);
        var compensation = Assume(new(500, AuctionFeeAssumptions.VendorValue, 15, 0));
        Marker(changed);

        // A marker for a change of another slice names nothing here and has no entry of this model just before it.
        Marker(1);

        _history!.Find(changed)!.Undone.ShouldBeTrue();
        _history.Find(compensation)!.UndoOf.ShouldEqual(changed);
        _history.Entries.Count(entry => entry.Undone || entry.UndoOf is not null).ShouldEqual(2);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_go_with_the_workspace_when_it_is_deleted()
    {
        Keep(2589, true);

        SellSettingsHistory.Reduce(new WorkspaceItemRemoved(), _history).ShouldBeNull();
    }
}
