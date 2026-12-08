using ForeverAtlas.Agenda.Reminders.Creating.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Agenda.Reminders.Creating.Demo.for_ReminderDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ReminderDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_carry_the_other_workspaces_id_in_its_events() =>
        _events.Select(entry => entry.Event.ToString()!).Any(text => text.Contains(otherWorkspace.ToString())).ShouldBeFalse();
}
