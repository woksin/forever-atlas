using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Substitutions.History;

/// <summary>
/// One retained consumable group change on the workspace stream. <see cref="Id"/> is the sequence number of the event
/// that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="GroupId">The group that changed.</param>
/// <param name="Before">The group before the change, when there was one.</param>
/// <param name="After">The group after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
public record ConsumableGroupEntry(
    long Id,
    DateTimeOffset At,
    ConsumableGroupId GroupId,
    ConsumableGroup? Before,
    ConsumableGroup? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null)
{
    /// <summary>Gets the part of the workspace journal the change wrote; a later change to the same group makes this one stale.</summary>
    internal string Touches => $"consumable-group:{GroupId.Value:N}";
}

/// <summary>
/// The latest consumable group changes on the workspace stream, with the groups they left. It is a reducer, like the
/// workspace journal it replaces for these rows: each entry records the group before the change, a save or removal that
/// changes nothing leaves no entry, and the undo marker tags the entry appended just before it. It keeps the newest
/// <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Book">The groups as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record ConsumableGroupHistory(WorkspaceId Id, ConsumableGroupBook? Book, ConsumableGroupEntry[] Entries)
{
    /// <summary>Entries kept, as many as the workspace journal keeps in all.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static ConsumableGroupHistory? Reduce(ConsumableGroupSaved saved, ConsumableGroupHistory? current, EventContext context) =>
        Record(current, saved.WorkspaceId, saved.Group.Id, ConsumableGroupBook.Reduce(saved, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context));

    public static ConsumableGroupHistory? Reduce(ConsumableGroupRemoved removed, ConsumableGroupHistory? current, EventContext context) =>
        Record(current, removed.WorkspaceId, removed.GroupId, ConsumableGroupBook.Reduce(removed, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // The markers of other slices' changes name changes this model does not hold and find no such entry beside them.
    public static ConsumableGroupHistory? Reduce(ChangeUndone undone, ConsumableGroupHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its changes with it.
    public static ConsumableGroupHistory? Reduce(WorkspaceDeleted deleted, ConsumableGroupHistory? current) => null;

    internal ConsumableGroupEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">When the event is appended.</param>
    /// <returns>The history after the event.</returns>
    internal ConsumableGroupHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        ConsumableGroupSaved saved => Record(this, saved.WorkspaceId, saved.Group.Id, ConsumableGroupBook.Reduce(saved, Book), id, at, null) ?? this,
        ConsumableGroupRemoved removed => Record(this, removed.WorkspaceId, removed.GroupId, ConsumableGroupBook.Reduce(removed, Book), id, at, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change and not yet the result of an undo. The compensation is always appended immediately before its marker, and
    /// it is tagged even when adding it pushed the undone entry out.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal ConsumableGroupHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : entry.Id == markerSequence - 1 && entry.Id > changeId && entry.UndoOf is null ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the workspace journal's rules: not already undone, not an undo's
    /// own entry, within the undo window, and the group still as the change left it with room to write the earlier one
    /// back. Whether a later change touched the same group is decided by the list and undo from <see cref="ConsumableGroupEntry.Touches"/>,
    /// across the whole workspace journal.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(ConsumableGroupEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return IsAsLeft(change) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? ConsumableGroupChangeSource.Removed : ConsumableGroupChangeSource.Saved,
            null, (entry.After ?? entry.Before)?.Name, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.ConsumableGroupRemoved : RecentChangeKind.ConsumableGroupSaved,
            entry.CorrelationId, null, Id,
            Refusals: RecentChangeRefusals.GoalsAndWantedItems, Touches: [entry.Touches]));
    }

    // The group is the one the change left, and the earlier group can be written back: its name and items are free and there is room for it.
    bool IsAsLeft(ConsumableGroupEntry change)
    {
        if (Book is not { } book) return false;
        var current = book.Find(change.GroupId);
        return (change.After is null ? current is null : change.After.SameAs(current)) &&
            (change.Before is null || book.Allows(change.Before));
    }

    // A save or removal that leaves the group as it was is not a change and leaves the history as it is.
    static ConsumableGroupHistory? Record(
        ConsumableGroupHistory? current, WorkspaceId workspace, ConsumableGroupId id, ConsumableGroupBook? book,
        long entryId, DateTimeOffset at, Guid? correlationId)
    {
        var before = current?.Book?.Find(id);
        var after = book?.Find(id);
        if (after is null ? before is null : after.SameAs(before)) return current;
        return new(workspace, book,
            [.. (current?.Entries ?? []).Append(new ConsumableGroupEntry(entryId, at, id, before, after, CorrelationId: correlationId)).TakeLast(MaximumEntries)]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
