using ForeverAtlas.Progression.EncounterPrep;
using ForeverAtlas.Progression.EncounterPrep.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

internal static class EncounterPrepNoteBackup
{
    internal static EncounterPrepNote[]? From(EncounterPrepBook? book) => book?.Entries is { Length: > 0 } notes
        ? [.. notes.OrderBy(note => note.Key.Id(), StringComparer.Ordinal)] : null;

    internal static bool Valid(EncounterPrepNote[] notes)
    {
        var seen = new HashSet<EncounterPrepKey>();
        return notes.Length <= EncounterPrepBook.MaximumEntries && notes.All(note => note is not null && note.IsValid() &&
            seen.Add(note.Key.Trimmed().Identity()));
    }
}
