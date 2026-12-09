using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Agenda.WeekPlan.Restoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.WeekPlan.History;

/// <summary>
/// One retained change to a week block. <see cref="Id"/> is the sequence number of the event that made it, as for
/// every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Change">The stable key of the kind of change.</param>
/// <param name="Before">The block before the change, when there was one.</param>
/// <param name="Label">The title of the block the change involves.</param>
/// <param name="OwnerId">The character the block is planned for, when it is for one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record WeekBlockEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKey Change,
    WeekBlock? Before,
    string? Label,
    CharacterId? OwnerId,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to one week block, with the block as they left it. Like the stream journal it replaces for these
/// rows, it is a reducer: each entry records the block before the change, and an event that changes nothing leaves no
/// entry. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored
/// before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The block, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the block was placed in.</param>
/// <param name="Current">The block as the entries left it; none while it is removed.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record WeekBlockHistory(WeekBlockId Id, WorkspaceId? WorkspaceId, WeekBlock? Current, WeekBlockEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static WeekBlockHistory? Reduce(WeekBlockPlaced placed, WeekBlockHistory? current, EventContext context) =>
        Changed(current, context, placed.WorkspaceId, WeekBlockChangeSource.Placed, block => WeekBlock.Reduce(placed, block, context));

    public static WeekBlockHistory? Reduce(WeekBlockMoved moved, WeekBlockHistory? current, EventContext context) =>
        Changed(current, context, null, WeekBlockChangeSource.Moved, block => WeekBlock.Reduce(moved, block));

    public static WeekBlockHistory? Reduce(WeekBlockRemoved removed, WeekBlockHistory? current, EventContext context) =>
        Changed(current, context, null, WeekBlockChangeSource.Removed, block => WeekBlock.Reduce(removed, block));

    public static WeekBlockHistory? Reduce(WeekBlockRestored restored, WeekBlockHistory? current, EventContext context) =>
        Changed(current, context, restored.WorkspaceId, WeekBlockChangeSource.Restored, block => WeekBlock.Reduce(restored, block, context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers on other streams name changes this model does not hold and find no history here.
    public static WeekBlockHistory? Reduce(StreamChangeUndone undone, WeekBlockHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static WeekBlockHistory? Reduce(WorkspaceItemRemoved removed, WeekBlockHistory? current) => null;
    public static WeekBlockHistory? Reduce(WeekBlockRemovedWithWorkspace removed, WeekBlockHistory? current) => null;

    internal WeekBlockEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one compensating event as the append will, for the later members of an undo group. <paramref name="id"/>
    /// stands in for the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal WeekBlockHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        WeekBlockMoved moved => Fold(this, Id, null, WeekBlockChangeSource.Moved, block => WeekBlock.Reduce(moved, block), id, at, null, null) ?? this,
        WeekBlockRemoved removed => Fold(this, Id, null, WeekBlockChangeSource.Removed, block => WeekBlock.Reduce(removed, block), id, at, null, null) ?? this,
        WeekBlockRestored restored => Fold(this, Id, restored.WorkspaceId, WeekBlockChangeSource.Restored, block => block ?? new(
            Id, restored.WorkspaceId, restored.CharacterId, restored.Kind, restored.Title, restored.Day, restored.StartMinute, restored.Minutes,
            restored.Source, restored.SourceId, restored.PlacedAt), id, at, null, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal WeekBlockHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : entry.Id == markerSequence - 1 && entry.Id > changeId ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the rules of every stream journal: not already undone, not an
    /// undo's own entry, within the undo window, and not followed by a later change to the block.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(WeekBlockEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || !WeekBlockChangeSource.HasInverse(change.Change)) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, entry.Change, entry.OwnerId, entry.Label, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), WeekBlockChangeSource.LegacyKindOf(entry.Change), entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static WeekBlockHistory? Changed(
        WeekBlockHistory? current, EventContext context, WorkspaceId? workspace, RecentChangeKey change, Func<WeekBlock?, WeekBlock?> apply) =>
        Fold(current, new WeekBlockId(Guid.Parse(context.EventSourceId.Value)), workspace, change, apply,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    static WeekBlockHistory? Fold(
        WeekBlockHistory? current, WeekBlockId id, WorkspaceId? workspace, RecentChangeKey change, Func<WeekBlock?, WeekBlock?> apply,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var state = current ?? new(id, workspace, null, []);
        if (state.WorkspaceId is null && workspace is not null) state = state with { WorkspaceId = workspace };

        var before = state.Current;
        var after = apply(before);

        // An event that changes nothing leaves a stream without a history without one.
        if (after == before) return current is null ? null : state;

        var shown = after ?? before;
        return state with
        {
            Current = after,
            Entries =
            [
                .. state.Entries.Append(new WeekBlockEntry(
                    entryId, at, change, before, shown?.Title, shown?.CharacterId, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]
        };
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
