using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Professions.Specializations.History;

/// <summary>Specializations' contribution to Recent changes: the note changes its own history keeps, and their undo.</summary>
public sealed class SpecializationChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Recorded = "profession-specialization-recorded";
    internal static readonly RecentChangeKey Cleared = "profession-specialization-cleared";

    /// <inheritdoc/>
    public string Name => "profession-specialization";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.ProfessionSpecializationRecorded, RecentChangeKind.ProfessionSpecializationCleared };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<SpecializationHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new SpecializationUndoPlan(context));
}
