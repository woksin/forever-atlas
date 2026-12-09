using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Farming.Sessions.History;

/// <summary>
/// Farm sessions' contribution to Recent changes: the note and route link changes each session's own history keeps, and
/// their undo.
/// </summary>
public sealed class FarmSessionChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey NoteAdded = "farm-session-note-added";
    internal static readonly RecentChangeKey NoteRemoved = "farm-session-note-removed";
    internal static readonly RecentChangeKey RouteChanged = "farm-session-route-changed";

    /// <inheritdoc/>
    public string Name => "farm-session";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.FarmSessionNoteAdded, RecentChangeKind.FarmSessionNoteRemoved, RecentChangeKind.FarmSessionRouteChanged
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<FarmSessionHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new FarmSessionUndoPlan(context));
}
