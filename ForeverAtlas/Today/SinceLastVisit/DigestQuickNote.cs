using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.SinceLastVisit;

public record DigestQuickNote(CharacterId CharacterId, string CharacterName, JournalNoteText Text, DateTimeOffset NotedAt)
{
    internal static IObservable<DigestQuickNote[]?> Observe(WorkspaceId workspaceId, IReadModels models, Func<DateTimeOffset?, bool> inVisit) =>
        Observable.CombineLatest(
            JournalNoteBook.JournalNotesInWorkspace(workspaceId, models).OrUnavailable(),
            CharacterDirectoryEntry.CharactersInWorkspace(workspaceId, models).OrUnavailable(),
            (books, roster) => books is null || roster is null ? null : Changes(books.SelectMany(book => book.Notes), roster, inVisit));

    // Show what arrived during the visit, even if it was written offline earlier. Display the original game time.
    internal static DigestQuickNote[] Changes(IEnumerable<JournalNote> notes, IEnumerable<CharacterDirectoryEntry> roster,
        Func<DateTimeOffset?, bool> inVisit)
    {
        var names = roster.ToDictionary(character => character.Id, character => character.Name.Value);
        return [.. notes.Where(note => note.InGame is not null && inVisit(note.CreatedAt) && names.ContainsKey(note.CharacterId))
            .OrderByDescending(note => note.CreatedAt).ThenBy(note => note.Id.Value)
            .Select(note => new DigestQuickNote(note.CharacterId, names[note.CharacterId], note.Details.Text, note.InGame!.NotedAt))];
    }
}
