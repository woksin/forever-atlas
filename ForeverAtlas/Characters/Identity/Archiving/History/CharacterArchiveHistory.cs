using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Identity.Archiving.History;

/// <summary>
/// One retained archiving or restoring of a character. <see cref="Id"/> is the sequence number of the event that made
/// it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Archived">Whether the change archived the character; otherwise it restored it.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record CharacterArchiveEntry(
    long Id,
    DateTimeOffset At,
    bool Archived,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest archivings and restorings on a character's stream. It is a reducer, like the stream journal it replaces
/// for these rows, because an event that leaves the character as it was records nothing. It keeps the newest
/// <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the first of the events named.</param>
/// <param name="Archived">Whether the character is archived as the entries left it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record CharacterArchiveHistory(CharacterId Id, WorkspaceId? WorkspaceId, bool Archived, CharacterArchiveEntry[] Entries)
    : ICharacterChangeHistory<CharacterArchiveHistory>
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    internal const string NotInWorkspace = "That character is no longer in this workspace.";
    internal const string NotArchived = "That character is not archived.";

    public static CharacterArchiveHistory? Reduce(CharacterArchived archived, CharacterArchiveHistory? current, EventContext context) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), archived.WorkspaceId, true, (long)context.SequenceNumber.Value, context.Occurred,
            Correlation(context), BulkEditRecorded.GroupOf(context));

    public static CharacterArchiveHistory? Reduce(CharacterRestored restored, CharacterArchiveHistory? current, EventContext context) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), restored.WorkspaceId, false, (long)context.SequenceNumber.Value, context.Occurred,
            Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static CharacterArchiveHistory? Reduce(StreamChangeUndone undone, CharacterArchiveHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static CharacterArchiveHistory? Reduce(WorkspaceItemRemoved removed, CharacterArchiveHistory? current) => null;
    public static CharacterArchiveHistory? Reduce(CharacterRemovedWithWorkspace removed, CharacterArchiveHistory? current) => null;

    /// <inheritdoc/>
    IEnumerable<ContributedChange> ICharacterChangeHistory<CharacterArchiveHistory>.ToChanges() => ToChanges();

    /// <inheritdoc/>
    (object? Compensation, RecentChangeRefusal? Refusal) ICharacterChangeHistory<CharacterArchiveHistory>.DecideUndo(
        long changeId, WorkspaceId workspace, CharacterDetail? character) => DecideUndo(changeId, workspace, character);

    /// <inheritdoc/>
    CharacterArchiveHistory ICharacterChangeHistory<CharacterArchiveHistory>.After(object appended, long id, DateTimeOffset at) => After(appended, id, at);

    /// <inheritdoc/>
    CharacterArchiveHistory ICharacterChangeHistory<CharacterArchiveHistory>.Undo(long changeId, long markerSequence) => Undo(changeId, markerSequence);

    internal CharacterArchiveHistory After(object appended, long id, DateTimeOffset at) =>
        appended is CharacterRestored restored ? Record(this, Id, restored.WorkspaceId, false, id, at, null, null) ?? this : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal CharacterArchiveHistory Undo(long changeId, long markerSequence) => this with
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
    /// Whether the entry can be undone at an instant, by the rules of every stream journal. Restoring has no exact
    /// inverse, because the time of the earlier archiving cannot be written back, and neither has an undo's own entry.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(CharacterArchiveEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || !change.Archived) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, entry.Archived ? CharacterArchiveChangeSource.Archived : CharacterArchiveChangeSource.Restored, Id, null, null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.Archived ? RecentChangeKind.CharacterArchived : RecentChangeKind.CharacterRestored,
            entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    /// <summary>Decides the undo of an archiving as restoring by hand is decided: only an archived character of the workspace is restored.</summary>
    /// <param name="changeId">The change.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal (object? Compensation, RecentChangeRefusal? Refusal) DecideUndo(long changeId, WorkspaceId workspace, CharacterDetail? character)
    {
        if (!Entries.Any(entry => entry.Id == changeId && entry.Archived)) return (null, CharacterChangeRefusals.StateChanged);
        if (character is null || character.WorkspaceId != workspace) return (null, new(NotInWorkspace));
        if (character.ArchivedAt is null) return (null, new(NotArchived));

        return (new CharacterRestored(workspace), null);
    }

    static CharacterArchiveHistory? Record(
        CharacterArchiveHistory? current, CharacterId character, WorkspaceId workspace, bool archived, long entryId, DateTimeOffset at,
        Guid? correlationId, Guid? bulkGroupId)
    {
        if ((current?.Archived ?? false) == archived)
            return current is { WorkspaceId: null } ? current with { WorkspaceId = workspace } : current;

        return new(character, current?.WorkspaceId ?? workspace, archived,
        [
            .. (current?.Entries ?? []).Append(new CharacterArchiveEntry(
                entryId, at, archived, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
