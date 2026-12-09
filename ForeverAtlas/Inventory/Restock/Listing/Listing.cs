using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Listing;

/// <summary>The restock targets the player set for one character. An empty list is a cleared profile.</summary>
[ReadModel]
public record RestockProfile(RestockProfileId Id, WorkspaceId WorkspaceId, CharacterId CharacterId, RestockTarget[] Items, DateTimeOffset SavedAt)
{
    internal IReadOnlyDictionary<int, RestockTargetEvidence>? EffectiveTargetEvidence { get; init; }

    internal RestockTargetEvidence EvidenceFor(int itemId) =>
        EffectiveTargetEvidence?.GetValueOrDefault(itemId) ?? new(Id.Value, SavedAt, false);

    public static ISubject<IEnumerable<RestockProfile>> RestockProfilesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<RestockProfile>(profile => profile.WorkspaceId == workspaceId);

    public static RestockProfile Reduce(RestockProfileSaved saved, RestockProfile? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), saved.WorkspaceId, saved.CharacterId, saved.Items, context.Occurred);

    // Undo of a save (ADR 0202): the earlier targets with their own save time, or no profile when there was none.
    public static RestockProfile? Reduce(RestockProfileSaveUndone undone, RestockProfile? current, EventContext context) =>
        undone.SavedAt is { } savedAt
            ? new(new(Guid.Parse(context.EventSourceId.Value)), undone.WorkspaceId, undone.CharacterId, undone.Items, savedAt)
            : null;

    public static RestockProfile? Reduce(WorkspaceItemRemoved removed, RestockProfile? current) => null;
    public static RestockProfile? Reduce(RestockProfileRemovedWithWorkspace removed, RestockProfile? current) => null;
}

internal sealed record RestockTargetEvidence(Guid Id, DateTimeOffset SavedAt, bool IsTemplate);

/// <summary>The player-entered part of a profile, as the workspace export carries it.</summary>
public record RestockProfileExport(Guid CharacterId, DateTimeOffset SavedAt, RestockTarget[] Items)
{
    internal static RestockProfileExport From(RestockProfile profile) => new(profile.CharacterId.Value, profile.SavedAt, profile.Items);
}
