using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Defining.Demo.for_MailRoutingRuleDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new MailRoutingRuleDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_an_id_derived_from_it_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString()).Append(new MailRoutingRuleId(otherContext.IdFor("mail-routing-rule", "sample-cloth")).ToString())).ShouldBeEmpty();

    [Fact] public void should_not_route_mail_to_a_character_of_the_other_workspace() =>
        otherContext.Characters.Values.Contains(((MailRoutingRuleDefined)_events.Single().Event).DestinationId).ShouldBeFalse();
}
