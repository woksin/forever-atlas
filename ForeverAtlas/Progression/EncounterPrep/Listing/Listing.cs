using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.EncounterPrep.Listing;

[ReadModel]
public record EncounterPrepBook(WorkspaceId Id, EncounterPrepNote[] Entries)
{
    public const int MaximumEntries = 100;

    internal EncounterPrepNote? Find(EncounterPrepKey key)
    {
        var identity = key.Identity();
        return Entries.FirstOrDefault(entry => entry.Key.Identity() == identity);
    }

    public static EncounterPrepBook Reduce(EncounterPrepNoteSaved saved, EncounterPrepBook? current)
    {
        var replacing = saved.Note.Key.Identity();
        return new(saved.WorkspaceId, [.. (current?.Entries ?? []).Where(note => note.Key.Identity() != replacing).Append(saved.Note)]);
    }

    public static EncounterPrepBook? Reduce(EncounterPrepNoteRemoved removed, EncounterPrepBook? current)
    {
        var removing = removed.Key.Identity();
        return current is null ? null : current with { Entries = [.. current.Entries.Where(note => note.Key.Identity() != removing)] };
    }

    public static EncounterPrepBook? Reduce(WorkspaceDeleted deleted, EncounterPrepBook? current) => null;
}

[ReadModel]
public record EncounterPrepNoteRow(string Id, WorkspaceId WorkspaceId, EncounterPrepNote Note)
{
    [NotAnExport("Reads encounter prep notes for the active workspace.")]
    public static ISubject<IEnumerable<EncounterPrepNoteRow>> EncounterPrepInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<EncounterPrepBook>(book => book.Id == workspaceId).CombineLatest(
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted && !workspace.IsDemo),
            (books, workspaces) => workspaces.Any() ? Rows(books.FirstOrDefault(), workspaceId) : []).AsLiveQuery();

    static IEnumerable<EncounterPrepNoteRow> Rows(EncounterPrepBook? book, WorkspaceId workspaceId) => (book?.Entries ?? [])
        .OrderBy(note => note.Key.Instance, StringComparer.OrdinalIgnoreCase).ThenBy(note => note.Key.Boss, StringComparer.OrdinalIgnoreCase)
        .ThenBy(note => note.Key.Build, StringComparer.OrdinalIgnoreCase).Select(note => new EncounterPrepNoteRow(note.Key.Id(), workspaceId, note));
}
