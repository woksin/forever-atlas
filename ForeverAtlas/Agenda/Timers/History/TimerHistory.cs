using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Agenda.Timers.Removing;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Timers.History;

/// <summary>
/// One retained change to a timer. <see cref="Id"/> is the sequence number of the event that made it, as for every
/// other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Change">The stable key of the kind of change.</param>
/// <param name="Before">The timer before the change, when there was one.</param>
/// <param name="After">The timer as the change left it.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to.</param>
public record TimerEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKey Change,
    CharacterTimer? Before,
    CharacterTimer After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest listed changes to one timer, with the timer as every change left it. Like the stream journal it replaces
/// for these rows, it is a reducer: only the changes of a reconciliation are listed, each with the timer before it, while
/// every other set or removal still advances <see cref="Current"/> so it makes the listed ones stale. It keeps the newest
/// <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The timer, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace of the timer.</param>
/// <param name="Current">The timer as the last set or removal left it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record TimerHistory(TimerId Id, WorkspaceId? WorkspaceId, CharacterTimer? Current, TimerEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static TimerHistory? Reduce(CharacterTimerSet set, TimerHistory? current, EventContext context) =>
        Changed(current, context, TimerChangeSource.Redated, CharacterTimer.Reduce(set, current?.Current, context));

    public static TimerHistory? Reduce(CharacterTimerRemoved removed, TimerHistory? current, EventContext context) =>
        Changed(current, context, TimerChangeSource.Dismissed, CharacterTimer.Reduce(removed, current?.Current));

    // The compensation of a timer undo is an ordinary set and leaves no entry, so the marker only marks the change.
    // Markers on other streams name changes this model does not hold and find no history here.
    public static TimerHistory? Reduce(StreamChangeUndone undone, TimerHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static TimerHistory? Reduce(WorkspaceItemRemoved removed, TimerHistory? current) => null;
    public static TimerHistory? Reduce(TimerRemovedWithWorkspace removed, TimerHistory? current) => null;

    internal TimerEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>Folds one compensating event as the append will, for the later members of an undo group. It leaves no entry.</summary>
    /// <param name="appended">The event.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal TimerHistory After(object appended, DateTimeOffset at) => appended is CharacterTimerSet set
        ? this with
        {
            Current = new(Current?.Id ?? Id, set.WorkspaceId, set.CharacterId, set.Kind, set.Label, set.SharedGroup, set.ReadyAt, set.Source,
                set.RestoredRecordedAt ?? at)
        }
        : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal TimerHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, not followed by a later listed change, and the timer still as it left it.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(TimerEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null }) || Current != change.After
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, entry.Change, entry.After.CharacterId, entry.After.Label, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), TimerChangeSource.LegacyKindOf(entry.Change), entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static TimerHistory? Changed(TimerHistory? current, EventContext context, RecentChangeKey change, CharacterTimer? after)
    {
        // A timer that was never set by hand has no history until it is.
        if (after is null || (current is null && after.Source != TimerSource.Manual)) return current;

        var state = current ?? new(new TimerId(Guid.Parse(context.EventSourceId.Value)), after.WorkspaceId, null, []);
        if (state.WorkspaceId is null) state = state with { WorkspaceId = after.WorkspaceId };

        // Only reconciliation edits are listed; a later ordinary set or removal still invalidates their inverse.
        if (BulkEditRecorded.GroupOf(context) is not { } group) return state with { Current = after };

        return state with
        {
            Current = after,
            Entries =
            [
                .. state.Entries.Append(new TimerEntry(
                    (long)context.SequenceNumber.Value, context.Occurred, change, state.Current, after,
                    CorrelationId: Correlation(context), BulkGroupId: group)).TakeLast(MaximumEntries)
            ]
        };
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
