using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.WeaponSkills.Tracking.History;

/// <summary>
/// One retained change of the weapon type a character tracks. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes. The weapon type is the trainer service name the event carries.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Before">The tracked weapon type before the change, when one was tracked.</param>
/// <param name="After">The tracked weapon type the change left, when one is tracked.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record TrackedWeaponTypeEntry(
    long Id,
    DateTimeOffset At,
    string? Before,
    string? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes of the tracked weapon type on a character's stream, with the type they left. It is a reducer, like
/// the stream journal it replaces for these rows, because each entry records the type before the change and an event
/// that leaves the type as it was records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts
/// from the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="WeaponType">The tracked weapon type as the entries left it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record TrackedWeaponTypeHistory(CharacterId Id, string? WeaponType, TrackedWeaponTypeEntry[] Entries) : ICharacterChangeHistory<TrackedWeaponTypeHistory>
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    internal const string WeaponTypeChanged = "The tracked weapon type is no longer as this change left it.";

    public static TrackedWeaponTypeHistory? Reduce(TrackedWeaponTypeSet set, TrackedWeaponTypeHistory? current, EventContext context) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), set.WeaponType, (long)context.SequenceNumber.Value, context.Occurred,
            Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static TrackedWeaponTypeHistory? Reduce(StreamChangeUndone undone, TrackedWeaponTypeHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static TrackedWeaponTypeHistory? Reduce(WorkspaceItemRemoved removed, TrackedWeaponTypeHistory? current) => null;
    public static TrackedWeaponTypeHistory? Reduce(CharacterRemovedWithWorkspace removed, TrackedWeaponTypeHistory? current) => null;

    /// <inheritdoc/>
    IEnumerable<ContributedChange> ICharacterChangeHistory<TrackedWeaponTypeHistory>.ToChanges() => ToChanges();

    /// <inheritdoc/>
    (object? Compensation, RecentChangeRefusal? Refusal) ICharacterChangeHistory<TrackedWeaponTypeHistory>.DecideUndo(
        long changeId, WorkspaceId workspace, CharacterDetail? character) => DecideUndo(changeId, workspace, character);

    /// <inheritdoc/>
    TrackedWeaponTypeHistory ICharacterChangeHistory<TrackedWeaponTypeHistory>.After(object appended, long id, DateTimeOffset at) => After(appended, id, at);

    /// <inheritdoc/>
    TrackedWeaponTypeHistory ICharacterChangeHistory<TrackedWeaponTypeHistory>.Undo(long changeId, long markerSequence) => Undo(changeId, markerSequence);

    internal TrackedWeaponTypeHistory After(object appended, long id, DateTimeOffset at) =>
        appended is TrackedWeaponTypeSet set ? Record(this, Id, set.WeaponType, id, at, null, null) ?? this : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal TrackedWeaponTypeHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change of the tracked type.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(TrackedWeaponTypeEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    // The event does not name the workspace; the list places the stream by the character, as it did the journal.
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, TrackedWeaponTypeChangeSource.Changed, Id, null, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), RecentChangeKind.TrackedWeaponTypeChanged, entry.CorrelationId, entry.BulkGroupId));
    }

    /// <summary>
    /// Decides the undo of a tracked weapon type change as tracking by hand is decided: only for an active character of
    /// the workspace, and only while it tracks the type this history left.
    /// </summary>
    /// <param name="changeId">The change.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal (object? Compensation, RecentChangeRefusal? Refusal) DecideUndo(long changeId, WorkspaceId workspace, CharacterDetail? character)
    {
        if (Entries.FirstOrDefault(entry => entry.Id == changeId) is not { } change) return (null, CharacterChangeRefusals.StateChanged);
        if (!CharacterChangeRefusals.IsActive(character, workspace)) return (null, CharacterChangeRefusals.Retired);
        if (character!.TrackedWeaponType != WeaponType) return (null, new(WeaponTypeChanged));

        return (new TrackedWeaponTypeSet(change.Before), null);
    }

    static TrackedWeaponTypeHistory? Record(
        TrackedWeaponTypeHistory? current, CharacterId character, string? weaponType, long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId) =>
        current?.WeaponType == weaponType ? current : new(character, weaponType,
        [
            .. (current?.Entries ?? []).Append(new TrackedWeaponTypeEntry(
                entryId, at, current?.WeaponType, weaponType, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
