using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Professions.Specializations.History;

/// <summary>
/// One retained specialization note change on a character's stream. <see cref="Id"/> is the sequence number of the
/// event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Profession">The profession the note is for.</param>
/// <param name="Before">The note before the change, when there was one.</param>
/// <param name="After">The note after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record SpecializationEntry(
    long Id,
    DateTimeOffset At,
    ProfessionKey Profession,
    ProfessionSpecialization? Before,
    ProfessionSpecialization? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest specialization note changes on a character's stream, with the notes they left. It is a reducer, like the
/// stream journal it replaces for these rows, because each entry records the note before the change and an event that
/// leaves the note as it was records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts from
/// the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the first retained fact named.</param>
/// <param name="Notes">The notes as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record SpecializationHistory(CharacterId Id, WorkspaceId WorkspaceId, CharacterSpecializations? Notes, SpecializationEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static SpecializationHistory? Reduce(ProfessionSpecializationRecorded recorded, SpecializationHistory? current, EventContext context) =>
        Changed(current, context, recorded.WorkspaceId, recorded.Entry.ProfessionKey,
            CharacterSpecializations.Reduce(recorded, current?.Notes, context));

    public static SpecializationHistory? Reduce(ProfessionSpecializationCleared cleared, SpecializationHistory? current, EventContext context) =>
        Changed(current, context, cleared.WorkspaceId, cleared.ProfessionKey, CharacterSpecializations.Reduce(cleared, current?.Notes));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static SpecializationHistory? Reduce(StreamChangeUndone undone, SpecializationHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static SpecializationHistory? Reduce(WorkspaceItemRemoved removed, SpecializationHistory? current) => null;
    public static SpecializationHistory? Reduce(CharacterRemovedWithWorkspace removed, SpecializationHistory? current) => null;

    internal SpecializationEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal SpecializationHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        ProfessionSpecializationRecorded recorded => Record(this, Id, recorded.WorkspaceId, recorded.Entry.ProfessionKey,
            CharacterSpecializations.Reduce(recorded, Notes, EventContext.EmptyWithEventSourceId(Id)), id, at, null, null) ?? this,
        ProfessionSpecializationCleared cleared => Record(this, Id, cleared.WorkspaceId, cleared.ProfessionKey,
            CharacterSpecializations.Reduce(cleared, Notes), id, at, null, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal SpecializationHistory Undo(long changeId, long markerSequence) => this with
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
    /// Whether the entry can be undone at an instant, by the rules of the stream journal for these rows: not already
    /// undone, not an undo's own entry, within the undo window, and not followed by a later change to the same profession's note.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(SpecializationEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Profession == change.Profession)
            ? UndoAvailability.Superseded : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? SpecializationChangeSource.Cleared : SpecializationChangeSource.Recorded,
            Id, entry.Profession.Value, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.ProfessionSpecializationCleared : RecentChangeKind.ProfessionSpecializationRecorded,
            entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static SpecializationHistory? Changed(
        SpecializationHistory? current, EventContext context, WorkspaceId workspace, string professionKey, CharacterSpecializations? notes) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), workspace, professionKey, notes,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // An event that leaves the profession's note as it was records nothing, and keeps the notes the history already had.
    static SpecializationHistory? Record(
        SpecializationHistory? current, CharacterId character, WorkspaceId workspace, string professionKey, CharacterSpecializations? notes,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var before = current?.Notes?.Find(professionKey);
        var after = notes?.Find(professionKey);
        return before == after ? current : new(character, current?.WorkspaceId ?? workspace, notes,
        [
            .. (current?.Entries ?? []).Append(new SpecializationEntry(
                entryId, at, new(professionKey), before, after, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
