using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Progression.Gear.History;

/// <summary>Gear's contribution to Recent changes: the goal changes its own history keeps, and their undo.</summary>
public sealed class GearGoalChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Changed = "gear-goal-changed";

    /// <inheritdoc/>
    public string Name => "gear-goal";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.GearGoalChanged };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        CharacterChangeStreamOwner.ObserveChanges(workspace, models, ids =>
            models.Observe<GearGoalHistory>(history => ids.Contains(history.Id))
                .Select(histories => histories.SelectMany(history => history.ToChanges())));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new GearGoalUndoPlan(context));
}
