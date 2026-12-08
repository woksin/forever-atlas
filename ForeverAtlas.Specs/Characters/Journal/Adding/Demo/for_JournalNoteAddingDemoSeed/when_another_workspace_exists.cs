using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Adding.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Characters.Journal.Adding.Demo.for_JournalNoteAddingDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _otherEvents = [];

    async Task Because()
    {
        _events = [.. await new JournalNoteAddingDemoSeed().Seed(context)];
        _otherEvents = [.. await new JournalNoteAddingDemoSeed().Seed(otherContext)];
    }

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_share_the_note_with_the_other_workspace() =>
        ((JournalNoteAdded)_events.Single().Event).Id.ShouldNotEqual(((JournalNoteAdded)_otherEvents.Single().Event).Id);
}
