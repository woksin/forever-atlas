using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Listing;

/// <summary>The restock targets the player set for one character. An empty list is a cleared profile.</summary>
[ReadModel]
public record RestockProfile(RestockProfileId Id, WorkspaceId WorkspaceId, CharacterId CharacterId, RestockTarget[] Items, DateTimeOffset SavedAt)
{
    public static ISubject<IEnumerable<RestockProfile>> RestockProfilesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<RestockProfile>(profile => profile.WorkspaceId == workspaceId);

    public static RestockProfile Reduce(RestockProfileSaved saved, RestockProfile? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), saved.WorkspaceId, saved.CharacterId, saved.Items, context.Occurred);

    public static RestockProfile? Reduce(WorkspaceItemRemoved removed, RestockProfile? current) => null;
}

/// <summary>The player-entered part of a profile, as the workspace export carries it.</summary>
public record RestockProfileExport(Guid CharacterId, DateTimeOffset SavedAt, RestockTarget[] Items)
{
    internal static RestockProfileExport From(RestockProfile profile) => new(profile.CharacterId.Value, profile.SavedAt, profile.Items);
}
