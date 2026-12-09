using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Profile.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.Restock.Profile.Demo.for_RestockProfileDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new RestockProfileDemoSeed().Seed(context)];

    [Fact] public void should_follow_the_item_reserve() =>
        new RestockProfileDemoSeed().Position.ShouldEqual(120);

    [Fact] public void should_save_on_the_tailors_derived_profile_id() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .ShouldEqual(new[] { RestockProfileId.For(workspace, context.Character(DemoAccountFixture.Aster)).ToString() });

    [Fact] public void should_save_the_profile_for_the_tailor_in_the_demo_workspace() =>
        $"{Profile.WorkspaceId}|{Profile.CharacterId}".ShouldEqual($"{workspace}|{context.Character(DemoAccountFixture.Aster)}");

    [Fact] public void should_keep_the_four_targets_in_order() =>
        Profile.Items.Select(item => $"{item.ItemId}|{item.ItemName}|{item.TargetQuantity}|{item.Note}").ShouldEqual(new[]
        {
            "4306|Silk Cloth|60|Sample workshop supplies",
            "4339|Bolt of Mageweave|2|",
            "4291|Silken Thread|12|Sample vendor run",
            "9951005|Sample healing draught|10|"
        });

    RestockProfileSaved Profile => (RestockProfileSaved)_events.Single().Event;
}
