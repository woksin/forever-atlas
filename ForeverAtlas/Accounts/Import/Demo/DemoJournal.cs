using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Pinning;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoJournal
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace)
    {
        var note = new JournalNoteId(Guid.NewGuid());
        var owner = CharacterId.For(workspace, Alias, Aster);
        yield return new(workspace, new JournalNoteAdded(note, owner,
            new(new("Sample journal note: Pack the field kit before the next expedition."), [new("todo")], null, null)));
        yield return new(workspace, new JournalNotePinChanged(note, true));
    }
}
