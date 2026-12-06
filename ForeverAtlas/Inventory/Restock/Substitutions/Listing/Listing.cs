using System.Reactive.Linq;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Substitutions.Listing;

[ReadModel]
public record ConsumableGroupBook(WorkspaceId Id, ConsumableGroup[] Groups)
{
    public static ISubject<IEnumerable<ConsumableGroupBook>> ConsumableGroupsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted)
            .CombineLatest(models.Observe<ConsumableGroupBook>(book => book.Id == workspaceId),
                (workspaces, books) => workspaces.Any() ? books : []).AsLiveQuery();

    internal static IObservable<ConsumableGroup[]> Observe(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<ConsumableGroupBook>(book => book.Id == workspaceId).Select(books => books.FirstOrDefault()?.Groups ?? []);

    internal ConsumableGroup? Find(ConsumableGroupId id) => Groups.FirstOrDefault(group => group.Id == id);

    internal bool Allows(ConsumableGroup proposed) =>
        (Groups.Length < ConsumableGroup.MaximumGroups || Find(proposed.Id) is not null) &&
        !Groups.Any(group => group.Id != proposed.Id && proposed.ConflictsWith(group));

    public static ConsumableGroupBook Reduce(ConsumableGroupSaved saved, ConsumableGroupBook? current) => new(
        saved.WorkspaceId, [.. (current?.Groups ?? []).Where(group => group.Id != saved.Group.Id), saved.Group]);

    public static ConsumableGroupBook? Reduce(ConsumableGroupRemoved removed, ConsumableGroupBook? current) => current is null ? null :
        current with { Groups = [.. current.Groups.Where(group => group.Id != removed.GroupId)] };

    public static ConsumableGroupBook? Reduce(WorkspaceDeleted deleted, ConsumableGroupBook? current) => null;
}
