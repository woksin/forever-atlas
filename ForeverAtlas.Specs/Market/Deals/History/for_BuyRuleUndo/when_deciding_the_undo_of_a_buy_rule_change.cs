using Cratis.Chronicle.Events;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.History;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Market.Deals.History.for_BuyRuleUndo;

public class when_deciding_the_undo_of_a_buy_rule_change
{
    static readonly DealPreferencesId stream = DealPreferencesId.For(WorkspaceId.New());
    static readonly PostingRuleScope item = new(2589, null, null);

    static BuyRule Rule(PostingRuleScope scope, int quantity) => new(scope, "fixed", 100, null, quantity, null);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(stream) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static BuyRuleHistory Folded(params BuyRule?[] rules)
    {
        BuyRuleHistory? history = null;
        var sequence = 2UL;
        foreach (var rule in rules)
        {
            history = rule is null
                ? BuyRuleHistory.Reduce(new AuctionBuyRuleRemoved(item), history, At(++sequence))
                : BuyRuleHistory.Reduce(new AuctionBuyRuleSet(rule), history, At(++sequence));
        }

        return history!;
    }

    [Fact]
    public void should_remove_a_rule_the_change_added()
    {
        var history = Folded(Rule(item, 1));

        var (compensation, problem) = BuyRuleUndo.Decide(history.Entries[^1], history);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new AuctionBuyRuleRemoved(item));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_set_the_earlier_rule_when_the_change_replaced_or_removed_it(bool replaced)
    {
        var history = Folded(Rule(item, 1), replaced ? Rule(item, 2) : null);

        var (compensation, problem) = BuyRuleUndo.Decide(history.Entries[^1], history);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new AuctionBuyRuleSet(Rule(item, 1)));
    }

    [Fact]
    public void should_refuse_restoring_a_removed_rule_when_the_workspace_is_at_its_limit()
    {
        var removed = Folded(Rule(item, 1), null);
        var full = removed with { Rules = [.. Enumerable.Range(1, BuyRule.MaximumRules).Select(id => Rule(new(100_000 + id, null, null), 1))] };

        var (compensation, problem) = BuyRuleUndo.Decide(full.Entries[^1], full);

        compensation.ShouldBeNull();
        problem.ShouldEqual(new UndoProblem("The workspace is at its buy-rule limit."));
    }

    [Fact]
    public void should_decide_a_later_member_of_a_group_against_what_the_earlier_undo_leaves()
    {
        var history = Folded(Rule(item, 1), Rule(item, 2));
        var newest = history.Entries[^1];
        var older = history.Entries[^2];
        var (compensation, _) = BuyRuleUndo.Decide(newest, history);

        var after = history.After(compensation!, 100, DateTimeOffset.UnixEpoch).Undo(newest.Id, 101);
        var (second, problem) = BuyRuleUndo.Decide(after.Find(older.Id)!, after);

        after.AvailabilityOf(after.Find(older.Id)!, DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.Available);
        problem.ShouldBeNull();
        second.ShouldEqual(new AuctionBuyRuleRemoved(item));
    }
}
