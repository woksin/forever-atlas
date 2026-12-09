using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.History;

/// <summary>
/// One retained leveling target change on the workspace stream. <see cref="Id"/> is the sequence number of the event
/// that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="CharacterId">The character whose target changed.</param>
/// <param name="Before">The target before the change, when there was one.</param>
/// <param name="After">The target after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record LevelingTargetEntry(
    long Id,
    DateTimeOffset At,
    CharacterId CharacterId,
    StoredLevelingTarget? Before,
    StoredLevelingTarget? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the part of the stream the change involves; a later change to the same part makes this one stale.</summary>
    internal string Touches => $"leveling-target:{CharacterId.Value}";

    internal LevelingTargetChange ToChange() => new(CharacterId, Before, After);
}

/// <summary>
/// The latest leveling target changes on the workspace stream, with the target book they left. Like the stream journal
/// it replaces for these rows, it is a reducer because each entry records the book before the change. It keeps the
/// newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed
/// are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Book">The targets as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record LevelingTargetHistory(WorkspaceId Id, LevelingTargetBook? Book, LevelingTargetEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static LevelingTargetHistory Reduce(LevelingTargetSet set, LevelingTargetHistory? current, EventContext context) =>
        Record(current, set.WorkspaceId, set.Target.CharacterId, LevelingTargetBook.Reduce(set, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static LevelingTargetHistory Reduce(LevelingTargetCleared cleared, LevelingTargetHistory? current, EventContext context) =>
        Record(current, cleared.WorkspaceId, cleared.CharacterId, LevelingTargetBook.Reduce(cleared, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static LevelingTargetHistory? Reduce(StreamChangeUndone undone, LevelingTargetHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static LevelingTargetHistory? Reduce(WorkspaceDeleted deleted, LevelingTargetHistory? current) => null;

    internal LevelingTargetEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal LevelingTargetHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        LevelingTargetSet set => Record(this, set.WorkspaceId, set.Target.CharacterId, LevelingTargetBook.Reduce(set, Book), id, at, null, null),
        LevelingTargetCleared cleared => Record(this, cleared.WorkspaceId, cleared.CharacterId, LevelingTargetBook.Reduce(cleared, Book), id, at, null, null),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal LevelingTargetHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the same character's target.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(LevelingTargetEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches == change.Touches))
            return UndoAvailability.Superseded;

        // The undo itself still checks the target book it reads under protection; this only keeps the list from offering a stale undo.
        return Book?.Find(change.CharacterId) == change.After?.ToTarget() ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? LevelingTargetChangeSource.Cleared : LevelingTargetChangeSource.Set,
            entry.CharacterId, null, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.LevelingTargetCleared : RecentChangeKind.LevelingTargetSet,
            entry.CorrelationId, entry.BulkGroupId, Id));
    }

    static LevelingTargetHistory Record(
        LevelingTargetHistory? current, WorkspaceId workspace, CharacterId id, LevelingTargetBook? book,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId) =>
        new(workspace, book,
        [
            .. (current?.Entries ?? []).Append(new LevelingTargetEntry(
                entryId, at, id, Stored(current?.Book, id), Stored(book, id), CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);

    static StoredLevelingTarget? Stored(LevelingTargetBook? source, CharacterId id) =>
        source?.Find(id) is { } target ? StoredLevelingTarget.From(target) : null;

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
