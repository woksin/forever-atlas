using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Progression.EncounterPrep.History;

/// <summary>Encounter prep's contribution to Recent changes: the note changes its own history keeps, and their undo.</summary>
public sealed class EncounterPrepChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Saved = "encounter-prep-note-saved";
    internal static readonly RecentChangeKey Removed = "encounter-prep-note-removed";

    /// <inheritdoc/>
    public string Name => "encounter-prep";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.EncounterPrepNoteSaved, RecentChangeKind.EncounterPrepNoteRemoved };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<EncounterPrepHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new EncounterPrepUndoPlan(context));
}
