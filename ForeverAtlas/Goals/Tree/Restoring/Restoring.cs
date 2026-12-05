using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Goals.Tree.Restoring;

/// <summary>
/// An archived goal and its sub-goals were put back as the player had authored them (ADR 0179). The event carries
/// the full statements because archiving took them out of the tree; nothing here is an observation.
/// </summary>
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

/// <summary>Dependencies on restored goals that a goal still in the tree gets back.</summary>
public record RestoredDependencies(AccountGoalId GoalId, AccountGoalId[] DependsOn);

/// <summary>Decides whether an archived subtree can return to the tree as it stands now.</summary>
internal static class GoalRestoration
{
    /// <summary>
    /// The restore event, or the reason the subtree cannot come back. Links to goals that no longer exist are
    /// left out, and so is a dependency that would now make goals wait on each other.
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
        AccountGoal[] goals =
        [
            .. archived.Select(goal => goal with { DependsOn = [.. goal.DependsOn.Where(id => returning.Contains(id) || tree.Find(id) is not null)] })
        ];
        var restored = tree with { Goals = [.. tree.Goals, .. goals] };
        if (restored.DepthOf(rootId) + restored.HeightOf(rootId) > GoalTree.MaximumDepth)
            return (null, $"The tree is at most {GoalTree.MaximumDepth} levels deep. Move the parent goal up before restoring this one.");

        var dependents = new List<RestoredDependencies>();
        foreach (var prior in priorDependents)
        {
            if (restored.Find(prior.Id) is not { } current) continue;
            var back = new List<AccountGoalId>();
            foreach (var dependency in prior.DependsOn.Where(id => returning.Contains(id) && !current.DependsOn.Contains(id)))
            {
                if (current.DependsOn.Length + back.Count >= GoalTree.MaximumDependencies) break;
                if (restored.DependsTransitively(dependency, current.Id)) continue;
                back.Add(dependency);
                restored = restored.WithDependencies(current.Id, [dependency]);
            }

            if (back.Count > 0) dependents.Add(new(current.Id, [.. back]));
        }

        return (new(rootId, [.. goals.Select(RestoredGoal.From)], [.. dependents]), null);
    }
}
