using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Agenda.Pvp.History;

/// <summary>
/// The bonus-week note's contribution to Recent changes: the changes its own history keeps, and their undo. They follow
/// the workspace journal, which listed them before.
/// </summary>
public sealed class PvpBonusWeekNoteChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Set = "pvp-bonus-week-note-set";
    internal static readonly RecentChangeKey Cleared = "pvp-bonus-week-note-cleared";

    /// <inheritdoc/>
    public string Name => "pvp-bonus-week-note";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.PvpBonusWeekNoteSet, RecentChangeKind.PvpBonusWeekNoteCleared };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<PvpBonusWeekNoteHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new PvpBonusWeekNoteUndoPlan(context));
}
