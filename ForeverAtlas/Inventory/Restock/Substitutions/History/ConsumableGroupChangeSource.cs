using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Inventory.Restock.Substitutions.History;

/// <summary>
/// The consumable groups' contribution to Recent changes: the group changes their own history keeps, and their undo.
/// The changes are on the workspace stream and follow the workspace journal's rules.
/// </summary>
public sealed class ConsumableGroupChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Saved = "consumable-group-saved";
    internal static readonly RecentChangeKey Removed = "consumable-group-removed";

    /// <inheritdoc/>
    public string Name => "consumable-group";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.ConsumableGroupSaved, RecentChangeKind.ConsumableGroupRemoved };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<ConsumableGroupHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new ConsumableGroupUndoPlan(context));
}
