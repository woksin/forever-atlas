using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Journal.Adding.Demo;

/// <summary>The demo's sample journal note on the tailor.</summary>
public sealed class JournalNoteAddingDemoSeed : IDemoSeed
{
    public int Position => 400;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var note = new JournalNoteId(context.IdFor("journal-note", "field-kit"));
        var owner = context.Character(DemoAccountFixture.Aster);
        yield return new(context.Workspace, new JournalNoteAdded(note, owner,
            new(new("Sample journal note: Pack the field kit before the next expedition."), [new("todo")], null, null)));
    }
}
