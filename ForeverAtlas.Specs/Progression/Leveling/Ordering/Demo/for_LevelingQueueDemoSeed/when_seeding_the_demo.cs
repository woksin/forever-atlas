using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.Ordering.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Leveling.Ordering.Demo.for_LevelingQueueDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new LevelingQueueDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_roster_plan() => new LevelingQueueDemoSeed().Position.ShouldEqual(1000);

    [Fact] public void should_queue_the_courier_then_the_scribe_then_the_tailor() =>
        $"{_events.Single().EventSourceId}|{string.Join(',', ((LevelingQueueOrderSet)_events.Single().Event).CharacterIds)}"
            .ShouldEqual($"{workspace}|{context.Character(DemoAccountFixture.Ember)},{context.Character("demo-quill")},{context.Character(DemoAccountFixture.Aster)}");
}
