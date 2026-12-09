using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Adding.Demo;
using ForeverAtlas.Characters.Journal.Pinning;
using ForeverAtlas.Characters.Journal.Pinning.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Characters.Journal.Pinning.Demo.for_JournalNotePinningDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _added = [];

    async Task Because()
    {
        _events = [.. await new JournalNotePinningDemoSeed().Seed(context)];
        _added = [.. await new JournalNoteAddingDemoSeed().Seed(context)];
    }

    [Fact] public void should_sit_right_after_the_note_is_added() => new JournalNotePinningDemoSeed().Position.ShouldEqual(410);

    [Fact] public void should_pin_the_note_the_adding_seed_added() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), ((JournalNotePinChanged)entry.Event).Pinned))
            .ShouldEqual(new[] { (context.Workspace.ToString(), true) });

    [Fact] public void should_use_the_same_note_id_as_the_adding_seed() =>
        ((JournalNotePinChanged)_events.Single().Event).Id.ShouldEqual(((JournalNoteAdded)_added.Single().Event).Id);
}
