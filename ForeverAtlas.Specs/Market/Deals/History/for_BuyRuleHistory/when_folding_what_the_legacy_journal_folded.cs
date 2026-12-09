using Cratis.Chronicle.Events;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.History;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Market.Deals.History.for_BuyRuleHistory;

public class when_folding_what_the_legacy_journal_folded
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(1);
    static readonly PostingRuleScope item = new(2589, null, null);
    static readonly PostingRuleScope category = new(null, 7, null);

    StreamChanges? _legacy;
    BuyRuleHistory? _history;
    ulong _sequence = 2;

    static BuyRule Rule(PostingRuleScope scope, int quantity) => new(scope, "fixed", 100, null, quantity, null);

    EventContext Next() => EventContext.EmptyWithEventSourceId(DealPreferencesId.For(workspace)) with
    {
        Occurred = DateTimeOffset.UnixEpoch.AddMinutes(++_sequence),
        SequenceNumber = _sequence
    };

    long Set(BuyRule rule)
    {
        var set = new AuctionBuyRuleSet(rule);
        var context = Next();
        _legacy = StreamChanges.Reduce(set, _legacy, context);
        _history = BuyRuleHistory.Reduce(set, _history, context);
        return (long)_sequence;
    }

    long Remove(PostingRuleScope scope)
    {
        var removed = new AuctionBuyRuleRemoved(scope);
        var context = Next();
        _legacy = StreamChanges.Reduce(removed, _legacy, context);
        _history = BuyRuleHistory.Reduce(removed, _history, context);
        return (long)_sequence;
    }

    void Marker(long changeId)
    {
        var undone = new StreamChangeUndone(changeId);
        _legacy = StreamChanges.Reduce(undone, _legacy);
        _history = BuyRuleHistory.Reduce(undone, _history, Next());
    }

    void ShouldListWhatTheLegacyJournalListed()
    {
        var legacy = _legacy!.Entries.Select(entry => (entry.Id, entry.At, entry.Kind, entry.Label, entry.ItemId, entry.Undone, entry.UndoOf,
            Availability: _legacy.AvailabilityOf(entry, now), entry.CorrelationId, entry.BulkGroupId)).ToArray();
        var listed = _history!.ToChanges(workspace).Select(change => (change.Id, change.At, Kind: change.LegacyKind!.Value, change.Label, ItemId: change.ItemId?.Value,
            change.Undone, change.UndoOf, Availability: change.AvailabilityAt(now), change.CorrelationId, change.BulkGroupId)).ToArray();

        listed.SequenceEqual(legacy).ShouldBeTrue();
        _history.ToChanges(workspace).All(change => change.StreamId.Value == _legacy.Id.Value && change.Workspace == workspace && change.OwnerId is null).ShouldBeTrue();
        _history.Rules.SequenceEqual(_legacy.State.BuyRules ?? []).ShouldBeTrue();
    }

    [Fact]
    public void should_list_no_change_for_a_rule_that_already_stands()
    {
        Set(Rule(item, 1));
        Set(Rule(item, 1));
        Remove(category);

        _history!.Entries.Length.ShouldEqual(1);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_supersede_only_the_earlier_changes_to_the_rule_of_the_same_scope()
    {
        var first = Set(Rule(item, 1));
        var other = Set(Rule(category, 1));
        Set(Rule(item, 2));

        _history!.AvailabilityOf(_history.Find(first)!, now).ShouldEqual(UndoAvailability.Superseded);
        _history.AvailabilityOf(_history.Find(other)!, now).ShouldEqual(UndoAvailability.Available);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_keep_the_newest_entries_the_legacy_journal_kept()
    {
        for (var index = 0; index < StreamChanges.MaximumEntries + 3; index++) Set(Rule(new(100 + index, null, null), 1));

        _history!.Entries.Length.ShouldEqual(StreamChanges.MaximumEntries);
        ShouldListWhatTheLegacyJournalListed();
    }

    [Fact]
    public void should_mark_the_undone_change_and_the_compensation_just_before_the_marker()
    {
        Set(Rule(item, 1));
        var changed = Set(Rule(item, 2));
        Set(Rule(category, 1));
        var compensation = Set(Rule(item, 1));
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
        Set(Rule(item, 1));

        BuyRuleHistory.Reduce(new WorkspaceItemRemoved(), _history).ShouldBeNull();
    }
}
