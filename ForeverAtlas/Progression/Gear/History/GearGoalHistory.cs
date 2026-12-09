using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.GoalClosing;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.History;

/// <summary>
/// One retained gear goal change on a character's stream. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Slot">The equipment slot whose goals changed.</param>
/// <param name="Before">The slot's goals before the change.</param>
/// <param name="After">The slot's goals after the change.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record GearGoalEntry(
    long Id,
    DateTimeOffset At,
    GearSlot Slot,
    GearGoal[] Before,
    GearGoal[] After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the item the row is about: the newest goal the change left in the slot, or the newest it took away.</summary>
    internal ItemKey? Item => After.LastOrDefault()?.Item ?? Before.LastOrDefault()?.Item;
}

/// <summary>
/// The latest gear goal changes on a character's stream, with the goals they left. It is a reducer, like the stream
/// journal it replaces for these rows, because each entry records the slot's goals before the change and an event that
/// leaves them as they were records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts from
/// the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="Goals">The goals as the goal facts left them; target builds are not folded here.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record GearGoalHistory(CharacterId Id, CharacterGearPlan? Goals, GearGoalEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static GearGoalHistory? Reduce(GearUpgradeGoalSet set, GearGoalHistory? current, EventContext context) =>
        Changed(current, context, set.Slot, CharacterGearPlan.Reduce(set, current?.Goals, context));

    public static GearGoalHistory? Reduce(GearUpgradeGoalClosed closed, GearGoalHistory? current, EventContext context) =>
        Changed(current, context, closed.Slot, CharacterGearPlan.Reduce(closed, current?.Goals, context));

    public static GearGoalHistory? Reduce(GearGoalSlotRestored restored, GearGoalHistory? current, EventContext context) =>
        Changed(current, context, restored.Slot, CharacterGearPlan.Reduce(restored, current?.Goals, context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static GearGoalHistory? Reduce(StreamChangeUndone undone, GearGoalHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static GearGoalHistory? Reduce(WorkspaceItemRemoved removed, GearGoalHistory? current) => null;
    public static GearGoalHistory? Reduce(CharacterRemovedWithWorkspace removed, GearGoalHistory? current) => null;

    internal static IEnumerable<GearGoal> GoalsFor(CharacterGearPlan? plan, int slot) =>
        plan?.Goals.Where(goal => goal.Slot == slot) ?? [];

    internal GearGoalEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal GearGoalHistory After(object appended, long id, DateTimeOffset at) =>
        appended is GearGoalSlotRestored restored
            ? Record(this, Id, restored.Slot, CharacterGearPlan.Reduce(restored, Goals, EventContext.EmptyWithEventSourceId(Id)), id, at, null, null) ?? this
            : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal GearGoalHistory Undo(long changeId, long markerSequence) => this with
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
    /// undone, not an undo's own entry, within the undo window, and not followed by a later change to the same slot's goals.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(GearGoalEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Slot == change.Slot)
            ? UndoAvailability.Superseded : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists. The stream is placed by the character.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, GearGoalChangeSource.Changed,
            Id, null, entry.Item, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            RecentChangeKind.GearGoalChanged, entry.CorrelationId, entry.BulkGroupId));
    }

    static GearGoalHistory? Changed(GearGoalHistory? current, EventContext context, int slot, CharacterGearPlan goals) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), slot, goals,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // An event that leaves the slot's goals as they were records nothing, and keeps the goals the history already had.
    static GearGoalHistory? Record(
        GearGoalHistory? current, CharacterId character, int slot, CharacterGearPlan goals,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var before = GoalsFor(current?.Goals, slot).ToArray();
        var after = GoalsFor(goals, slot).ToArray();
        return before.SequenceEqual(after) ? current : new(character, goals,
        [
            .. (current?.Entries ?? []).Append(new GearGoalEntry(
                entryId, at, new(slot), before, after, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
