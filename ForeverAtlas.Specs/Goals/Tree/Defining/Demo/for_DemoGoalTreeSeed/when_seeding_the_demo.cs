using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Tree.Defining.Demo.for_DemoGoalTreeSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoGoalTreeSeed().Seed(context)];

    [Fact] public void should_sit_after_the_collection_goals() => new DemoGoalTreeSeed().Position.ShouldEqual(300);

    [Fact] public void should_define_the_expedition_then_its_four_children_on_the_workspace() =>
        _events.Select(entry => $"{entry.EventSourceId}|{Defined(entry).Name}").ShouldEqual(new[]
        {
            $"{workspace}|Sample archive expedition",
            $"{workspace}|Sample: reach level 35",
            $"{workspace}|Sample: review the field map",
            $"{workspace}|Sample: pack the field kit",
            $"{workspace}|Sample: deliver the field kit"
        });

    [Fact] public void should_identify_the_goals_by_their_stable_demo_keys() =>
        _events.Select(entry => Defined(entry).GoalId.Value).ShouldEqual(new[]
        {
            context.IdFor("goal", "expedition"), context.IdFor("goal", "level"), context.IdFor("goal", "field-map"),
            context.IdFor("goal", "pack-kit"), context.IdFor("goal", "deliver-kit")
        });

    [Fact] public void should_parent_the_children_under_the_expedition_and_block_the_delivery_on_the_pack() =>
        _events.Skip(1).Select(entry => $"{Defined(entry).ParentId?.Value}|{string.Join(",", Defined(entry).DependsOn.Select(id => id.Value))}")
            .ShouldEqual(new[]
            {
                $"{context.IdFor("goal", "expedition")}|", $"{context.IdFor("goal", "expedition")}|",
                $"{context.IdFor("goal", "expedition")}|", $"{context.IdFor("goal", "expedition")}|{context.IdFor("goal", "pack-kit")}"
            });

    static AccountGoalDefined Defined(EventForEventSourceId entry) => (AccountGoalDefined)entry.Event;
}
