using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Progression.Reputation.TurnIns.History;

/// <summary>Reputation turn-ins' contribution to Recent changes: the recipe changes its own history keeps, and their undo.</summary>
public sealed class TurnInChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Saved = "reputation-turn-in-saved";
    internal static readonly RecentChangeKey Removed = "reputation-turn-in-removed";

    /// <inheritdoc/>
    public string Name => "reputation-turn-in";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.ReputationTurnInSaved, RecentChangeKind.ReputationTurnInRemoved };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<TurnInHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new TurnInUndoPlan(context));
}
