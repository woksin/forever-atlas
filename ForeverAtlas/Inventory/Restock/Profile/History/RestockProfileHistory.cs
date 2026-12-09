using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.Profile.History;

/// <summary>A character's restock profile as a change left it: its targets and when they were saved.</summary>
/// <param name="CharacterId">The character the profile is for.</param>
/// <param name="Items">The targets.</param>
/// <param name="SavedAt">When the targets were saved.</param>
public record SavedRestockProfile(CharacterId CharacterId, RestockTarget[] Items, DateTimeOffset SavedAt);

/// <summary>
/// One retained change to a restock profile. <see cref="Id"/> is the sequence number of the event that made it, as for
/// every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Change">The stable key of the kind of change.</param>
/// <param name="CharacterId">The character whose profile changed.</param>
/// <param name="Before">The profile before the change; none when the character had no profile.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record RestockProfileEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKey Change,
    CharacterId CharacterId,
    SavedRestockProfile? Before,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to one character's restock profile, with the profile as they left it. Like the stream journal it
/// replaces for these rows, it is a reducer: each entry records the profile before the change. Saving the same targets
/// again still moves the save time the player sees, so every save is an entry. It keeps the newest
/// <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The profile, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the profile is in.</param>
/// <param name="Current">The profile as the entries left it; none when an undo removed it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record RestockProfileHistory(RestockProfileId Id, WorkspaceId? WorkspaceId, SavedRestockProfile? Current, RestockProfileEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static RestockProfileHistory Reduce(RestockProfileSaved saved, RestockProfileHistory? current, EventContext context) =>
        Fold(current, IdOf(context), saved.WorkspaceId, RestockProfileChangeSource.Saved, saved.CharacterId,
            new(saved.CharacterId, saved.Items, context.Occurred),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static RestockProfileHistory Reduce(RestockProfileSaveUndone undone, RestockProfileHistory? current, EventContext context) =>
        Fold(current, IdOf(context), undone.WorkspaceId, RestockProfileChangeSource.PutBack, undone.CharacterId, PutBack(undone),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers on other streams name changes this model does not hold and find no history here.
    public static RestockProfileHistory? Reduce(StreamChangeUndone undone, RestockProfileHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static RestockProfileHistory? Reduce(WorkspaceItemRemoved removed, RestockProfileHistory? current) => null;
    public static RestockProfileHistory? Reduce(RestockProfileRemovedWithWorkspace removed, RestockProfileHistory? current) => null;

    internal RestockProfileEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one compensating event as the append will, for the later members of an undo group. <paramref name="id"/>
    /// stands in for the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal RestockProfileHistory After(object appended, long id, DateTimeOffset at) => appended is RestockProfileSaveUndone undone
        ? Fold(this, Id, undone.WorkspaceId, RestockProfileChangeSource.PutBack, undone.CharacterId, PutBack(undone), id, at, null, null)
        : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal RestockProfileHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry or a profile put back, within the undo window, and not followed by a later change to the profile.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(RestockProfileEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || change.Change != RestockProfileChangeSource.Saved) return UndoAvailability.NotSupported;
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
            stream, entry.Id, entry.At, entry.Change, entry.CharacterId, null, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), RestockProfileChangeSource.LegacyKindOf(entry.Change), entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    // A missing save time means the character had no profile before, and the profile is removed.
    static SavedRestockProfile? PutBack(RestockProfileSaveUndone undone) =>
        undone.SavedAt is { } savedAt ? new(undone.CharacterId, undone.Items, savedAt) : null;

    static RestockProfileHistory Fold(
        RestockProfileHistory? current, RestockProfileId id, WorkspaceId workspace, RecentChangeKey change, CharacterId character,
        SavedRestockProfile? after, long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var state = current ?? new(id, workspace, null, []);
        if (state.WorkspaceId is null) state = state with { WorkspaceId = workspace };

        return state with
        {
            Current = after,
            Entries =
            [
                .. state.Entries.Append(new RestockProfileEntry(
                    entryId, at, change, character, state.Current, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]
        };
    }

    static RestockProfileId IdOf(EventContext context) => new(Guid.Parse(context.EventSourceId.Value));

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
