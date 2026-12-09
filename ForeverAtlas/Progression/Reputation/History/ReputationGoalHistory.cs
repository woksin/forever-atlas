using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.GoalClosing;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Reputation.History;

/// <summary>
/// One retained reputation goal change on a character's stream. <see cref="Id"/> is the sequence number of the event
/// that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Faction">The faction the goal is for.</param>
/// <param name="Before">The goal before the change, when there was one.</param>
/// <param name="After">The goal after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record ReputationGoalEntry(
    long Id,
    DateTimeOffset At,
    FactionKey Faction,
    ReputationGoal? Before,
    ReputationGoal? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest reputation goal changes on a character's stream, with the goals they left. It is a reducer, like the
/// stream journal it replaces for these rows, because each entry records the goal before the change and an event that
/// leaves the goal as it was records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts from
/// the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="Goals">The goals as the goal facts left them; observed standings are not folded here.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record ReputationGoalHistory(CharacterId Id, ReputationState? Goals, ReputationGoalEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static ReputationGoalHistory? Reduce(ReputationGoalSet set, ReputationGoalHistory? current, EventContext context) =>
        Changed(current, context, set.Faction, ReputationState.Reduce(set, current?.Goals, context));

    public static ReputationGoalHistory? Reduce(ReputationGoalClosed closed, ReputationGoalHistory? current, EventContext context) =>
        Changed(current, context, closed.Faction, ReputationState.Reduce(closed, current?.Goals, context));

    public static ReputationGoalHistory? Reduce(ReputationGoalRestored restored, ReputationGoalHistory? current, EventContext context) =>
        Changed(current, context, restored.Faction, ReputationState.Reduce(restored, current?.Goals, context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static ReputationGoalHistory? Reduce(StreamChangeUndone undone, ReputationGoalHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static ReputationGoalHistory? Reduce(WorkspaceItemRemoved removed, ReputationGoalHistory? current) => null;
    public static ReputationGoalHistory? Reduce(CharacterRemovedWithWorkspace removed, ReputationGoalHistory? current) => null;

    internal static ReputationGoal? GoalFor(ReputationState? state, FactionKey faction) =>
        state?.Goals.FirstOrDefault(goal => goal.Faction == faction);

    internal ReputationGoalEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal ReputationGoalHistory After(object appended, long id, DateTimeOffset at) =>
        appended is ReputationGoalRestored restored
            ? Record(this, Id, restored.Faction, ReputationState.Reduce(restored, Goals, EventContext.EmptyWithEventSourceId(Id)), id, at, null, null) ?? this
            : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal ReputationGoalHistory Undo(long changeId, long markerSequence) => this with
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
    /// undone, not an undo's own entry, within the undo window, and not followed by a later change to the same faction's goal.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(ReputationGoalEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Faction == change.Faction)
            ? UndoAvailability.Superseded : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists. The stream is placed by the character.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, ReputationGoalChangeSource.Changed,
            Id, FixtureCatalog.Factions.FirstOrDefault(row => row.Key == entry.Faction)?.Name, null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            RecentChangeKind.ReputationGoalChanged, entry.CorrelationId, entry.BulkGroupId));
    }

    static ReputationGoalHistory? Changed(ReputationGoalHistory? current, EventContext context, FactionKey faction, ReputationState goals) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), faction, goals,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // An event that leaves the faction's goal as it was records nothing, and keeps the goals the history already had.
    static ReputationGoalHistory? Record(
        ReputationGoalHistory? current, CharacterId character, FactionKey faction, ReputationState goals,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var before = GoalFor(current?.Goals, faction);
        var after = GoalFor(goals, faction);
        return before == after ? current : new(character, goals,
        [
            .. (current?.Entries ?? []).Append(new ReputationGoalEntry(
                entryId, at, faction, before, after, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
