using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Progression.Reputation.History;

/// <summary>Reputation's contribution to Recent changes: the goal changes its own history keeps, and their undo.</summary>
public sealed class ReputationGoalChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Changed = "reputation-goal-changed";

    /// <inheritdoc/>
    public string Name => "reputation-goal";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.ReputationGoalChanged };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        CharacterChangeStreamOwner.ObserveChanges(workspace, models, ids =>
            models.Observe<ReputationGoalHistory>(history => ids.Contains(history.Id))
                .Select(histories => histories.SelectMany(history => history.ToChanges())));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new ReputationGoalUndoPlan(context));
}
