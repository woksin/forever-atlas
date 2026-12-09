using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Defining.Demo.for_MailRoutingRuleDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new MailRoutingRuleDemoSeed().Seed(context)];

    [Fact] public void should_open_the_inventory_block_of_the_demo_batch() =>
        new MailRoutingRuleDemoSeed().Position.ShouldEqual(100);

    [Fact] public void should_define_one_rule_on_a_derived_id() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .ShouldEqual(new[] { new MailRoutingRuleId(context.IdFor("mail-routing-rule", "sample-cloth")).ToString() });

    [Fact] public void should_route_sample_cloth_to_the_tailor() =>
        $"{Rule.Name}|{Rule.Match}|{string.Join(",", Rule.ItemIds)}|{Rule.PlanId is null}|{Rule.DestinationId}|{Rule.KeepOnSource}|{Rule.Priority}"
            .ShouldEqual($"Sample cloth to the tailor|{MailRoutingMatch.ItemList}|4306,4338|True|{context.Character(DemoAccountFixture.Aster)}|0|0");

    [Fact] public void should_define_the_rule_in_the_demo_workspace() =>
        Rule.WorkspaceId.ShouldEqual(workspace);

    MailRoutingRuleDefined Rule => (MailRoutingRuleDefined)_events.Single().Event;
}
