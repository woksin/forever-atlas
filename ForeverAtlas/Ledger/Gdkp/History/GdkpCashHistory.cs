using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.Gdkp.History;

/// <summary>
/// One retained change to a GDKP entry on the entry's own stream. <see cref="Id"/> is the sequence number of the event
/// that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">What the change did to the entry.</param>
/// <param name="Before">The GDKP entry before the change, when there was one.</param>
/// <param name="After">The GDKP entry as the change left it.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record GdkpCashEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKind Kind,
    LedgerEntry? Before,
    LedgerEntry After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to one GDKP entry, on the entry's stream, with the entry as they left it. It is a reducer
/// because each change records the entry before and after it, folded with the reducers of <see cref="LedgerEntry"/>,
/// and because the ledger's shared void event only counts on a stream that already holds a GDKP entry. It keeps the
/// newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model
/// existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The GDKP entry, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the entry belongs to.</param>
/// <param name="Entry">The GDKP entry as the retained changes left it.</param>
/// <param name="Entries">The retained changes, oldest first.</param>
[ReadModel]
public record GdkpCashHistory(LedgerEntryId Id, WorkspaceId WorkspaceId, LedgerEntry Entry, GdkpCashEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    /// <summary>The part of the stream every GDKP change writes, as the stream journal named it.</summary>
    internal const string Part = "gdkp";

    static readonly string[] _touches = [Part];

    public static GdkpCashHistory? Reduce(GdkpCashRecorded recorded, GdkpCashHistory? current, EventContext context) =>
        Record(current, RecentChangeKind.GdkpCashRecorded, LedgerEntry.Reduce(recorded, current?.Entry, context), context);

    public static GdkpCashHistory? Reduce(GdkpCashRevised revised, GdkpCashHistory? current, EventContext context) =>
        Record(current, RecentChangeKind.GdkpCashRevised, LedgerEntry.Reduce(revised, current?.Entry), context);

    // The ledger's shared void event only matters here if the stream has a GDKP entry.
    public static GdkpCashHistory? Reduce(LedgerEntryVoided voided, GdkpCashHistory? current, EventContext context) =>
        Record(current, RecentChangeKind.GdkpCashVoided, LedgerEntry.Reduce(voided, current?.Entry), context);

    public static GdkpCashHistory? Reduce(GdkpCashUnvoided unvoided, GdkpCashHistory? current, EventContext context) =>
        Record(current, RecentChangeKind.GdkpCashUnvoided, LedgerEntry.Reduce(unvoided, current?.Entry), context);

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static GdkpCashHistory? Reduce(StreamChangeUndone undone, GdkpCashHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static GdkpCashHistory? Reduce(WorkspaceItemRemoved removed, GdkpCashHistory? current) => null;
    public static GdkpCashHistory? Reduce(LedgerEntryRemovedWithWorkspace removed, GdkpCashHistory? current) => null;

    internal GdkpCashEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one compensating event as the append will, for the later members of an undo group. <paramref name="id"/>
    /// stands in for the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">When the event is appended.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal GdkpCashHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        GdkpCashRevised revised => Record(this, RecentChangeKind.GdkpCashRevised, LedgerEntry.Reduce(revised, Entry), id, at, null, null) ?? this,
        LedgerEntryVoided voided => Record(this, RecentChangeKind.GdkpCashVoided, LedgerEntry.Reduce(voided, Entry), id, at, null, null) ?? this,
        GdkpCashUnvoided unvoided => Record(this, RecentChangeKind.GdkpCashUnvoided, LedgerEntry.Reduce(unvoided, Entry), id, at, null, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal GdkpCashHistory Undo(long changeId, long markerSequence) => this with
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
    /// Whether the change can be undone at an instant, by the rules of the stream journal: not already undone, not an
    /// undo's own entry or a restored entry, within the undo window, not followed by a later change to the entry, and
    /// the entry still as the change left it.
    /// </summary>
    /// <param name="change">The change.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(GdkpCashEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;

        // Restoring a voided entry has no exact inverse, like every entry an undo creates.
        if (change.UndoOf is not null || change.Kind == RecentChangeKind.GdkpCashUnvoided) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })) return UndoAvailability.Superseded;

        // The undo itself still checks the entry it reads under protection; this only keeps the list from offering a stale undo.
        return Entry == change.After ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    /// <summary>Gets the retained changes as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, GdkpCashChangeSource.KeyOf(entry.Kind), entry.After.CharacterId, entry.After.Description, null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), entry.Kind, entry.CorrelationId, entry.BulkGroupId, WorkspaceId,
            Refusals: RecentChangeRefusals.Coded, Touches: _touches));
    }

    static GdkpCashHistory? Record(GdkpCashHistory? current, RecentChangeKind kind, LedgerEntry? after, EventContext context) =>
        Record(current, kind, after, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // An event that leaves the entry as it was, or finds no GDKP entry, is not a change.
    static GdkpCashHistory? Record(
        GdkpCashHistory? current, RecentChangeKind kind, LedgerEntry? after, long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        if (after is null || after == current?.Entry) return current;

        return new(current?.Id ?? after.Id, current?.WorkspaceId ?? after.WorkspaceId, after,
        [
            .. (current?.Entries ?? []).Append(new GdkpCashEntry(
                entryId, at, kind, current?.Entry, after, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
