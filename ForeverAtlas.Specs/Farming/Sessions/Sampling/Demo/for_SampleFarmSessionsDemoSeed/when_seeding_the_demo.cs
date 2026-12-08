using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Sampling;
using ForeverAtlas.Farming.Sessions.Sampling.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Farming.Sessions.Sampling.Demo.for_SampleFarmSessionsDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _expected = [];

    async Task Because()
    {
        _events = [.. await new SampleFarmSessionsDemoSeed().Seed(context)];
        _expected = [.. SampleFarmSessions.Build(workspace, context.Character(DemoAccountFixture.Ember), export.ExportedAt)];
    }

    [Fact] public void should_sit_after_the_drop_target() =>
        new SampleFarmSessionsDemoSeed().Position.ShouldEqual(540);

    [Fact] public void should_append_the_sample_sessions_for_the_courier_in_the_helpers_order() =>
        _events.Select(entry => $"{entry.EventSourceId}|{entry.Event.GetType().Name}")
            .ShouldEqual(_expected.Select(entry => $"{entry.EventSourceId}|{entry.Event.GetType().Name}"));

    [Fact] public void should_append_at_least_one_event() =>
        (_events.Length > 0).ShouldBeTrue();
}
