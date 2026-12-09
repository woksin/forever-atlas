using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Characters.Talents.History;

/// <summary>The talent plans' contribution to Recent changes: the plan changes their own history keeps, and their undo.</summary>
public sealed class TalentPlanChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Changed = "talent-plan-changed";

    /// <inheritdoc/>
    public string Name => "talent-plan";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.TalentPlanChanged };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<TalentPlanHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new TalentPlanUndoPlan(context));
}
