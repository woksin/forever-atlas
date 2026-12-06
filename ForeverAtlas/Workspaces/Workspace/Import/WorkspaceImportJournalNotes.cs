using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Farming;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        readonly Dictionary<Guid, (Guid Owner, FarmSessionId Stream)> _restoredJournalSessions = [];

        string? AddJournalNotes()
        {
            // Only a standalone restore takes private notes. A merge must not silently add them to another workspace.
            if (seed is not null || export.JournalNotes is not { Length: > 0 } notes) return null;
            if (notes.Length > JournalNoteBook.MaximumNotes) return $"The character journal section {Invalid}";
            var seen = new HashSet<Guid>();
            foreach (var note in notes)
            {
                if (note is null || !note.IsValid() || !seen.Add(note.Id) || Entered(note.CharacterId) is not { } owner)
                    return $"A character journal note {Invalid}";
                var session = note.Details.SessionId is { } portable && _restoredJournalSessions.TryGetValue(portable.Value, out var match)
                    && match.Owner == note.CharacterId ? match.Stream : null;
                var details = note.Details.Normalized() with { SessionId = session };
                Events.Add(new(workspace, new JournalNoteRestored(new(new(note.Id), owner, details, note.CreatedAt, note.EditedAt, note.PinnedAt), FromBackup: true)));
            }
            Sections.Add(new(WorkspaceImportSections.JournalNotes, notes.Length, 0));
            return null;
        }
    }
}
