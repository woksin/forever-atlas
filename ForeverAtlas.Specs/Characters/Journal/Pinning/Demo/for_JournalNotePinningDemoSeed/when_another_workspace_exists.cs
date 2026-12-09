using ForeverAtlas.Characters.Journal.Pinning;
using ForeverAtlas.Characters.Journal.Pinning.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Characters.Journal.Pinning.Demo.for_JournalNotePinningDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _otherEvents = [];

    async Task Because()
    {
        _events = [.. await new JournalNotePinningDemoSeed().Seed(context)];
        _otherEvents = [.. await new JournalNotePinningDemoSeed().Seed(otherContext)];
    }

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_pin_the_other_workspaces_note() =>
        ((JournalNotePinChanged)_events.Single().Event).Id.ShouldNotEqual(((JournalNotePinChanged)_otherEvents.Single().Event).Id);
}
