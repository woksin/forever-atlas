using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Progression.Gear.GearSets.Importing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Gear.GearSets.Importing.Demo.for_GearSetsDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new GearSetsDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_specialization_seed() => new GearSetsDemoSeed().Position.ShouldEqual(160);

    [Fact] public void should_observe_the_tailors_sample_item_rack_set() =>
        Describe(_events.Single()).ShouldEqual(
            $"{context.Character(DemoAccountFixture.Aster)}|{workspace}|ItemRack|{anchor.AddHours(-2):o}|Sample expedition set:5={DemoAccountFixture.Vest},16={DemoAccountFixture.Wand},17=");

    static string Describe(EventForEventSourceId entry)
    {
        var fact = (GearSetsObserved)entry.Event;
        var sets = string.Join(';', fact.Sets.Select(set => $"{set.Name}:{string.Join(',', set.Slots.Select(slot => $"{slot.Slot}={slot.ItemId}"))}"));
        return $"{entry.EventSourceId}|{fact.WorkspaceId}|{fact.Source}|{fact.ObservedAt:o}|{sets}";
    }
}
