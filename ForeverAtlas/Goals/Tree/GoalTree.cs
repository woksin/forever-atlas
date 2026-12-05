using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Goals.Tree;

/// <summary>
/// One goal as the player authored it. <see cref="MarkedDoneAt"/> is the player's own mark, never an observation.
/// </summary>
public record AccountGoal(
    AccountGoalId Id,
    string Name,
    GoalTarget Target,
    CharacterId[] Owners,
    DateTimeOffset? Deadline,
    AccountGoalId? ParentId,
    AccountGoalId[] DependsOn,
    DateTimeOffset DefinedAt,
    DateTimeOffset? MarkedDoneAt)
{
    public DateTimeOffset? LastEditedAt { get; init; }

    // Zero keeps the existing alert keys until the deadline actually changes.
    public int DeadlineRevision { get; init; }

    internal AccountGoal WithEditedDetails(AccountGoalEdited edited, DateTimeOffset editedAt) => this with
    {
        Target = edited.Target,
        Owners = edited.Owners,
        Deadline = edited.Deadline,
        LastEditedAt = editedAt,
        DeadlineRevision = Deadline == edited.Deadline ? DeadlineRevision : DeadlineRevision + 1
    };
}

/// <summary>
/// The goal tree of a workspace. Keyed by the workspace's event source; holds only what the player authored.
/// Progress is never stored here: it depends on observations and the clock, and is composed on read.
/// </summary>
[ReadModel]
public record GoalTree(WorkspaceId Id, AccountGoal[] Goals, bool IsDeleted)
{
    public const int MaximumGoals = 200;
    public const int MaximumNameLength = 80;
    public const int MaximumOwners = 20;
    public const int MaximumDependencies = 10;
    public const int MaximumDepth = 6;

    public static GoalTree Reduce(WorkspaceCreated created, GoalTree? current, EventContext context) =>
        current ?? Empty(context);

    public static GoalTree Reduce(AccountGoalDefined defined, GoalTree? current, EventContext context)
    {
        var tree = current ?? Empty(context);
        if (tree.Find(defined.GoalId) is not null) return tree;
        return tree with
        {
            Goals =
            [
                .. tree.Goals,
                new(defined.GoalId, defined.Name, defined.Target, defined.Owners, defined.Deadline, defined.ParentId, defined.DependsOn, context.Occurred, null)
            ]
        };
    }

    public static GoalTree Reduce(AccountGoalRenamed renamed, GoalTree? current, EventContext context) =>
        (current ?? Empty(context)).Change(renamed.GoalId, goal => goal with { Name = renamed.Name });

    public static GoalTree Reduce(AccountGoalEdited edited, GoalTree? current, EventContext context) =>
        (current ?? Empty(context)).Change(edited.GoalId, goal => goal.WithEditedDetails(edited, context.Occurred));

    // The deadline and its revision are untouched, and the edit time returns to what it was before the undone edit.
    public static GoalTree Reduce(AccountGoalEditUndone undone, GoalTree? current, EventContext context) =>
        (current ?? Empty(context)).Change(undone.GoalId, goal => goal with { Target = undone.Target, Owners = undone.Owners, LastEditedAt = undone.LastEditedAt });

    public static GoalTree Reduce(AccountGoalLinked linked, GoalTree? current, EventContext context) =>
        (current ?? Empty(context)).Change(linked.GoalId, goal => goal with { ParentId = linked.ParentId, DependsOn = linked.DependsOn });

    public static GoalTree Reduce(AccountGoalCompletionMarked marked, GoalTree? current, EventContext context) =>
        (current ?? Empty(context)).Change(marked.GoalId, goal => goal with { MarkedDoneAt = marked.Completed ? context.Occurred : null });

    // Archiving takes the goal and everything under it out of the tree; the events stay as history.
    public static GoalTree Reduce(AccountGoalArchived archived, GoalTree? current, EventContext context)
    {
        var tree = current ?? Empty(context);
        var gone = tree.SubtreeOf(archived.GoalId);
        return tree with
        {
            Goals =
            [
                .. tree.Goals.Where(goal => !gone.Contains(goal.Id))
                    .Select(goal => goal.DependsOn.Any(gone.Contains) ? goal with { DependsOn = [.. goal.DependsOn.Where(id => !gone.Contains(id))] } : goal)
            ]
        };
    }

    // Restoring is the inverse of archiving: the goals return as authored and dependents get their links back.
    public static GoalTree Reduce(AccountGoalsRestored restored, GoalTree? current, EventContext context)
    {
        var tree = current ?? Empty(context);
        tree = tree with { Goals = [.. tree.Goals, .. restored.Goals.Where(goal => tree.Find(goal.GoalId) is null).Select(goal => goal.ToGoal())] };
        return restored.Dependents.Aggregate(tree, (next, dependent) => next.WithDependencies(dependent.GoalId, dependent.DependsOn));
    }

    public static GoalTree Reduce(WorkspaceDeleted deleted, GoalTree? current, EventContext context) =>
        (current ?? Empty(context)) with { Goals = [], IsDeleted = true };

    internal AccountGoal? Find(AccountGoalId id) => Goals.FirstOrDefault(goal => goal.Id == id);

    /// <summary>
    /// The goal and every goal below it.
    /// </summary>
    internal HashSet<AccountGoalId> SubtreeOf(AccountGoalId id)
    {
        var found = new HashSet<AccountGoalId> { id };
        var grew = true;
        while (grew)
        {
            grew = false;
            foreach (var goal in Goals)
            {
                if (goal.ParentId is not null && found.Contains(goal.ParentId) && found.Add(goal.Id)) grew = true;
            }
        }

        return found;
    }

    /// <summary>
    /// Whether the goal is in the tree with no sub-goals and no goal waiting on it, so it can leave without taking
    /// anything else with it.
    /// </summary>
    internal bool StandsAlone(AccountGoalId id) =>
        Find(id) is not null && !Goals.Any(goal => goal.ParentId == id || goal.DependsOn.Contains(id));

    /// <summary>
    /// How many goals sit above the given goal; a root has depth 0.
    /// </summary>
    internal int DepthOf(AccountGoalId? id)
    {
        var depth = -1;
        var seen = new HashSet<AccountGoalId>();
        while (id is not null && seen.Add(id) && Find(id) is { } goal)
        {
            depth++;
            id = goal.ParentId;
        }

        return depth;
    }

    /// <summary>
    /// How many levels the subtree of the given goal spans, itself included.
    /// </summary>
    internal int HeightOf(AccountGoalId id) =>
        SubtreeOf(id).Max(member => DepthOf(member)) - DepthOf(id) + 1;

    /// <summary>
    /// Whether the given goal can be reached from the start by following dependencies.
    /// </summary>
    internal bool DependsTransitively(AccountGoalId start, AccountGoalId target)
    {
        var seen = new HashSet<AccountGoalId>();
        var pending = new Stack<AccountGoalId>([start]);
        while (pending.TryPop(out var id))
        {
            if (id == target) return true;
            if (!seen.Add(id)) continue;
            foreach (var next in Find(id)?.DependsOn ?? []) pending.Push(next);
        }

        return false;
    }

    /// <summary>
    /// The first reason the links cannot be given to the goal, or null when they keep the tree a tree and the
    /// dependencies free of cycles. The goal itself need not exist yet (defining).
    /// </summary>
    internal string? LinkProblem(AccountGoalId goalId, AccountGoalId? parentId, AccountGoalId[] dependsOn) =>
        ParentProblem(goalId, parentId) ?? DependencyProblem(goalId, dependsOn);

    string? ParentProblem(AccountGoalId goalId, AccountGoalId? parentId)
    {
        if (parentId is null) return null;
        if (parentId == goalId || Find(parentId) is null) return "Choose an existing goal as the parent.";

        var existing = Find(goalId) is not null;
        if (existing && SubtreeOf(goalId).Contains(parentId)) return "A goal cannot sit under one of its own sub-goals.";

        var levels = DepthOf(parentId) + 1 + (existing ? HeightOf(goalId) : 1);
        return levels > MaximumDepth ? $"The tree is at most {MaximumDepth} levels deep." : null;
    }

    string? DependencyProblem(AccountGoalId goalId, AccountGoalId[] dependsOn)
    {
        if (dependsOn.Length > MaximumDependencies) return $"A goal depends on at most {MaximumDependencies} goals.";
        if (dependsOn.Distinct().Count() != dependsOn.Length) return "List each dependency once.";
        if (dependsOn.Any(dependency => dependency == goalId || Find(dependency) is null)) return "A goal depends only on other existing goals.";
        return dependsOn.Any(dependency => DependsTransitively(dependency, goalId))
            ? "That dependency would make the goals wait on each other."
            : null;
    }

    internal GoalTree WithDependencies(AccountGoalId id, AccountGoalId[] added) =>
        Change(id, goal => goal with { DependsOn = [.. goal.DependsOn.Union(added)] });

    GoalTree Change(AccountGoalId id, Func<AccountGoal, AccountGoal> change) =>
        this with { Goals = [.. Goals.Select(goal => goal.Id == id ? change(goal) : goal)] };

    static GoalTree Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], false);
}
