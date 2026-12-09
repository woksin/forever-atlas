using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.BuyRules.Setting.Demo;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Deals.BuyRules.Setting.Demo.for_DemoBuyRuleSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoBuyRuleSeed().Seed(context)];

    [Fact] public void should_sit_at_position_701() => new DemoBuyRuleSeed().Position.ShouldEqual(701);

    [Fact] public void should_set_the_silk_cloth_rule_on_the_workspace_preferences() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (DealPreferencesId.For(workspace).ToString(),
                new AuctionBuyRuleSet(new(new(SilkCloth, null, null), BuyRule.EarlierTypical, null, 6_000, 10, "craft")))
        });
}
