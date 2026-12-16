using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Importing;

sealed class QuickNoteImport(QuickNoteReceiptHistory history)
{
    const string AddonSource = "forever-atlas-addon";

    internal static bool Valid(AccountExport export, ExportedCharacter character) => character.Sections?.QuickNotes is not { } notes ||
        (export.Source?.Id?.Value == AddonSource && notes.Length <= ExportedQuickNote.MaximumNotes &&
            notes.All(note => note is not null && note.IsValid() && note.NotedAt <= export.ExportedAt));

    static Dictionary<QuickNoteSourceKey, QuickNoteNotedInGame> Candidates(ImportAccountExport command, Func<CharacterId, CharacterId> route)
    {
        var candidates = new Dictionary<QuickNoteSourceKey, QuickNoteNotedInGame>();
        foreach (var character in command.Export.Characters)
        {
            if (character.Sections.QuickNotes is not { Length: > 0 } notes || !Valid(command.Export, character)) continue;
            var source = CharacterId.For(command.WorkspaceId, command.Export.AccountAlias, character.SourceCharacterKey);
            foreach (var exported in notes)
            {
                var note = exported with { Text = new(ExportedQuickNote.NormalizeText(exported.Text.Value)) };
                var key = QuickNoteSourceKey.For(command.Export.AccountAlias, character.SourceCharacterKey, note);
                candidates.TryAdd(key, new(key.InWorkspace(command.WorkspaceId), route(source), note.Text, note.Zone, note.NotedAt, key));
            }
        }
        return candidates;
    }

    internal async Task<(ImportAccountExportOutcome, IEnumerable<EventForEventSourceId>)> Plan(
        ImportAccountExport command, Func<CharacterId, CharacterId> route, JournalNoteBook? book, CancellationToken cancellationToken)
    {
        var candidates = Candidates(command, route);
        if (candidates.Count == 0) return (new(0), []);

        var activeNotes = book?.Notes ?? [];
        foreach (var note in activeNotes)
            if (note.InGame is { } gameNote) candidates.Remove(gameNote.SourceKey);
        await RemoveReceipts(command.WorkspaceId, candidates, cancellationToken);

        var room = Math.Max(0, JournalNoteBook.MaximumNotes - activeNotes.Length);
        var accepted = candidates.Values.OrderBy(note => note.NotedAt).ThenBy(note => note.SourceKey.Value).Take(room).Select(note =>
            new EventForEventSourceId(command.WorkspaceId, note) { Tags = [note.SourceKey.Tag] }).ToArray();
        return (new(candidates.Count - accepted.Length), accepted);
    }

    async Task RemoveReceipts(WorkspaceId workspace, Dictionary<QuickNoteSourceKey, QuickNoteNotedInGame> candidates, CancellationToken token)
    {
        if (candidates.Count == 0) return;
        // Use authoritative receipts, not the active notes alone: deletion must not allow a second import.
        await foreach (var key in history.Restored(workspace, token))
            if (candidates.Remove(key) && candidates.Count == 0) return;
        await foreach (var key in history.Recorded(workspace, candidates.Keys.ToArray(), token))
            if (candidates.Remove(key) && candidates.Count == 0) return;
    }
}
