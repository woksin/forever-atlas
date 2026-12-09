using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Logging;
using ForeverAtlas.Agenda.Instances.Logging.Demo;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Agenda.Instances.Logging.Demo.for_InstanceEntryDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new InstanceEntryDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_todays_position() => new InstanceEntryDemoSeed().Position.ShouldEqual(231);

    [Fact] public void should_log_three_entries_for_the_tailor_oldest_first() =>
        _events.Select(entry => (InstanceEntryLogged)entry.Event).ShouldEqual(new[] { 32, 19, 6 }.Select(minutes =>
            new InstanceEntryLogged(context.Workspace, context.Character(DemoAccountFixture.Aster), "Fixture Sunken Hall", anchor.AddMinutes(-minutes))));

    [Fact] public void should_target_the_workspace_tracker_each_time() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(
            Enumerable.Repeat(InstanceTrackerId.For(context.Workspace).ToString(), 3));
}
