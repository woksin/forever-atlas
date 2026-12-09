using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Closing;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Closing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Goals.History;

/// <summary>What a retained goal change did.</summary>
public enum GoalChangeKind
{
    /// <summary>A goal was defined.</summary>
    Defined = 1,

    /// <summary>A goal was renamed.</summary>
    Renamed = 2,

    /// <summary>A goal's target or owners were edited, or an edit was undone.</summary>
    Edited = 3,

    /// <summary>A goal was moved or its dependencies changed.</summary>
    Linked = 4,

    /// <summary>A goal was marked done.</summary>
    MarkedDone = 5,

    /// <summary>A goal's done mark was cleared.</summary>
    MarkCleared = 6,

    /// <summary>A goal and everything under it was archived.</summary>
    Archived = 7,

    /// <summary>An archived goal was put back.</summary>
    Restored = 8,

    /// <summary>A goal was edited and its deadline changed with it.</summary>
    DeadlineChanged = 9,

    /// <summary>A gold goal was set, closed or put back.</summary>
    GoldGoalChanged = 10,

    /// <summary>A collection goal was set, marked, closed or put back.</summary>
    CollectionGoalChanged = 11
}

/// <summary>A gold goal before and after one change.</summary>
/// <param name="Id">The gold goal.</param>
/// <param name="Before">The goal before the change, when there was one.</param>
/// <param name="After">The goal after the change, when there is one.</param>
public record GoldGoalEdit(GoldGoalId Id, GoldGoal? Before, GoldGoal? After);

/// <summary>A collection goal before and after one change.</summary>
/// <param name="Kind">The kind of collectible.</param>
/// <param name="Id">The collectible.</param>
/// <param name="Before">The goal before the change, when there was one.</param>
/// <param name="After">The goal after the change, when there is one.</param>
public record CollectionGoalEdit(CollectionKind Kind, CollectibleId Id, CollectionTarget? Before, CollectionTarget? After);

/// <summary>
/// One retained goal change on the workspace stream. <see cref="Id"/> is the sequence number of the event that made
/// it, as for every other entry in Recent changes. The state before the change is what an undo writes back.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">What the change did.</param>
/// <param name="Touches">Every goal the change, and so its inverse, involves; a later change touching any of them makes this one stale.</param>
/// <param name="GoalId">The goal of the tree that changed, when it was one.</param>
/// <param name="GoalName">The name of the goal after the change; for a gold goal, its name.</param>
/// <param name="PriorGoals">The goals of the tree as they were before the change.</param>
/// <param name="PriorDependents">The goals that depended on an archived goal, as they were before it left.</param>
/// <param name="Gold">The gold goal change, when it was one.</param>
/// <param name="Collection">The collection goal change, when it was one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record GoalHistoryEntry(
    long Id,
    DateTimeOffset At,
    GoalChangeKind Kind,
    string[] Touches,
    AccountGoalId? GoalId,
    string? GoalName,
    AccountGoal[] PriorGoals,
    AccountGoal[] PriorDependents,
    GoldGoalEdit? Gold = null,
    CollectionGoalEdit? Collection = null,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the character a gold goal counts, which is the owner its row names.</summary>
    internal CharacterId? OwnerId => (Gold?.After ?? Gold?.Before)?.CharacterId;

    /// <summary>Gets the collectible of a collection goal, which is the item its row names.</summary>
    internal ItemKey? ItemId => Collection is { } collection ? new ItemKey(collection.Id.Value) : null;

    /// <summary>Gets the earlier name of a renamed goal.</summary>
    internal string? PriorGoalName => Kind == GoalChangeKind.Renamed ? PriorGoals.FirstOrDefault()?.Name : null;

    /// <summary>Gets how many goals the change involved: an archive counts the goals that left, anything else one.</summary>
    internal int GoalCount => Kind == GoalChangeKind.Archived ? PriorGoals.Length : 1;
}

/// <summary>
/// The latest changes to the goal tree, the gold goals and the collection goals of a workspace, with the authored
/// state they left. The three are kept together because their undo decisions depend on each other: a tree goal can
/// measure a gold or collection goal, and neither can be taken away while one does. It is a reducer, like the
/// workspace journal it replaces for these rows: each entry records the state before the change, a change that
/// leaves a gold or collection goal as it was leaves no entry, and the kind of an edit depends on whether the
/// deadline moved. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows
/// stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
/// <param name="Goals">The goals of the tree as the entries left them.</param>
/// <param name="GoldGoals">The gold goals as the entries left them.</param>
/// <param name="CollectionGoals">The collection goals as the entries left them.</param>
[ReadModel]
public record GoalHistory(
    WorkspaceId Id, GoalHistoryEntry[] Entries, AccountGoal[] Goals, GoldGoalBook? GoldGoals = null, CollectionGoalBook? CollectionGoals = null)
{
    /// <summary>Entries kept, as for the workspace journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static GoalHistory Reduce(AccountGoalDefined defined, GoalHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        if (state.Tree().Find(defined.GoalId) is not null) return state;
        return state.WithGoals(GoalTree.Reduce(defined, state.Tree(), context))
            .Add(GoalChange(context, GoalChangeKind.Defined, defined.GoalId, defined.Name, [], [defined.GoalId]));
    }

    public static GoalHistory Reduce(AccountGoalRenamed renamed, GoalHistory? current, EventContext context) =>
        GoalChanged(current, context, GoalChangeKind.Renamed, renamed.GoalId, tree => GoalTree.Reduce(renamed, tree, context));

    public static GoalHistory Reduce(AccountGoalEdited edited, GoalHistory? current, EventContext context) =>
        GoalChanged(current, context, GoalChangeKind.Edited, edited.GoalId, tree => GoalTree.Reduce(edited, tree, context));

    public static GoalHistory Reduce(AccountGoalEditUndone undone, GoalHistory? current, EventContext context) =>
        GoalChanged(current, context, GoalChangeKind.Edited, undone.GoalId, tree => GoalTree.Reduce(undone, tree, context));

    public static GoalHistory Reduce(AccountGoalLinked linked, GoalHistory? current, EventContext context) =>
        GoalChanged(current, context, GoalChangeKind.Linked, linked.GoalId, tree => GoalTree.Reduce(linked, tree, context));

    public static GoalHistory Reduce(AccountGoalCompletionMarked marked, GoalHistory? current, EventContext context) =>
        GoalChanged(current, context, marked.Completed ? GoalChangeKind.MarkedDone : GoalChangeKind.MarkCleared, marked.GoalId,
            tree => GoalTree.Reduce(marked, tree, context));

    public static GoalHistory Reduce(AccountGoalArchived archived, GoalHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var before = state.Tree();
        if (before.Find(archived.GoalId) is not { } goal) return state;

        var gone = before.SubtreeOf(archived.GoalId);
        AccountGoal[] subtree = [.. before.Goals.Where(member => gone.Contains(member.Id))];
        AccountGoal[] dependents = [.. before.Goals.Where(member => !gone.Contains(member.Id) && member.DependsOn.Any(gone.Contains))];
        return state.WithGoals(GoalTree.Reduce(archived, before, context))
            .Add(GoalChange(context, GoalChangeKind.Archived, goal.Id, goal.Name, subtree, [.. gone, .. dependents.Select(dependent => dependent.Id)]) with { PriorDependents = dependents });
    }

    public static GoalHistory Reduce(AccountGoalsRestored restored, GoalHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var after = GoalTree.Reduce(restored, state.Tree(), context);
        return after.Find(restored.GoalId) is not { } goal
            ? state.WithGoals(after)
            : state.WithGoals(after).Add(GoalChange(context, GoalChangeKind.Restored, goal.Id, goal.Name, [],
                [.. restored.Goals.Select(member => member.GoalId), .. restored.Dependents.Select(dependent => dependent.GoalId)]));
    }

    public static GoalHistory Reduce(GoldGoalSet set, GoalHistory? current, EventContext context) =>
        (current ?? Empty(context)).GoldChanged(set.GoalId, GoldGoalBook.Reduce(set, current?.GoldGoals, context), context);

    public static GoalHistory Reduce(GoldGoalClosed closed, GoalHistory? current, EventContext context) =>
        (current ?? Empty(context)).GoldChanged(closed.GoalId, GoldGoalBook.Reduce(closed, current?.GoldGoals, context), context);

    public static GoalHistory Reduce(GoldGoalRestored restored, GoalHistory? current, EventContext context) =>
        (current ?? Empty(context)).GoldChanged(restored.GoalId, GoldGoalBook.Reduce(restored, current?.GoldGoals, context), context);

    public static GoalHistory Reduce(CollectionGoalSet set, GoalHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.CollectionChanged(set.Kind, set.CollectibleId, CollectionGoalBook.Reduce(set, state.CollectionBook(), context), context);
    }

    public static GoalHistory Reduce(CollectionProgressMarked mark, GoalHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.CollectionChanged(mark.Kind, mark.CollectibleId, CollectionGoalBook.Reduce(mark, state.CollectionBook(), context), context);
    }

    public static GoalHistory Reduce(CollectionGoalClosed closed, GoalHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.CollectionChanged(closed.Kind, closed.CollectibleId, CollectionGoalBook.Reduce(closed, state.CollectionBook(), context), context);
    }

    public static GoalHistory Reduce(CollectionGoalRestored restored, GoalHistory? current, EventContext context) =>
        (current ?? Empty(context)).CollectionChanged(
            restored.Kind, restored.CollectibleId, CollectionGoalBook.Reduce(restored, current?.CollectionGoals, context), context);

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static GoalHistory? Reduce(ChangeUndone undone, GoalHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its goals; the changes recorded on them go with them.
    public static GoalHistory? Reduce(WorkspaceDeleted deleted, GoalHistory? current) => null;

    internal GoalHistoryEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>Folds one compensating event as the append will, for the later members of an undo group.</summary>
    /// <param name="appended">The event.</param>
    /// <param name="context">A context standing in for the one the event will get.</param>
    /// <returns>The history after the event.</returns>
    internal GoalHistory After(object appended, EventContext context) => appended switch
    {
        AccountGoalArchived archived => Reduce(archived, this, context),
        AccountGoalRenamed renamed => Reduce(renamed, this, context),
        AccountGoalEditUndone edit => Reduce(edit, this, context),
        AccountGoalLinked linked => Reduce(linked, this, context),
        AccountGoalCompletionMarked marked => Reduce(marked, this, context),
        AccountGoalsRestored restored => Reduce(restored, this, context),
        GoldGoalRestored gold => Reduce(gold, this, context),
        CollectionGoalRestored collection => Reduce(collection, this, context),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal GoalHistory Undo(long changeId, long markerSequence) => this with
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
    /// Whether the entry can be undone at an instant, by the workspace journal's rules for a goal: not already undone,
    /// not an undo's own entry or a change without an inverse, within the undo window, not followed by a later change
    /// to a goal it involves, and the goal still as the change left it.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(GoalHistoryEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || !HasInverse(change.Kind)) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches.Intersect(change.Touches).Any()))
            return UndoAvailability.Superseded;
        return TargetIsAsLeft(change) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, GoalChangeSource.KeyOf(entry.Kind), entry.OwnerId, entry.GoalName, entry.ItemId, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), GoalChangeSource.LegacyKindOf(entry.Kind), entry.CorrelationId, entry.BulkGroupId, Id,
            new RecentChangeRowDetails(entry.GoalId, entry.GoalName, entry.PriorGoalName, entry.GoalCount),
            Refusals: RecentChangeRefusals.GoalsAndWantedItems, Touches: entry.Touches));
    }

    static bool HasInverse(GoalChangeKind kind) =>
        kind is not (GoalChangeKind.MarkCleared or GoalChangeKind.Restored or GoalChangeKind.DeadlineChanged);

    bool TargetIsAsLeft(GoalHistoryEntry change) => change.Kind switch
    {
        GoalChangeKind.GoldGoalChanged => change.Gold is { } gold && GoldGoals?.Find(gold.Id) == gold.After,
        GoalChangeKind.CollectionGoalChanged => change.Collection is { } collection && CollectionGoals?.Find(collection.Kind, collection.Id) == collection.After,
        GoalChangeKind.Archived => !change.PriorGoals.Any(goal => Tree().Find(goal.Id) is not null),
        GoalChangeKind.Defined => change.GoalId is not null && Tree().StandsAlone(change.GoalId),
        _ => change.GoalId is not null && Tree().Find(change.GoalId) is not null
    };

    GoalTree Tree() => new(Id, Goals, false);

    CollectionGoalBook CollectionBook() => CollectionGoals ?? new(Id, [], false);

    GoalHistory WithGoals(GoalTree tree) => this with { Goals = tree.Goals };

    GoalHistory Add(GoalHistoryEntry change) => this with { Entries = [.. Entries.Append(change).TakeLast(MaximumEntries)] };

    // A change that leaves the gold goal as it was is no change, as in the workspace journal.
    GoalHistory GoldChanged(GoldGoalId id, GoldGoalBook book, EventContext context)
    {
        var before = GoldGoals?.Find(id);
        var after = book.Find(id);
        if (before == after) return this;
        return (this with { GoldGoals = book }).Add(new(
            Sequence(context), context.Occurred, GoalChangeKind.GoldGoalChanged, [$"gold-goal:{id.Value:N}"],
            null, (after ?? before)?.Name, [], [], Gold: new(id, before, after), CorrelationId: Correlation(context)));
    }

    // A change that leaves the collection goal as it was is no change, as in the workspace journal.
    GoalHistory CollectionChanged(CollectionKind kind, CollectibleId id, CollectionGoalBook book, EventContext context)
    {
        var before = CollectionGoals?.Find(kind, id);
        var after = book.Find(kind, id);
        if (before == after) return this;
        return (this with { CollectionGoals = book }).Add(new(
            Sequence(context), context.Occurred, GoalChangeKind.CollectionGoalChanged, [$"collection-goal:{kind}:{id.Value}"],
            null, null, [], [], Collection: new(kind, id, before, after), CorrelationId: Correlation(context)));
    }

    static GoalHistory GoalChanged(
        GoalHistory? current, EventContext context, GoalChangeKind kind, AccountGoalId goalId, Func<GoalTree, GoalTree> apply)
    {
        var state = current ?? Empty(context);
        var before = state.Tree();
        if (before.Find(goalId) is not { } prior) return state;

        var tree = apply(before);
        var after = tree.Find(goalId) ?? prior;
        if (kind == GoalChangeKind.Edited && after.Deadline != prior.Deadline) kind = GoalChangeKind.DeadlineChanged;

        // A link change also involves the goals at the other end of each dependency, before and after.
        AccountGoalId[] touches = [goalId, .. prior.DependsOn.Union(after.DependsOn).Where(_ => kind == GoalChangeKind.Linked)];
        return state.WithGoals(tree).Add(GoalChange(context, kind, goalId, after.Name, [prior], touches));
    }

    static GoalHistoryEntry GoalChange(
        EventContext context, GoalChangeKind kind, AccountGoalId goalId, string name, AccountGoal[] prior, IEnumerable<AccountGoalId> touches) =>
        new(Sequence(context), context.Occurred, kind, [.. touches.Distinct().Select(id => $"goal:{id.Value:N}")], goalId, name, prior, [],
            CorrelationId: Correlation(context), BulkGroupId: BulkEditRecorded.GroupOf(context));

    static long Sequence(EventContext context) => (long)context.SequenceNumber.Value;

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;

    static GoalHistory Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], []);
}
