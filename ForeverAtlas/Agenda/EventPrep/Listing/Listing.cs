using ForeverAtlas.Agenda.EventPrep.Creating;
using ForeverAtlas.Agenda.EventPrep.Editing;
using ForeverAtlas.Agenda.EventPrep.Removing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.EventPrep.Listing;

public record PrepWindow(PrepWindowId Id, PrepWindowDetails Details);

[ReadModel]
public record PrepWindowBook(WorkspaceId Id, PrepWindow[] Windows)
{
    internal const int MaximumWindows = 100;

    internal PrepWindow? Find(PrepWindowId id) => Windows.FirstOrDefault(window => window.Id == id);

    public static ISubject<IEnumerable<PrepWindowBook>> PrepWindowsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<PrepWindowBook>(book => book.Id == workspaceId);

    public static PrepWindowBook Reduce(PrepWindowCreated created, PrepWindowBook? current, EventContext context)
    {
        var book = current ?? new PrepWindowBook(new(Guid.Parse(context.EventSourceId.Value)), []);
        return book.Find(created.WindowId) is null ? book with { Windows = [.. book.Windows, new(created.WindowId, created.Details)] } : book;
    }

    public static PrepWindowBook? Reduce(PrepWindowEdited edited, PrepWindowBook? current) => current is null ? null : current with
    {
        Windows = [.. current.Windows.Select(window => window.Id == edited.WindowId ? window with { Details = edited.Details } : window)]
    };

    public static PrepWindowBook? Reduce(PrepWindowRemoved removed, PrepWindowBook? current) => current is null ? null : current with
    {
        Windows = [.. current.Windows.Where(window => window.Id != removed.WindowId)]
    };

    public static PrepWindowBook? Reduce(WorkspaceDeleted deleted, PrepWindowBook? current) => null;
}
