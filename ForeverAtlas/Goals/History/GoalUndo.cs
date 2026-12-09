using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Goals.History;

/// <summary>Decides the event that writes a goal change back, or the reason it cannot be written back.</summary>
static class GoalUndo
{
    // The most collection goals a workspace keeps; restoring a closed one is refused at the limit.
    const int MaximumCollectionGoals = 200;

    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        WorkspaceId workspace, GoalHistoryEntry change, GoalTree? tree, GoldGoalBook? gold, CollectionGoalBook? collections,
        Func<Guid, Task<CharacterDetail?>> character)
    {
        if (change.Gold is { } goal) return await UndoGold(workspace, goal, tree, gold, character);
        if (change.Collection is { } target) return UndoCollection(target, tree, collections);

        var (compensation, problem) = UndoGoal(
            change, tree ?? new GoalTree(workspace, [], false), measured => EditAccountGoal.HasLinkedTarget(measured, gold, collections));
        return compensation is null ? (null, new UndoProblem(problem ?? "That change cannot be undone.")) : (compensation, null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoGold(
        WorkspaceId workspace, GoldGoalEdit goal, GoalTree? tree, GoldGoalBook? gold, Func<Guid, Task<CharacterDetail?>> character)
    {
        if (gold is not { IsDeleted: false } || gold.Find(goal.Id) != goal.After) return (null, UndoProblem.StateChanged);
        if (goal.Before is null && tree?.Goals.Any(row => row.Target.GoldGoalId == goal.Id.Value) == true)
            return (null, new("Another goal measures this gold goal. Remove its reference first."));
        if (goal.Before is not null && goal.After is null && gold.Goals.Length >= GoldGoalBook.MaximumGoals)
            return (null, new("Close a gold goal before restoring this one."));
        if (goal.Before?.CharacterId is CharacterId owner &&
            (await character(owner.Value) is not { RetiredAt: null } member || member.WorkspaceId != workspace))
            return (null, new("The earlier character is not active in this workspace."));
        return (new GoldGoalRestored(goal.Id, goal.Before), null);
    }

    static (object? Compensation, UndoProblem? Problem) UndoCollection(CollectionGoalEdit target, GoalTree? tree, CollectionGoalBook? collections)
    {
        if (collections is not { IsDeleted: false } || collections.Find(target.Kind, target.Id) != target.After) return (null, UndoProblem.StateChanged);
        if (target.Before is null && tree?.Goals.Any(row => row.Target.CollectionKind == target.Kind && row.Target.CollectibleId == target.Id.Value) == true)
            return (null, new("Another goal measures this collection goal. Remove its reference first."));
        if (target.Before is not null && target.After is null && collections.Targets.Length >= MaximumCollectionGoals)
            return (null, new("Close a collection goal before restoring this one."));
        return (new CollectionGoalRestored(target.Kind, target.Id, target.Before), null);
    }

    static (object? Compensation, string? Problem) UndoGoal(GoalHistoryEntry change, GoalTree tree, Func<GoalTarget, bool> hasLinkedTarget)
    {
        if (change.GoalId is not { } goalId) return (null, null);
        if (change.Kind == GoalChangeKind.Archived) return UndoArchive(change, goalId, tree, hasLinkedTarget);

        if (tree.Find(goalId) is not { } current) return (null, "That goal is archived. Restore it first.");
        var prior = change.PriorGoals.FirstOrDefault();
        return change.Kind switch
        {
            GoalChangeKind.Defined when !tree.StandsAlone(goalId) =>
                (null, "Sub-goals or dependencies were added to this goal. Archive the goal instead."),
            GoalChangeKind.Defined => (new AccountGoalArchived(goalId), null),
            GoalChangeKind.Renamed when prior is not null => (new AccountGoalRenamed(goalId, prior.Name), null),
            GoalChangeKind.Edited when prior is not null => UndoEdit(current, prior, hasLinkedTarget),
            GoalChangeKind.Linked when prior is not null => UndoLinks(tree, prior),
            GoalChangeKind.MarkedDone => (new AccountGoalCompletionMarked(goalId, false), null),
            _ => (null, null)
        };
    }

    // A restored goal must still measure something the workspace holds, or the next export could not be imported.
    static (object? Compensation, string? Problem) UndoArchive(
        GoalHistoryEntry change, AccountGoalId goalId, GoalTree tree, Func<GoalTarget, bool> hasLinkedTarget)
    {
        if (change.PriorGoals.FirstOrDefault(goal => !hasLinkedTarget(goal.Target)) is { } orphan)
            return (null, $"“{orphan.Name}” is linked to a gold goal or collection target that is closed or no longer in this workspace. It cannot be restored; define the goal again instead.");

        var (restored, problem) = GoalRestoration.Decide(tree, goalId, change.PriorGoals, change.PriorDependents);
        return (restored, problem);
    }

    // The deadline is not written: an edit that changed it is not undoable, so the deadline revision stays as it is.
    static (object? Compensation, string? Problem) UndoEdit(AccountGoal current, AccountGoal prior, Func<GoalTarget, bool> hasLinkedTarget)
    {
        if (current.Deadline != prior.Deadline) return (null, "The deadline changed with this edit. Edit the goal to set it back.");
        if (!hasLinkedTarget(prior.Target))
            return (null, "The earlier target is linked to a gold goal or collection target that is closed or no longer in this workspace. Edit the goal instead.");
        return (new AccountGoalEditUndone(prior.Id, prior.Target, prior.Owners, prior.LastEditedAt), null);
    }

    static (object? Compensation, string? Problem) UndoLinks(GoalTree tree, AccountGoal prior)
    {
        if (tree.LinkProblem(prior.Id, prior.ParentId, prior.DependsOn) is { } problem)
            return (null, $"The earlier links no longer fit the tree. {problem}");
        return (new AccountGoalLinked(prior.Id, prior.ParentId, prior.DependsOn), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the authored goals of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoGoalHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<GoalHistory> Handle([LookUpBy(nameof(WorkspaceSource))] GoalHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoGoalTree(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<GoalTree> Handle([LookUpBy(nameof(WorkspaceSource))] GoalTree? tree) => UndoReadProtection.Snapshot(tree);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoGoldGoals(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<GoldGoalBook> Handle([LookUpBy(nameof(WorkspaceSource))] GoldGoalBook? goals) => UndoReadProtection.Snapshot(goals);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoCollectionGoals(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<CollectionGoalBook> Handle([LookUpBy(nameof(WorkspaceSource))] CollectionGoalBook? goals) => UndoReadProtection.Snapshot(goals);
}
