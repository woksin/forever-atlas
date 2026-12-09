using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Adding.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Characters.Journal.Adding.Demo.for_JournalNoteAddingDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new JournalNoteAddingDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_position_400() => new JournalNoteAddingDemoSeed().Position.ShouldEqual(400);

    [Fact] public void should_add_the_sample_note_to_the_tailor_in_the_workspace_stream() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), ((JournalNoteAdded)entry.Event).CharacterId,
            ((JournalNoteAdded)entry.Event).Details.Text.Value, string.Join(',', ((JournalNoteAdded)entry.Event).Details.Tags.Select(tag => tag.Value))))
            .ShouldEqual(new[]
            {
                (context.Workspace.ToString(), context.Character(DemoAccountFixture.Aster),
                    "Sample journal note: Pack the field kit before the next expedition.", "todo")
            });
}
