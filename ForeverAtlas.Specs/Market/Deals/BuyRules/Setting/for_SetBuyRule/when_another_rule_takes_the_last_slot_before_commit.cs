using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Market.Deals.BuyRules.Setting.for_SetBuyRule;

public class when_another_rule_takes_the_last_slot_before_commit : Specification
{
    readonly CommandScenario<SetBuyRule> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var preferences = DealPreferencesId.For(_workspace);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        _scenario.Given.ForEventSource(preferences).Events(
            Enumerable.Range(1, BuyRule.MaximumRules - 1).Select(item => new AuctionBuyRuleSet(RuleFor(item))).ToArray());
        _scenario.AppendConcurrently(preferences, new AuctionBuyRuleSet(RuleFor(BuyRule.MaximumRules)));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, RuleFor(BuyRule.MaximumRules + 1)));

    [Fact]
    public void should_conflict_at_the_capacity_boundary() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_a_rule() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();

    static BuyRule RuleFor(int item) => new(new(item, null, null), BuyRule.Fixed, 100, null, 1, null);
}
