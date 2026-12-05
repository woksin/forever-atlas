using System.Reactive.Linq;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Places.Listing;

public record PlaceNote(PlaceNoteId Id, PlaceNoteDetails Details, DateTimeOffset SavedAt);

/// <summary>Player-authored notes keyed by the workspace; no map data is stored alongside them.</summary>
[ReadModel]
public record PlaceNoteBook(WorkspaceId Id, PlaceNote[] Notes)
{
    public const int MaximumNotes = 500;

    public static PlaceNoteBook Reduce(PlaceNoteSaved saved, PlaceNoteBook? current, EventContext context) =>
        new(current?.Id ?? new WorkspaceId(Guid.Parse(context.EventSourceId.Value)),
            [.. (current?.Notes ?? []).Where(note => note.Id != saved.Id), new(saved.Id, saved.Details, context.Occurred)]);

    public static PlaceNoteBook? Reduce(PlaceNoteRemoved removed, PlaceNoteBook? current) => current is null ? null : current with
    {
        Notes = [.. current.Notes.Where(note => note.Id != removed.Id)]
    };

    public static PlaceNoteBook? Reduce(WorkspaceDeleted deleted, PlaceNoteBook? current) => null;
}

public record PlaceNoteRow(PlaceNoteId Id, PlaceNoteDetails Details, string? WayLine, DateTimeOffset SavedAt);

public record PlaceNoteGoal(AccountGoalId Id, string Name);

[ReadModel]
public record PlaceNotes(WorkspaceId Id, PlaceNoteRow[] Notes, PlaceNoteGoal[] Goals, bool IsDemo)
{
    public static ISubject<IEnumerable<PlaceNotes>> PlaceNotesInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
            models.Observe<PlaceNoteBook>(book => book.Id == workspaceId),
            models.Observe<GoalTree>(tree => tree.Id == workspaceId),
            (workspaces, books, trees) => List(workspaces.FirstOrDefault(), books.FirstOrDefault(), trees.FirstOrDefault()))
            .AsLiveQuery();

    static IEnumerable<PlaceNotes> List(WorkspaceContents? workspace, PlaceNoteBook? book, GoalTree? tree)
    {
        if (workspace is not { IsDeleted: false }) yield break;
        yield return new(workspace.Id,
            [.. (book?.Notes ?? []).OrderBy(note => note.Details.Zone.Value, StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(note => note.SavedAt).ThenBy(note => note.Id.Value)
                .Select(note => new PlaceNoteRow(note.Id, note.Details, note.Details.WayLine(), note.SavedAt))],
            [.. (tree?.Goals ?? []).OrderBy(goal => goal.Name, StringComparer.OrdinalIgnoreCase).ThenBy(goal => goal.Id.Value)
                .Select(goal => new PlaceNoteGoal(goal.Id, goal.Name))], workspace.IsDemo);
    }
}
