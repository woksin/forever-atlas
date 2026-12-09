using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Restoring;

/// <summary>
/// An archived goal and its sub-goals were put back as the player had authored them (ADR 0179). The event carries
/// the full statements because archiving took them out of the tree; nothing here is an observation.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goals-restored")]
public record AccountGoalsRestored(AccountGoalId GoalId, RestoredGoal[] Goals, RestoredDependencies[] Dependents);

/// <summary>One goal as it stood when it was archived, including the player's own done mark.</summary>
public record RestoredGoal(
    AccountGoalId GoalId,
    string Name,
    GoalTarget Target,
    CharacterId[] Owners,
    DateTimeOffset? Deadline,
    AccountGoalId? ParentId,
    AccountGoalId[] DependsOn,
    DateTimeOffset DefinedAt,
    DateTimeOffset? MarkedDoneAt,
    DateTimeOffset? LastEditedAt,
    int DeadlineRevision)
{
    internal static RestoredGoal From(AccountGoal goal) => new(
        goal.Id, goal.Name, goal.Target, goal.Owners, goal.Deadline, goal.ParentId, goal.DependsOn,
        goal.DefinedAt, goal.MarkedDoneAt, goal.LastEditedAt, goal.DeadlineRevision);

    internal AccountGoal ToGoal() => new(GoalId, Name, Target, Owners, Deadline, ParentId, DependsOn, DefinedAt, MarkedDoneAt)
    {
        LastEditedAt = LastEditedAt,
        DeadlineRevision = DeadlineRevision
    };
}

/// <summary>The full ordered dependency list, as it was before the archive, of a goal that stayed in the tree.</summary>
public record RestoredDependencies(AccountGoalId GoalId, AccountGoalId[] DependsOn);

/// <summary>Decides whether an archived subtree can return to the tree exactly as it was archived.</summary>
internal static class GoalRestoration
{
    /// <summary>
    /// The restore event, or the reason the subtree cannot come back. It is all or nothing: when the parent or any
    /// dependency link in either direction cannot be recovered in full, the restore is refused with the reason.
    /// </summary>
    internal static (AccountGoalsRestored? Restored, string? Problem) Decide(
        GoalTree tree, AccountGoalId rootId, AccountGoal[] archived, AccountGoal[] priorDependents)
    {
        var root = archived.FirstOrDefault(goal => goal.Id == rootId);
        if (root is null) return (null, "That change no longer holds the archived goal.");
        if (archived.Any(goal => tree.Find(goal.Id) is not null)) return (null, "That goal is already in the tree.");
        if (tree.Goals.Length + archived.Length > GoalTree.MaximumGoals) return (null, "Archive a goal before restoring this one.");
        if (root.ParentId is not null && tree.Find(root.ParentId) is null) return (null, "Its parent goal is archived. Restore the parent goal first.");

        var returning = archived.Select(goal => goal.Id).ToHashSet();
        if (archived.Any(goal => goal.DependsOn.Any(id => !returning.Contains(id) && tree.Find(id) is null)))
            return (null, "A goal it depends on is archived. Restore that goal first.");
        if (priorDependents.Any(dependent => tree.Find(dependent.Id) is null))
            return (null, "A goal that depended on it is archived. Restore that goal first.");

        var restored = tree with { Goals = [.. tree.Goals, .. archived] };
        if (restored.DepthOf(rootId) + restored.HeightOf(rootId) > GoalTree.MaximumDepth)
            return (null, $"The tree is at most {GoalTree.MaximumDepth} levels deep. Move the parent goal up before restoring this one.");

        var dependents = new List<RestoredDependencies>();
        foreach (var prior in priorDependents)
        {
            // The earlier list returns whole and in its order, so the current list must be exactly what the archive left.
            var current = restored.Find(prior.Id)!;
            if (!current.DependsOn.SequenceEqual(prior.DependsOn.Where(id => !returning.Contains(id))))
                return (null, $"The dependencies of “{current.Name}” changed since this goal was archived. Its earlier links cannot be put back.");
            if (prior.DependsOn.Where(returning.Contains).Any(dependency => restored.DependsTransitively(dependency, current.Id)))
                return (null, $"“{current.Name}” depended on this goal, and that link would now make goals wait on each other. Change its dependencies first.");

            dependents.Add(new(current.Id, prior.DependsOn));
            restored = restored.WithDependencies(current.Id, prior.DependsOn);
        }

        return (new(rootId, [.. archived.Select(RestoredGoal.From)], [.. dependents]), null);
    }
}
