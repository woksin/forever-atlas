using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Agenda.Timers.Setting.Demo;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Agenda.Timers.Setting.Demo.for_TimerDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new TimerDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_todays_position() => new TimerDemoSeed().Position.ShouldEqual(210);

    [Fact] public void should_set_the_manual_supply_cache_timer_for_the_tailor_five_minutes_ago() =>
        _events.Select(entry => (CharacterTimerSet)entry.Event).ShouldEqual(new[]
        {
            new CharacterTimerSet(context.Workspace, context.Character(DemoAccountFixture.Aster), TimerKind.Other, "Sample supply cache", null,
                anchor.AddMinutes(-5), TimerSource.Manual)
        });

    [Fact] public void should_target_the_timer_of_that_character_and_name() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(new[]
        {
            TimerId.For(context.Workspace, context.Character(DemoAccountFixture.Aster), TimerKind.Other, "Sample supply cache").ToString()
        });
}
