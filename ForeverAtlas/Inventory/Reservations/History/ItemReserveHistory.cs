using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Reservations.History;

/// <summary>What the workspace keeps back of one item, as a change left it.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Quantity">The units kept back.</param>
/// <param name="Earmark">What they are kept for; empty when nothing was entered.</param>
public record ReserveLevel(ItemKey ItemId, ItemReserveQuantity Quantity, ReserveEarmark Earmark);

/// <summary>
/// One retained change to an item reserve. <see cref="Id"/> is the sequence number of the event that made it, as for
/// every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="ItemId">The item whose reserve changed.</param>
/// <param name="Before">The reserve before the change; none when it had never been set.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record ItemReserveEntry(
    long Id,
    DateTimeOffset At,
    ItemKey ItemId,
    ReserveLevel? Before,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to one item reserve, with the reserve as they left it. Like the stream journal it replaces for
/// these rows, it is a reducer: each entry records the reserve before the change, and a set that changes nothing
/// leaves no entry. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows
/// stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The reserve, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the reserve is in.</param>
/// <param name="Current">The reserve as the entries left it; none while it has never been set.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record ItemReserveHistory(ItemReserveId Id, WorkspaceId? WorkspaceId, ReserveLevel? Current, ItemReserveEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static ItemReserveHistory? Reduce(ItemReserveSet set, ItemReserveHistory? current, EventContext context) =>
        Fold(current, new ItemReserveId(Guid.Parse(context.EventSourceId.Value)), set,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers on other streams name changes this model does not hold and find no history here.
    public static ItemReserveHistory? Reduce(StreamChangeUndone undone, ItemReserveHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static ItemReserveHistory? Reduce(WorkspaceItemRemoved removed, ItemReserveHistory? current) => null;
    public static ItemReserveHistory? Reduce(ItemReserveRemovedWithWorkspace removed, ItemReserveHistory? current) => null;

    internal ItemReserveEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one compensating event as the append will, for the later members of an undo group. <paramref name="id"/>
    /// stands in for the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal ItemReserveHistory After(object appended, long id, DateTimeOffset at) =>
        appended is ItemReserveSet set ? Fold(this, Id, set, id, at, null, null) ?? this : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal ItemReserveHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the reserve.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(ItemReserveEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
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
            stream, entry.Id, entry.At, ItemReserveChangeSource.Set, null, null, entry.ItemId, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), RecentChangeKind.ItemReserveSet, entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static ItemReserveHistory? Fold(
        ItemReserveHistory? current, ItemReserveId id, ItemReserveSet set, long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var state = current ?? new(id, set.WorkspaceId, null, []);
        if (state.WorkspaceId is null && set.WorkspaceId is not null) state = state with { WorkspaceId = set.WorkspaceId };

        // A reserve that was never set and a cleared one (no quantity, no earmark) are the same authored state.
        var before = state.Current;
        if ((before?.Quantity.Value ?? 0) == set.Quantity && (before?.Earmark.Value ?? string.Empty) == set.Earmark)
            return current is null ? null : state;

        return state with
        {
            Current = new(set.ItemId, new(set.Quantity), new(set.Earmark)),
            Entries =
            [
                .. state.Entries.Append(new ItemReserveEntry(
                    entryId, at, set.ItemId, before, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]
        };
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
