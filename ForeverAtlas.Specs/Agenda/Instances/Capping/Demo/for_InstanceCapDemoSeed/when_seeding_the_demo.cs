using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Capping;
using ForeverAtlas.Agenda.Instances.Capping.Demo;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Agenda.Instances.Capping.Demo.for_InstanceCapDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new InstanceCapDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_todays_position() => new InstanceCapDemoSeed().Position.ShouldEqual(230);

    [Fact] public void should_cap_entries_at_three_per_hour() =>
        _events.Select(entry => (InstanceEntryCapSet)entry.Event).ShouldEqual(new[] { new InstanceEntryCapSet(context.Workspace, 3) });

    [Fact] public void should_target_the_workspace_tracker() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(new[] { InstanceTrackerId.For(context.Workspace).ToString() });
}
