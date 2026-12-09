using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.RosterPlan.History;

/// <summary>
/// One retained roster plan change on a character's stream. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Before">The plan before the change, when one had been entered.</param>
/// <param name="After">The plan the change left.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record RosterPlanEntry(
    long Id,
    DateTimeOffset At,
    RosterPlan? Before,
    RosterPlan After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest roster plan changes on a character's stream, with the plan they left. It is a reducer, like the stream
/// journal it replaces for these rows, because each entry records the plan before the change and an event that leaves
/// the plan as it was records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the
/// first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the first retained fact named.</param>
/// <param name="Plan">The plan as the entries left it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record RosterPlanHistory(CharacterId Id, WorkspaceId WorkspaceId, RosterPlan? Plan, RosterPlanEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static RosterPlanHistory? Reduce(RosterPlanSet set, RosterPlanHistory? current, EventContext context) =>
        Changed(current, context, set.WorkspaceId, set.Plan);

    public static RosterPlanHistory? Reduce(RosterPlanRestored restored, RosterPlanHistory? current, EventContext context) =>
        Changed(current, context, restored.WorkspaceId, restored.Plan);

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static RosterPlanHistory? Reduce(StreamChangeUndone undone, RosterPlanHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static RosterPlanHistory? Reduce(WorkspaceItemRemoved removed, RosterPlanHistory? current) => null;
    public static RosterPlanHistory? Reduce(CharacterRemovedWithWorkspace removed, RosterPlanHistory? current) => null;

    internal RosterPlanEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal RosterPlanHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        RosterPlanSet set => Record(this, Id, set.WorkspaceId, set.Plan, id, at, null, null) ?? this,
        RosterPlanRestored restored => Record(this, Id, restored.WorkspaceId, restored.Plan, id, at, null, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal RosterPlanHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the plan.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(RosterPlanEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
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
            stream, entry.Id, entry.At,
            entry.After.IsEmpty ? RosterPlanChangeSource.Cleared : RosterPlanChangeSource.Set,
            Id, null, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After.IsEmpty ? RecentChangeKind.RosterPlanCleared : RecentChangeKind.RosterPlanSet,
            entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static RosterPlanHistory? Changed(RosterPlanHistory? current, EventContext context, WorkspaceId workspace, RosterPlan plan) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), workspace, plan,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // A plan that is the one already there records nothing, and a first plan that is empty leaves no history at all.
    static RosterPlanHistory? Record(
        RosterPlanHistory? current, CharacterId character, WorkspaceId workspace, RosterPlan plan,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId) =>
        plan.SameAs(current?.Plan) ? current : new(character, current?.WorkspaceId ?? workspace, plan,
        [
            .. (current?.Entries ?? []).Append(new RosterPlanEntry(
                entryId, at, current?.Plan, plan, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
