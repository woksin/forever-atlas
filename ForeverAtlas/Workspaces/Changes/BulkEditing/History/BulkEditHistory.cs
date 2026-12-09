using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Changes.BulkEditing.History;

/// <summary>
/// One retained marker of a bulk edit. <see cref="Id"/> is the sequence number of the <see cref="BulkEditRecorded"/>
/// that made it, as for every other entry in Recent changes, and is what <see cref="BulkEditUndone"/> names.
/// </summary>
/// <param name="Id">The sequence number of the marker.</param>
/// <param name="At">When the bulk edit was made.</param>
/// <param name="GroupId">The bulk edit; its members carry it.</param>
/// <param name="ChangeCount">How many changes the bulk edit made.</param>
/// <param name="StreamIds">The streams other than the workspace's that hold members.</param>
/// <param name="Undone">Whether the bulk edit was undone.</param>
/// <param name="CorrelationId">The correlation of the command that made the bulk edit.</param>
public record BulkEditEntry(
    long Id,
    DateTimeOffset At,
    Guid GroupId,
    int ChangeCount,
    Guid[] StreamIds,
    bool Undone = false,
    Guid? CorrelationId = null);

/// <summary>
/// The latest bulk-edit markers on the workspace stream. Recent changes owns this history itself, because the marker
/// belongs to no slice: it only says which changes form one undoable step. It is a reducer, like the workspace journal
/// it replaces for these rows, because it keeps only the newest <see cref="MaximumEntries"/> markers of a stream that
/// lives as long as the workspace, which a declarative projection cannot bound. It starts from the first event, so
/// markers stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the markers are on.</param>
/// <param name="Entries">The retained markers, oldest first.</param>
[ReadModel]
public record BulkEditHistory(WorkspaceId Id, BulkEditEntry[] Entries)
{
    /// <summary>Markers kept, as many as the workspace journal keeps across all its kinds.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static BulkEditHistory Reduce(BulkEditRecorded recorded, BulkEditHistory? current, EventContext context)
    {
        var state = current ?? new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), []);
        var entry = new BulkEditEntry(
            (long)context.SequenceNumber.Value, context.Occurred, recorded.GroupId, recorded.ChangeCount, recorded.StreamIds ?? [],
            CorrelationId: Correlation(context));
        return state with { Entries = [.. state.Entries.Append(entry).TakeLast(MaximumEntries)] };
    }

    public static BulkEditHistory? Reduce(BulkEditUndone undone, BulkEditHistory? current) => current is null
        ? null
        : current with { Entries = [.. current.Entries.Select(entry => entry.Id == undone.ChangeId ? entry with { Undone = true } : entry)] };

    // Deleting the workspace removes its stream; the markers recorded on it go with it.
    public static BulkEditHistory? Reduce(WorkspaceDeleted deleted, BulkEditHistory? current) => null;

    /// <summary>
    /// The markers as Recent changes lists them. A marker alone cannot say whether its members are still kept, so its
    /// own availability is only whether it was undone; the list and undo decide the rest from the members they keep.
    /// </summary>
    /// <returns>The contributed markers, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, BulkEditChangeSource.Marker, null, null, null, entry.Undone, null,
            _ => entry.Undone ? UndoAvailability.Undone : UndoAvailability.TargetGone,
            RecentChangeKind.BulkEdit, entry.CorrelationId, Workspace: Id,
            Bulk: new(entry.GroupId, entry.ChangeCount, entry.StreamIds)));
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
