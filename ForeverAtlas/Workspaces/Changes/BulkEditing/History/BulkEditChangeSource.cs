using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Workspaces.Changes.BulkEditing.History;

/// <summary>
/// Recent changes' own source for the markers of bulk edits. A marker belongs to no slice, so the seam serves it:
/// the rows come from <see cref="BulkEditHistory"/> instead of the workspace journal, which listed them before.
/// A marker is never undone as a change of its own. The undo commands expand it to its members and end with
/// <see cref="BulkEditUndone"/>, so the plan here only gives the markers, read under the command's protection.
/// </summary>
public sealed class BulkEditChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Marker = "bulk-edit";

    /// <inheritdoc/>
    public string Name => "bulk-edit";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind> { RecentChangeKind.BulkEdit };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<BulkEditHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new BulkEditUndoPlan(context));
}

/// <summary>
/// The markers of one undo command. The history is read once, through a protected read; nothing a member writes back
/// changes a marker before the command ends, so there is nothing to simulate.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class BulkEditUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    BulkEditHistory? _history;
    bool _read;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        if (!streams.Any(stream => stream.Value == context.WorkspaceId.Value)) return [];
        if (!_read)
        {
            _history = await context.ReadProtected<BulkEditHistory>(context.WorkspaceId.Value, new ReadUndoBulkEditHistory(context.WorkspaceId));
            _read = true;
        }

        return _history?.ToChanges() ?? [];
    }

    /// <inheritdoc/>
    public Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now) =>
        Task.FromResult<(IEnumerable<EventForEventSourceId>, RecentChangeRefusal?)>(([], new("Undo the whole bulk edit from Recent changes.")));

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        // A marker is never decided as a member, so there is nothing to fold.
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the markers of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoBulkEditHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<BulkEditHistory> Handle([LookUpBy(nameof(WorkspaceSource))] BulkEditHistory? history) => UndoReadProtection.Snapshot(history);
}
