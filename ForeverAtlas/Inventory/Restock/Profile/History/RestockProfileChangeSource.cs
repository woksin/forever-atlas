using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Profile.History;

/// <summary>Restock profiles' contribution to Recent changes: the changes each profile's own history keeps, and their undo.</summary>
public sealed class RestockProfileChangeSource : IRecentChangeSource, IWorkspaceStreamHistory
{
    internal static readonly RecentChangeKey Saved = "restock-profile-saved";
    internal static readonly RecentChangeKey PutBack = "restock-profile-put-back";

    /// <inheritdoc/>
    public string Name => "restock-profile";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.RestockProfileSaved, RecentChangeKind.RestockProfilePutBack };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<RestockProfileHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public async Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models) =>
        (await models.Current<RestockProfileHistory>(history => history.WorkspaceId == workspace))
            .Select(history => new RemovedStream(history.Id.Value, new RestockProfileRemovedWithWorkspace()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new RestockProfileUndoPlan(context));

    // The kind each key keeps on the wire. A profile put back is the entry an undo creates and has no inverse.
    internal static RecentChangeKind LegacyKindOf(RecentChangeKey change) =>
        change == PutBack ? RecentChangeKind.RestockProfilePutBack : RecentChangeKind.RestockProfileSaved;
}
