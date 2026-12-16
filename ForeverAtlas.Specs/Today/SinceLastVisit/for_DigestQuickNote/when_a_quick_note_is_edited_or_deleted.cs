using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Editing;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Today.SinceLastVisit;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Today.SinceLastVisit.for_DigestQuickNote;

public class when_a_quick_note_is_edited_or_deleted
{
    [Fact]
    public void should_keep_original_game_context_through_edits_and_remove_the_note_on_delete()
    {
        var workspace = WorkspaceId.New();
        CharacterId character = Guid.NewGuid();
        var id = new JournalNoteId(Guid.NewGuid());
        var importedAt = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var notedAt = importedAt.AddDays(-2);
        var zone = new QuickNoteZone("Ironforge");
        var key = new QuickNoteSourceKey(Guid.NewGuid());
        var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = importedAt };
        var owner = new CharacterDirectoryEntry(character, workspace, new("Fixture Main"), null, null, null, null,
            GameRegion.Unknown, GameRuleset.Unknown, importedAt, false);
        var book = JournalNoteBook.Reduce(new QuickNoteNotedInGame(id, character, new("Buy food"), zone, notedAt, key), null, context);
        var edited = JournalNoteBook.Reduce(new JournalNoteEdited(id, new(new("Buy water"), [], null, null)), book,
            context with { Occurred = importedAt.AddMinutes(1) })!;

        Assert.Equal(new(notedAt, zone, key), Assert.Single(edited.Notes).InGame);
        var row = Assert.Single(DigestQuickNote.Changes(edited.Notes, [owner], at => at == importedAt));
        Assert.Equal(new(character, "Fixture Main", new("Buy water"), notedAt), row);
        Assert.Empty(DigestQuickNote.Changes(edited.Notes, [owner], at => at > importedAt));

        var removed = JournalNoteBook.Reduce(new JournalNoteDeleted(id), edited)!;
        Assert.Empty(DigestQuickNote.Changes(removed.Notes, [owner], _ => true));
    }
}
