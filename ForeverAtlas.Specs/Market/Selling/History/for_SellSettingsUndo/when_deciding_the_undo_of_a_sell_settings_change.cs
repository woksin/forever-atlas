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
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Market.Selling.History.for_SellSettingsUndo;

public class when_deciding_the_undo_of_a_sell_settings_change
{
    static readonly SellPreferencesId stream = SellPreferencesId.For(WorkspaceId.New());
    static readonly PostingRuleScope item = new(2589, null, null);
    static readonly AuctionFeeAssumptions earlier = new(500, AuctionFeeAssumptions.VendorValue, 15, 0);
    static readonly AuctionFeeAssumptions later = new(250, AuctionFeeAssumptions.VendorValue, 15, 0);

    static PostingRule Rule(PostingRuleScope scope, int stack) => new(scope, "copper", 1, "fixed", 100, 0, 500, 900, 24, stack, 5, 0);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(stream) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static SellSettingsHistory Folded(params object[] events)
    {
        SellSettingsHistory? history = null;
        var sequence = 2UL;
        foreach (var appended in events)
        {
            history = appended switch
            {
                SellKeepItemChanged changed => SellSettingsHistory.Reduce(changed, history, At(++sequence)),
                AuctionFeeAssumptionsSet set => SellSettingsHistory.Reduce(set, history, At(++sequence)),
                AuctionFeeAssumptionsCleared cleared => SellSettingsHistory.Reduce(cleared, history, At(++sequence)),
                AuctionPostingRuleSet set => SellSettingsHistory.Reduce(set, history, At(++sequence)),
                AuctionPostingRuleRemoved removed => SellSettingsHistory.Reduce(removed, history, At(++sequence)),
                _ => history
            };
        }

        return history!;
    }

    static object? Undone(SellSettingsHistory history)
    {
        var (compensation, problem) = SellSettingsUndo.Decide(history.Entries[^1], history);
        problem.ShouldBeNull();
        return compensation;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_put_the_keep_rule_back_as_it_was(bool added)
    {
        var history = added ? Folded(new SellKeepItemChanged(2589, true)) : Folded(new SellKeepItemChanged(2589, true), new SellKeepItemChanged(2589, false));

        Undone(history).ShouldEqual(new SellKeepItemChanged(2589, !added));
    }

    [Fact]
    public void should_set_the_earlier_assumptions_when_there_were_some() =>
        Undone(Folded(new AuctionFeeAssumptionsSet(earlier), new AuctionFeeAssumptionsSet(later))).ShouldEqual(new AuctionFeeAssumptionsSet(earlier));

    [Fact]
    public void should_clear_the_assumptions_when_there_were_none() =>
        Undone(Folded(new AuctionFeeAssumptionsSet(later))).ShouldEqual(new AuctionFeeAssumptionsCleared());

    [Fact]
    public void should_remove_a_posting_rule_the_change_added() =>
        Undone(Folded(new AuctionPostingRuleSet(Rule(item, 20)))).ShouldEqual(new AuctionPostingRuleRemoved(item));

    [Fact]
    public void should_set_the_earlier_posting_rule_when_the_change_replaced_or_removed_it()
    {
        Undone(Folded(new AuctionPostingRuleSet(Rule(item, 20)), new AuctionPostingRuleSet(Rule(item, 10)))).ShouldEqual(new AuctionPostingRuleSet(Rule(item, 20)));
        Undone(Folded(new AuctionPostingRuleSet(Rule(item, 20)), new AuctionPostingRuleRemoved(item))).ShouldEqual(new AuctionPostingRuleSet(Rule(item, 20)));
    }

    [Fact]
    public void should_refuse_restoring_a_removed_posting_rule_when_the_workspace_is_at_its_limit()
    {
        var removed = Folded(new AuctionPostingRuleSet(Rule(item, 20)), new AuctionPostingRuleRemoved(item));
        var full = removed with { PostingRules = [.. Enumerable.Range(1, PostingRule.MaximumRules).Select(id => Rule(new(100_000 + id, null, null), 1))] };

        var (compensation, problem) = SellSettingsUndo.Decide(full.Entries[^1], full);

        compensation.ShouldBeNull();
        problem.ShouldEqual(new UndoProblem("The workspace is at its posting-rule limit."));
    }

    [Fact]
    public void should_decide_a_later_member_of_a_group_against_what_the_earlier_undo_leaves()
    {
        var history = Folded(new AuctionFeeAssumptionsSet(earlier), new AuctionFeeAssumptionsSet(later));
        var newest = history.Entries[^1];
        var older = history.Entries[^2];

        var after = history.After(Undone(history)!, 100, DateTimeOffset.UnixEpoch).Undo(newest.Id, 101);
        var (second, problem) = SellSettingsUndo.Decide(after.Find(older.Id)!, after);

        after.AvailabilityOf(after.Find(older.Id)!, DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.Available);
        problem.ShouldBeNull();
        second.ShouldEqual(new AuctionFeeAssumptionsCleared());
    }
}
