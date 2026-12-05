using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

public record PlaceNoteExport(Guid Id, PlaceNoteDetails Details, DateTimeOffset SavedAt)
{
    internal static PlaceNoteExport[]? From(PlaceNoteBook? book, IEnumerable<Guid> exportedGoals)
    {
        if (book?.Notes is not { Length: > 0 } notes) return null;
        var goals = exportedGoals.ToHashSet();
        return [.. notes.OrderBy(note => note.Id.Value).Select(note => new PlaceNoteExport(note.Id.Value,
            note.Details.Attachment?.GoalId is { } goal && !goals.Contains(goal) ? note.Details with { Attachment = null } : note.Details,
            note.SavedAt))];
    }
}
