using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Roster.Roles.History;

/// <summary>
/// One retained change of a character's roles. <see cref="Id"/> is the sequence number of the event that made it, as
/// for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Before">The roles before the change.</param>
/// <param name="After">The roles the change left.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record CharacterRolesEntry(
    long Id,
    DateTimeOffset At,
    CharacterRole[] Before,
    CharacterRole[] After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest role changes on a character's stream, with the roles they left. It is a reducer, like the stream journal
/// it replaces for these rows, because each entry records the roles before the change and an event that leaves the
/// roles as they were records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the
/// first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="Roles">The roles as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record CharacterRolesHistory(CharacterId Id, CharacterRole[] Roles, CharacterRolesEntry[] Entries) : ICharacterChangeHistory<CharacterRolesHistory>
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    internal const string RolesChanged = "The roles of that character are no longer as this change left them.";

    public static CharacterRolesHistory? Reduce(CharacterRolesSet set, CharacterRolesHistory? current, EventContext context) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), set.Roles, (long)context.SequenceNumber.Value, context.Occurred,
            Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static CharacterRolesHistory? Reduce(StreamChangeUndone undone, CharacterRolesHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static CharacterRolesHistory? Reduce(WorkspaceItemRemoved removed, CharacterRolesHistory? current) => null;
    public static CharacterRolesHistory? Reduce(CharacterRemovedWithWorkspace removed, CharacterRolesHistory? current) => null;

    /// <inheritdoc/>
    IEnumerable<ContributedChange> ICharacterChangeHistory<CharacterRolesHistory>.ToChanges() => ToChanges();

    /// <inheritdoc/>
    (object? Compensation, RecentChangeRefusal? Refusal) ICharacterChangeHistory<CharacterRolesHistory>.DecideUndo(
        long changeId, WorkspaceId workspace, CharacterDetail? character) => DecideUndo(changeId, workspace, character);

    /// <inheritdoc/>
    CharacterRolesHistory ICharacterChangeHistory<CharacterRolesHistory>.After(object appended, long id, DateTimeOffset at) => After(appended, id, at);

    /// <inheritdoc/>
    CharacterRolesHistory ICharacterChangeHistory<CharacterRolesHistory>.Undo(long changeId, long markerSequence) => Undo(changeId, markerSequence);

    internal CharacterRolesHistory After(object appended, long id, DateTimeOffset at) =>
        appended is CharacterRolesSet set ? Record(this, Id, set.Roles, id, at, null, null) ?? this : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal CharacterRolesHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the roles.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(CharacterRolesEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    // The roles' events do not name the workspace; the list places the stream by the character, as it did the journal.
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, CharacterRolesChangeSource.Set, Id, null, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), RecentChangeKind.CharacterRolesSet, entry.CorrelationId, entry.BulkGroupId));
    }

    /// <summary>
    /// Decides the undo of a role change as setting roles by hand is decided: only an active character of the workspace
    /// has roles to set, and only while its roles are those this history left.
    /// </summary>
    /// <param name="changeId">The change.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal (object? Compensation, RecentChangeRefusal? Refusal) DecideUndo(long changeId, WorkspaceId workspace, CharacterDetail? character)
    {
        if (Entries.FirstOrDefault(entry => entry.Id == changeId) is not { } change) return (null, CharacterChangeRefusals.StateChanged);
        if (!CharacterChangeRefusals.IsActive(character, workspace)) return (null, CharacterChangeRefusals.Retired);
        if (!(character!.Roles ?? []).SequenceEqual(Roles)) return (null, new(RolesChanged));

        return (new CharacterRolesSet(change.Before), null);
    }

    static CharacterRolesHistory? Record(
        CharacterRolesHistory? current, CharacterId character, CharacterRole[] roles, long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var before = current?.Roles ?? [];
        return before.SequenceEqual(roles) ? current : new(character, roles,
        [
            .. (current?.Entries ?? []).Append(new CharacterRolesEntry(
                entryId, at, before, roles, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
