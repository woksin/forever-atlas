using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Changes.Listing;

/// <summary>
/// One player-entered change with the authored state it replaced. <see cref="Id"/> is the sequence number of the
/// event that made the change. The prior state is what an undo writes back; it is never an observation.
/// </summary>
public record RecentChange(
    long Id,
    DateTimeOffset At,
    RecentChangeKind Kind,
    string Target,
    AccountGoalId? GoalId,
    string? GoalName,
    CharacterId? OwnerId,
    int? ItemId,
    AccountGoal[] PriorGoals,
    AccountGoal[] PriorDependents,
    WantedItem? PriorWanted,
    bool Undone = false,
    long? UndoOf = null);

/// <summary>
/// The latest player-entered changes of a workspace (ADR 0179), reduced from the goal tree and wanted item events
/// on the workspace stream. It keeps its own copy of the current goals and wanted items so that each entry can
/// record the state before the change; the copy is built with the same reducers as the real read models.
/// </summary>
[ReadModel]
public record RecentChanges(WorkspaceId Id, RecentChange[] Entries, AccountGoal[] Goals, WantedItem[] Wanted)
{
    public const int MaximumEntries = 50;
    public static readonly TimeSpan UndoWindow = TimeSpan.FromDays(7);

    public static RecentChanges Reduce(AccountGoalDefined defined, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        if (state.Tree().Find(defined.GoalId) is not null) return state;
        return state.WithGoals(GoalTree.Reduce(defined, state.Tree(), context))
            .Add(GoalChange(context, RecentChangeKind.GoalDefined, defined.GoalId, defined.Name, []));
    }

    public static RecentChanges Reduce(AccountGoalRenamed renamed, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalRenamed, renamed.GoalId, tree => GoalTree.Reduce(renamed, tree, context));

    public static RecentChanges Reduce(AccountGoalEdited edited, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalEdited, edited.GoalId, tree => GoalTree.Reduce(edited, tree, context));

    public static RecentChanges Reduce(AccountGoalLinked linked, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalLinked, linked.GoalId, tree => GoalTree.Reduce(linked, tree, context));

    public static RecentChanges Reduce(AccountGoalCompletionMarked marked, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, marked.Completed ? RecentChangeKind.GoalMarkedDone : RecentChangeKind.GoalMarkCleared, marked.GoalId,
            tree => GoalTree.Reduce(marked, tree, context));

    public static RecentChanges Reduce(AccountGoalArchived archived, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var before = state.Tree();
        if (before.Find(archived.GoalId) is not { } goal) return state;

        var gone = before.SubtreeOf(archived.GoalId);
        AccountGoal[] subtree = [.. before.Goals.Where(member => gone.Contains(member.Id))];
        AccountGoal[] dependents = [.. before.Goals.Where(member => !gone.Contains(member.Id) && member.DependsOn.Any(gone.Contains))];
        return state.WithGoals(GoalTree.Reduce(archived, before, context))
            .Add(GoalChange(context, RecentChangeKind.GoalArchived, goal.Id, goal.Name, subtree) with { PriorDependents = dependents });
    }

    public static RecentChanges Reduce(AccountGoalsRestored restored, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var after = GoalTree.Reduce(restored, state.Tree(), context);
        return after.Find(restored.GoalId) is not { } goal
            ? state.WithGoals(after)
            : state.WithGoals(after).Add(GoalChange(context, RecentChangeKind.GoalRestored, goal.Id, goal.Name, []));
    }

    public static RecentChanges Reduce(WantedItemSet set, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var prior = state.Wanted.FirstOrDefault(item => item.Matches(set.OwnerId, set.ItemId));
        var kind = prior is null ? RecentChangeKind.WantedItemAdded : RecentChangeKind.WantedItemChanged;
        return (state with { Wanted = [.. state.Wanted.Where(item => !item.Matches(set.OwnerId, set.ItemId)), new(set.OwnerId, set.ItemId, set.TargetCopper, set.Note)] })
            .Add(WantedChange(context, kind, set.OwnerId, set.ItemId, prior));
    }

    public static RecentChanges Reduce(WantedItemRemoved removed, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        if (state.Wanted.FirstOrDefault(item => item.Matches(removed.OwnerId, removed.ItemId)) is not { } prior) return state;
        return (state with { Wanted = [.. state.Wanted.Where(item => !item.Matches(removed.OwnerId, removed.ItemId))] })
            .Add(WantedChange(context, RecentChangeKind.WantedItemRemoved, removed.OwnerId, removed.ItemId, prior));
    }

    // The undo command appends this right after its compensating event, so the newest entry for the same goal or
    // wanted item is that compensation.
    public static RecentChanges Reduce(ChangeUndone undone, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        if (state.Find(undone.ChangeId) is not { } change) return state;

        var compensation = state.Entries.LastOrDefault(entry => entry.Id > change.Id && entry.Target == change.Target && entry.UndoOf is null);
        return state with
        {
            Entries =
            [
                .. state.Entries.Select(entry =>
                    entry.Id == change.Id ? entry with { Undone = true }
                    : entry.Id == compensation?.Id ? entry with { UndoOf = change.Id }
                    : entry)
            ]
        };
    }

    public static RecentChanges? Reduce(WorkspaceDeleted deleted, RecentChanges? current) => null;

    internal RecentChange? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Whether the entry can be undone now. A change is undone only while it is the latest change to its goal or
    /// wanted item, so that an undo never overwrites something the player entered afterwards.
    /// </summary>
    internal UndoAvailability AvailabilityOf(RecentChange change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.Kind == RecentChangeKind.GoalMarkCleared) return UndoAvailability.NotSupported;
        if (now - change.At > UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later.Target == change.Target)) return UndoAvailability.Superseded;
        return TargetIsAsLeft(change) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    bool TargetIsAsLeft(RecentChange change) => change.Kind switch
    {
        RecentChangeKind.GoalArchived => change.GoalId is not null && Tree().Find(change.GoalId) is null,
        RecentChangeKind.WantedItemRemoved => !HasWanted(change),
        RecentChangeKind.WantedItemAdded or RecentChangeKind.WantedItemChanged => HasWanted(change),
        _ => change.GoalId is not null && Tree().Find(change.GoalId) is not null
    };

    bool HasWanted(RecentChange change) =>
        change is { OwnerId: { } owner, ItemId: { } item } && Wanted.Any(wanted => wanted.Matches(owner, item));

    GoalTree Tree() => new(Id, Goals, false);

    RecentChanges WithGoals(GoalTree tree) => this with { Goals = tree.Goals };

    RecentChanges Add(RecentChange change) => this with { Entries = [.. Entries.Append(change).TakeLast(MaximumEntries)] };

    static RecentChanges GoalChanged(
        RecentChanges? current, EventContext context, RecentChangeKind kind, AccountGoalId goalId, Func<GoalTree, GoalTree> apply)
    {
        var state = current ?? Empty(context);
        var before = state.Tree();
        if (before.Find(goalId) is not { } prior) return state;

        var after = apply(before);
        return state.WithGoals(after).Add(GoalChange(context, kind, goalId, after.Find(goalId)?.Name ?? prior.Name, [prior]));
    }

    static RecentChange GoalChange(EventContext context, RecentChangeKind kind, AccountGoalId goalId, string name, AccountGoal[] prior) =>
        new((long)context.SequenceNumber.Value, context.Occurred, kind, $"goal:{goalId.Value:N}", goalId, name, null, null, prior, [], null);

    static RecentChange WantedChange(EventContext context, RecentChangeKind kind, CharacterId ownerId, int itemId, WantedItem? prior) =>
        new((long)context.SequenceNumber.Value, context.Occurred, kind, $"wanted:{ownerId.Value:N}:{itemId}", null, null, ownerId, itemId, [], [], prior);

    static RecentChanges Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], [], []);
}

/// <summary>
/// One row of the Recent changes list: what changed, when, and whether it can be undone now. Names of characters
/// and items are resolved by the screen from the roster and the observed catalog.
/// </summary>
[ReadModel]
public record RecentChangeRow(
    long Id,
    WorkspaceId WorkspaceId,
    DateTimeOffset At,
    RecentChangeKind Kind,
    AccountGoalId? GoalId,
    string? GoalName,
    string? PriorGoalName,
    int GoalCount,
    CharacterId? OwnerId,
    int? ItemId,
    UndoAvailability Undo,
    long? UndoOf)
{
    /// <summary>The changes inside the undo window, newest first.</summary>
    public static ISubject<IEnumerable<RecentChangeRow>> RecentChangesInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        models.Observe<RecentChanges>(changes => changes.Id == workspaceId)
            .Select(found => Rows(found.FirstOrDefault(), clock.GetUtcNow()))
            .AsLiveQuery();

    static IEnumerable<RecentChangeRow> Rows(RecentChanges? changes, DateTimeOffset now) => changes is null
        ? []
        : [.. changes.Entries.Where(entry => now - entry.At <= RecentChanges.UndoWindow).OrderByDescending(entry => entry.Id)
            .Select(entry => new RecentChangeRow(
                entry.Id, changes.Id, entry.At, entry.Kind, entry.GoalId, entry.GoalName,
                entry.Kind == RecentChangeKind.GoalRenamed ? entry.PriorGoals.FirstOrDefault()?.Name : null,
                entry.Kind == RecentChangeKind.GoalArchived ? entry.PriorGoals.Length : 1,
                entry.OwnerId, entry.ItemId, changes.AvailabilityOf(entry, now), entry.UndoOf))];
}
