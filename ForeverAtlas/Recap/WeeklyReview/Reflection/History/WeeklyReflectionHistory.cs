using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Recap.WeeklyReview.Reflection.History;

/// <summary>
/// One retained change of a week's reflection. <see cref="Id"/> is the sequence number of the event that made it, as
/// for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="WeekStart">The Monday of the week the reflection is for.</param>
/// <param name="Before">The reflection before the change, when there was one.</param>
/// <param name="After">The reflection after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
public record WeeklyReflectionEntry(
    long Id,
    DateTimeOffset At,
    string WeekStart,
    WeeklyReflection? Before,
    WeeklyReflection? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null)
{
    /// <summary>The part of the workspace journal the change writes; a later change of the same week makes it stale.</summary>
    internal string Touches => $"weekly-reflection:{WeekStart}";
}

/// <summary>
/// The latest changes of the weekly reflections on the workspace stream, with the reflections they left. It is a
/// reducer, like the workspace journal it replaces for these rows, because each entry records the reflection before the
/// change and a save that changes nothing records no entry. It keeps the newest <see cref="MaximumEntries"/> entries and
/// starts from the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Reflections">The reflections as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record WeeklyReflectionHistory(WorkspaceId Id, WeeklyReflectionBook? Reflections, WeeklyReflectionEntry[] Entries)
{
    /// <summary>Entries kept, as many as the workspace journal keeps across all its kinds.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static WeeklyReflectionHistory Reduce(WeeklyReflectionSaved saved, WeeklyReflectionHistory? current, EventContext context)
    {
        var state = current ?? new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), null, []);
        return state.Record(saved, context, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context));
    }

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers of other slices' changes name changes this model does not hold and find no such entry beside them.
    public static WeeklyReflectionHistory? Reduce(ChangeUndone undone, WeeklyReflectionHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its stream; the changes recorded on it go with it.
    public static WeeklyReflectionHistory? Reduce(WorkspaceDeleted deleted, WeeklyReflectionHistory? current) => null;

    internal WeeklyReflectionEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history after the event.</returns>
    internal WeeklyReflectionHistory After(object appended, long id, DateTimeOffset at) => appended is WeeklyReflectionSaved saved
        ? Record(saved, EventContext.EmptyWithEventSourceId(Id), id, at, null)
        : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change and not yet the result of an undo. The compensation is always appended immediately before its marker, and
    /// it is tagged even when adding it pushed the undone entry out.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal WeeklyReflectionHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : entry.Id == markerSequence - 1 && entry.Id > changeId && entry.UndoOf is null ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the rules of the workspace journal: not already undone, not an
    /// undo's own entry, within the undo window, not followed by a later change of the same week, and the week still as
    /// the change left it, with room to write a cleared week back.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(WeeklyReflectionEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && Supersedes(later, change))) return UndoAvailability.Superseded;

        // The undo itself still checks the reflections it reads under protection; this only keeps the list from offering a stale undo.
        return IsAsLeft(change) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    static bool Supersedes(WeeklyReflectionEntry later, WeeklyReflectionEntry change) =>
        later is { Undone: false, UndoOf: null } && later.WeekStart == change.WeekStart;

    bool IsAsLeft(WeeklyReflectionEntry change) =>
        Reflections?.Find(change.WeekStart) == change.After &&
        (change.After is not null || Reflections?.Weeks.Length < WeeklyReflectionBook.MaximumWeeks);

    // The label is the week, as the workspace journal labelled the row.
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, WeeklyReflectionChangeSource.Changed,
            null, entry.WeekStart, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            RecentChangeKind.WeeklyReflectionChanged, entry.CorrelationId, Workspace: Id,
            Refusals: RecentChangeRefusals.Coded, Touches: [entry.Touches]));
    }

    // A save that leaves the week as it was is not a change, as in the workspace journal.
    WeeklyReflectionHistory Record(WeeklyReflectionSaved saved, EventContext context, long entryId, DateTimeOffset at, Guid? correlationId)
    {
        var week = saved.Reflection.WeekStart;
        var before = Reflections?.Find(week);
        var reflections = WeeklyReflectionBook.Reduce(saved, Reflections, context);
        var after = reflections.Find(week);
        return before == after
            ? this
            : this with
            {
                Reflections = reflections,
                Entries = [.. Entries.Append(new WeeklyReflectionEntry(entryId, at, week, before, after, CorrelationId: correlationId)).TakeLast(MaximumEntries)]
            };
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
