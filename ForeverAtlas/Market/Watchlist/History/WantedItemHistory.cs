using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>What a retained wanted-item change did to the list.</summary>
public enum WantedItemChangeKind
{
    /// <summary>The owner did not want the item before.</summary>
    Added = 1,

    /// <summary>The owner already wanted the item; its target or note was written again.</summary>
    Changed = 2,

    /// <summary>The item was taken off the owner's list.</summary>
    Removed = 3
}

/// <summary>
/// One retained wanted-item change on the workspace stream. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">What the change did.</param>
/// <param name="OwnerId">The character who wants the item.</param>
/// <param name="ItemId">The wanted item.</param>
/// <param name="Prior">The entry before the change, when there was one; it is what an undo writes back.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record WantedItemEntry(
    long Id,
    DateTimeOffset At,
    WantedItemChangeKind Kind,
    CharacterId OwnerId,
    int ItemId,
    WantedItem? Prior,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the part of the workspace journal the change wrote; a later change to the same part makes this one stale.</summary>
    internal string Touches => $"wanted:{OwnerId.Value:N}:{ItemId}";
}

/// <summary>
/// The latest wanted-item changes on the workspace stream, with the wanted list they left. It is a reducer, like the
/// workspace journal it replaces for these rows, because each entry records the entry before the change, a set is an
/// add or a change depending on that earlier state, and removing an item nobody wants leaves no entry. It keeps the
/// newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model
/// existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Wanted">The wanted items as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record WantedItemHistory(WorkspaceId Id, WantedItem[] Wanted, WantedItemEntry[] Entries)
{
    /// <summary>Entries kept: as many as the workspace journal keeps, so no row it showed is lost.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static WantedItemHistory Reduce(WantedItemSet set, WantedItemHistory? current, EventContext context) =>
        (current ?? Empty(context)).With(set, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static WantedItemHistory Reduce(WantedItemRemoved removed, WantedItemHistory? current, EventContext context) =>
        (current ?? Empty(context)).Without(removed, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers of other slices' changes name changes this model does not hold and find no such entry beside them.
    public static WantedItemHistory? Reduce(ChangeUndone undone, WantedItemHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its stream; the changes recorded on it go with it.
    public static WantedItemHistory? Reduce(WorkspaceDeleted deleted, WantedItemHistory? current) => null;

    internal WantedItemEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history after the event.</returns>
    internal WantedItemHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        WantedItemSet set => With(set, id, at, null, null),
        WantedItemRemoved removed => Without(removed, id, at, null, null),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the newest entry as the compensation when it is the one at
    /// <c>markerSequence - 1</c>, has not been tagged and is newer than the change. The compensation is always appended
    /// immediately before its marker, and is tagged even when adding it pushed the undone entry out.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal WantedItemHistory Undo(long changeId, long markerSequence)
    {
        var compensation = Entries.LastOrDefault() is { UndoOf: null } newest && newest.Id == markerSequence - 1 && newest.Id > changeId ? newest : null;
        return this with
        {
            Entries =
            [
                .. Entries.Select(entry =>
                    entry.Id == changeId ? entry with { Undone = true }
                    : entry.Id == compensation?.Id ? entry with { UndoOf = changeId }
                    : entry)
            ]
        };
    }

    /// <summary>
    /// Whether the entry can be undone at an instant, by the rules of the workspace journal: not already undone, not an
    /// undo's own entry, within the undo window, not followed by a later change to the same wanted item, and the item
    /// still where the change left it.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(WantedItemEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches == change.Touches))
            return UndoAvailability.Superseded;

        var present = Wanted.Any(item => item.Matches(change.OwnerId, change.ItemId));
        return present == (change.Kind != WantedItemChangeKind.Removed) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, WantedItemChangeSource.KeyOf(entry.Kind), entry.OwnerId, null, new(entry.ItemId),
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), WantedItemChangeSource.LegacyKindOf(entry.Kind),
            entry.CorrelationId, entry.BulkGroupId, Id,
            Refusals: RecentChangeRefusals.GoalsAndWantedItems, Touches: [entry.Touches]));
    }

    WantedItemHistory With(WantedItemSet set, long id, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var prior = Wanted.FirstOrDefault(item => item.Matches(set.OwnerId, set.ItemId));
        var kind = prior is null ? WantedItemChangeKind.Added : WantedItemChangeKind.Changed;
        return (this with { Wanted = [.. Wanted.Where(item => !item.Matches(set.OwnerId, set.ItemId)), new(set.OwnerId, set.ItemId, set.TargetCopper, set.Note)] })
            .Add(new(id, at, kind, set.OwnerId, set.ItemId, prior, CorrelationId: correlationId, BulkGroupId: bulkGroupId));
    }

    // Removing an item the owner does not want changes nothing and leaves no entry.
    WantedItemHistory Without(WantedItemRemoved removed, long id, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        if (Wanted.FirstOrDefault(item => item.Matches(removed.OwnerId, removed.ItemId)) is not { } prior) return this;
        return (this with { Wanted = [.. Wanted.Where(item => !item.Matches(removed.OwnerId, removed.ItemId))] })
            .Add(new(id, at, WantedItemChangeKind.Removed, removed.OwnerId, removed.ItemId, prior, CorrelationId: correlationId, BulkGroupId: bulkGroupId));
    }

    WantedItemHistory Add(WantedItemEntry entry) => this with { Entries = [.. Entries.Append(entry).TakeLast(MaximumEntries)] };

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;

    static WantedItemHistory Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], []);
}
