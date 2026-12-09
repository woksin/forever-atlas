using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// One retained change to the groups or tags of a watched item, on the stream of that watchlist entry.
/// <see cref="Id"/> is the sequence number of the event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="ItemId">The watched item.</param>
/// <param name="Before">The watchlist entry before the change, when the item was watched.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record WatchlistItemEntry(
    long Id,
    DateTimeOffset At,
    int ItemId,
    WatchlistEntry? Before,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to the groups and tags of one watched item, with the entry they left. It is a reducer because
/// each entry records the watchlist entry before the change, and because adding or removing the item by hand resets
/// what an earlier change can be undone to. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the
/// first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The stream of the watchlist entry.</param>
/// <param name="WorkspaceId">The workspace the entry belongs to.</param>
/// <param name="Watched">The watchlist entry as the events left it, without its alert thresholds.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
/// <param name="LastWatchReset">The sequence number of the last event that added or removed the item outright.</param>
[ReadModel]
public record WatchlistItemHistory(
    WatchlistEntryId Id, WorkspaceId WorkspaceId, WatchlistEntry? Watched, WatchlistItemEntry[] Entries, long LastWatchReset = 0)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static WatchlistItemHistory? Reduce(WatchlistItemOrganized organized, WatchlistItemHistory? current, EventContext context) =>
        Record(current, organized, Stream(context), (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // Adding and removing the item outright are not listed here; they only set what a later change starts from.
    public static WatchlistItemHistory Reduce(ItemAddedToWatchlist added, WatchlistItemHistory? current, EventContext context)
    {
        var state = current ?? new(Stream(context), added.WorkspaceId, null, []);
        return state.Watched is not null ? state : state with
        {
            Watched = new(state.Id, added.WorkspaceId, added.MarketKey, added.ItemId, null, null, context.Occurred),
            LastWatchReset = (long)context.SequenceNumber.Value
        };
    }

    public static WatchlistItemHistory? Reduce(ItemRemovedFromWatchlist removed, WatchlistItemHistory? current, EventContext context) =>
        current is null ? null : current with { Watched = null, LastWatchReset = (long)context.SequenceNumber.Value };

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static WatchlistItemHistory? Reduce(StreamChangeUndone undone, WatchlistItemHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static WatchlistItemHistory? Reduce(WorkspaceItemRemoved removed, WatchlistItemHistory? current) => null;
    public static WatchlistItemHistory? Reduce(WatchlistEntryRemovedWithWorkspace removed, WatchlistItemHistory? current) => null;

    internal static bool Same(WatchlistEntry? before, WatchlistEntry? after) => before is null || after is null
        ? before is null && after is null
        : before.Id == after.Id && before.AddedAt == after.AddedAt &&
            (before.Organization ?? WatchlistOrganization.Empty).SameAs(after.Organization ?? WatchlistOrganization.Empty);

    internal WatchlistItemEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal WatchlistItemHistory After(object appended, long id, DateTimeOffset at) =>
        appended is WatchlistItemOrganized organized ? Record(this, organized, Id, id, at, null, null) ?? this : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal WatchlistItemHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by the item being added or removed outright or by a
    /// later change to its groups and tags.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(WatchlistItemEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return LastWatchReset > change.Id || Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, WatchlistChangeSource.ItemOrganized, null, null, entry.ItemId,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), RecentChangeKind.WatchlistItemOrganized,
            entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static WatchlistItemHistory? Record(
        WatchlistItemHistory? current, WatchlistItemOrganized organized, WatchlistEntryId stream,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var before = current?.Watched;
        var after = organized.Organization is null
            ? null
            : (before ?? new(stream, organized.WorkspaceId, organized.MarketKey, organized.ItemId, null, null, at)) with { Organization = organized.Organization };
        if (Same(before, after)) return current;

        return new(current?.Id ?? stream, current?.WorkspaceId ?? organized.WorkspaceId, after,
            [
                .. (current?.Entries ?? []).Append(new WatchlistItemEntry(
                    entryId, at, organized.ItemId, before, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ],
            current?.LastWatchReset ?? 0);
    }

    static WatchlistEntryId Stream(EventContext context) => new(Guid.Parse(context.EventSourceId.Value));

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
