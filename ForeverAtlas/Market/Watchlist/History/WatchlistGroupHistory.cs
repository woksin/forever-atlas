using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// One retained change to a watchlist group on the workspace's group stream. <see cref="Id"/> is the sequence number of
/// the event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="GroupId">The group that changed.</param>
/// <param name="Before">The name of the group before the change, when it existed.</param>
/// <param name="After">The name of the group after the change, when it still exists.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record WatchlistGroupEntry(
    long Id,
    DateTimeOffset At,
    Guid GroupId,
    string? Before,
    string? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest watchlist group changes on the workspace's group stream, with the groups they left. It is a reducer
/// because each entry records the name of the group before the change. It keeps the newest
/// <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The group stream of the workspace.</param>
/// <param name="WorkspaceId">The workspace the groups belong to.</param>
/// <param name="Groups">The groups as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record WatchlistGroupHistory(WatchlistGroupsId Id, WorkspaceId WorkspaceId, WatchlistGroup[] Groups, WatchlistGroupEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    // Setting a group to the name it already has records an event but changes nothing, so it is not listed.
    public static WatchlistGroupHistory? Reduce(WatchlistGroupChanged changed, WatchlistGroupHistory? current, EventContext context) =>
        Record(current, changed, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static WatchlistGroupHistory? Reduce(StreamChangeUndone undone, WatchlistGroupHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static WatchlistGroupHistory? Reduce(WorkspaceItemRemoved removed, WatchlistGroupHistory? current) => null;
    public static WatchlistGroupHistory? Reduce(WatchlistGroupsRemovedWithWorkspace removed, WatchlistGroupHistory? current) => null;

    internal WatchlistGroupEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    internal string? NameOf(Guid groupId) => Groups.FirstOrDefault(group => group.Id == groupId)?.Name;

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal WatchlistGroupHistory After(object appended, long id, DateTimeOffset at) =>
        appended is WatchlistGroupChanged changed ? Record(this, changed, id, at, null, null) ?? this : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal WatchlistGroupHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the same group.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(WatchlistGroupEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.GroupId == change.GroupId)
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, WatchlistChangeSource.GroupChanged, null, entry.After ?? entry.Before, null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), RecentChangeKind.WatchlistGroupChanged,
            entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static WatchlistGroupHistory? Record(
        WatchlistGroupHistory? current, WatchlistGroupChanged changed, long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var groups = current?.Groups ?? [];
        var before = groups.FirstOrDefault(group => group.Id == changed.GroupId)?.Name;
        if (before == changed.Name) return current;

        return new(current?.Id ?? WatchlistGroupsId.For(changed.WorkspaceId), current?.WorkspaceId ?? changed.WorkspaceId,
            WatchlistGroups.WithGroup(groups, changed.GroupId, changed.Name),
            [
                .. (current?.Entries ?? []).Append(new WatchlistGroupEntry(
                    entryId, at, changed.GroupId, before, changed.Name, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
