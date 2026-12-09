using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Journal.Pinning.Demo;

/// <summary>Pins the demo's sample journal note.</summary>
public sealed class JournalNotePinningDemoSeed : IDemoSeed
{
    public int Position => 410;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var note = new JournalNoteId(context.IdFor("journal-note", "field-kit"));
        yield return new(context.Workspace, new JournalNotePinChanged(note, true));
    }
}
