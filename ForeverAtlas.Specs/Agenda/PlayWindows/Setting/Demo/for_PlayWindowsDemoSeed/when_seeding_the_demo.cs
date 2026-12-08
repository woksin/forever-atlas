using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlayWindows.Setting.Demo;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Agenda.PlayWindows.Setting.Demo.for_PlayWindowsDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new PlayWindowsDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_todays_position() => new PlayWindowsDemoSeed().Position.ShouldEqual(1010);

    [Fact] public void should_set_the_three_weekly_windows() =>
        string.Join(";", ((PlayWindowsSet)_events.Single().Event).Windows.Select(window => $"{window.Weekday}/{window.StartMinute}/{window.Minutes}"))
            .ShouldEqual("2/1080/120;4/1080/120;6/840/240");

    [Fact] public void should_target_the_workspace() =>
        _events.Single().EventSourceId.ToString().ShouldEqual(context.Workspace.ToString());
}
