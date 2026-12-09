using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Advancing;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Reassigning;
using ForeverAtlas.Agenda.Reminders.Recurring;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Reminders.History;

/// <summary>
/// One retained change to a reminder. <see cref="Id"/> is the sequence number of the event that made it, as for every
/// other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Change">The stable key of the kind of change.</param>
/// <param name="Before">The reminder before the change, when there was one.</param>
/// <param name="Label">The text of the reminder the change involves.</param>
/// <param name="OwnerId">The character the reminder is for, when it is for one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record ReminderEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKey Change,
    Reminder? Before,
    string? Label,
    CharacterId? OwnerId,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to one reminder, with the reminder as they left it. Like the stream journal it replaces for these
/// rows, it is a reducer: each entry records the reminder before the change, and an event that changes nothing leaves
/// no entry. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored
/// before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The reminder, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the reminder was created in.</param>
/// <param name="Current">The reminder as the entries left it; none once its creation is undone.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record ReminderHistory(ReminderId Id, WorkspaceId? WorkspaceId, Reminder? Current, ReminderEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static ReminderHistory? Reduce(ReminderCreated created, ReminderHistory? current, EventContext context) =>
        Changed(current, context, created.WorkspaceId, ReminderChangeSource.Created, reminder => Reminder.Reduce(created, reminder, context));

    public static ReminderHistory? Reduce(RecurringReminderCreated created, ReminderHistory? current, EventContext context) =>
        Changed(current, context, created.WorkspaceId, ReminderChangeSource.Created, reminder => Reminder.Reduce(created, reminder, context));

    public static ReminderHistory? Reduce(ReminderSnoozed snoozed, ReminderHistory? current, EventContext context) =>
        Changed(current, context, null, ReminderChangeSource.Snoozed, reminder => Reminder.Reduce(snoozed, reminder));

    public static ReminderHistory? Reduce(ReminderOccurrenceAdvanced advanced, ReminderHistory? current, EventContext context) =>
        Changed(current, context, null, ReminderChangeSource.Advanced, reminder => Reminder.Reduce(advanced, reminder));

    public static ReminderHistory? Reduce(ReminderCompleted completed, ReminderHistory? current, EventContext context) =>
        Changed(current, context, null, ReminderChangeSource.Completed, reminder => Reminder.Reduce(completed, reminder, context));

    public static ReminderHistory? Reduce(ReminderCharacterChanged changed, ReminderHistory? current, EventContext context) =>
        Changed(current, context, null, ReminderChangeSource.CharacterChanged, reminder => Reminder.Reduce(changed, reminder));

    public static ReminderHistory? Reduce(ReminderCreationUndone undone, ReminderHistory? current, EventContext context) =>
        Changed(current, context, null, ReminderChangeSource.Removed, reminder => Reminder.Reduce(undone, reminder));

    public static ReminderHistory? Reduce(ReminderChangeUndone undone, ReminderHistory? current, EventContext context) =>
        Changed(current, context, null, ReminderChangeSource.PutBack, reminder => Reminder.Reduce(undone, reminder));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers on other streams name changes this model does not hold and find no history here.
    public static ReminderHistory? Reduce(StreamChangeUndone undone, ReminderHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static ReminderHistory? Reduce(WorkspaceItemRemoved removed, ReminderHistory? current) => null;
    public static ReminderHistory? Reduce(ReminderRemovedWithWorkspace removed, ReminderHistory? current) => null;

    internal ReminderEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one compensating event as the append will, for the later members of an undo group. <paramref name="id"/>
    /// stands in for the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal ReminderHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        ReminderCharacterChanged changed =>
            Fold(this, Id, null, ReminderChangeSource.CharacterChanged, reminder => Reminder.Reduce(changed, reminder), id, at, null, null) ?? this,
        ReminderCreationUndone undone =>
            Fold(this, Id, null, ReminderChangeSource.Removed, reminder => Reminder.Reduce(undone, reminder), id, at, null, null) ?? this,
        ReminderChangeUndone undone =>
            Fold(this, Id, null, ReminderChangeSource.PutBack, reminder => Reminder.Reduce(undone, reminder), id, at, null, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal ReminderHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the reminder.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(ReminderEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || !ReminderChangeSource.HasInverse(change.Change)) return UndoAvailability.NotSupported;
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
            stream, entry.Id, entry.At, entry.Change, entry.OwnerId, entry.Label, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), ReminderChangeSource.LegacyKindOf(entry.Change), entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static ReminderHistory? Changed(
        ReminderHistory? current, EventContext context, WorkspaceId? workspace, RecentChangeKey change, Func<Reminder?, Reminder?> apply) =>
        Fold(current, new ReminderId(Guid.Parse(context.EventSourceId.Value)), workspace, change, apply,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    static ReminderHistory? Fold(
        ReminderHistory? current, ReminderId id, WorkspaceId? workspace, RecentChangeKey change, Func<Reminder?, Reminder?> apply,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var state = current ?? new(id, workspace, null, []);
        if (state.WorkspaceId is null && workspace is not null) state = state with { WorkspaceId = workspace };

        var before = state.Current;
        var after = apply(before);

        // An event that changes nothing leaves a stream without a history without one.
        if (after == before) return current is null ? null : state;

        var shown = after ?? before;
        return state with
        {
            Current = after,
            Entries =
            [
                .. state.Entries.Append(new ReminderEntry(
                    entryId, at, change, before, shown?.Text, shown?.CharacterId, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]
        };
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
