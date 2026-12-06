using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

// Player-authored goals (ADR 0136, amended). Each entry goes through the validator of the command the screen uses and
// becomes the event that command records. Only open goals are in the file, so there is nothing to replay but their
// current state.
public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        // Gold goals left out for want of a character, so a tree measure that names one can be left out with it.
        readonly HashSet<Guid> _skippedGoldGoals = [];

        // A goal the existing workspace already holds keeps its id there, so links from new goals reach it (ADR 0161).
        GoldGoalId GoldGoalFor(Guid oldId) => seed is not null && seed.GoldGoals.TryGetValue(oldId, out var live)
            ? live : new(ObservationIdentifier.For("imported-gold-goal", workspace, Old(oldId)));

        AccountGoalId AccountGoalFor(Guid oldId) => seed is not null && seed.AccountGoals.TryGetValue(oldId, out var live)
            ? live : new(ObservationIdentifier.For("imported-account-goal", workspace, Old(oldId)));

        // In a merge: the goal is already in the workspace's tree and stays as it is there.
        bool AlreadyHeld(AccountGoalExport goal) => seed is not null && seed.AccountGoals.ContainsKey(goal.Id);

        string Unplaceable => seed is null ? Invalid
            : "cannot be placed in this workspace's goal tree, so nothing was merged. Skip the account goals to merge the rest.";

        string? AddGoldGoals()
        {
            if (export.GoldGoals is not { } goals) return null;
            if (goals.Length > GoldGoalBook.MaximumGoals) return $"The gold goals section {Invalid}";
            int restored = 0, skipped = 0;
            var validator = new SetGoldGoalValidator();
            var seen = new HashSet<Guid>();
            foreach (var goal in goals)
            {
                if (goal is not { Name: not null } || goal.Id == Guid.Empty || goal.CharacterId == Guid.Empty || !seen.Add(goal.Id))
                    return $"A gold goal {Invalid}";
                var owner = Character(goal.CharacterId);
                // An unmapped character is checked as some character, so a bad entry is refused, not half read.
                var set = new SetGoldGoal(workspace, GoldGoalFor(goal.Id), goal.Name, goal.TargetCopper,
                    owner ?? (goal.CharacterId is null ? null : CharacterId.New()), goal.Deadline, goal.PaceWindowDays, goal.DailyMinutes);
                if (!validator.Validate(set).IsValid || !set.Decide(new GoldGoalBook(workspace, [], false)).TryGetResult(out var recorded))
                    return $"The gold goal \"{Shown(goal.Name)}\" {Invalid}";
                if (goal.CharacterId is not null && owner is null)
                {
                    skipped++;
                    _skippedGoldGoals.Add(goal.Id);
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                    continue;
                }

                Events.Add(At(new(workspace, recorded), goal.SetAt));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.GoldGoals, restored, skipped));
            return null;
        }

        string? AddCollectionGoals()
        {
            if (export.CollectionGoals is not { } goals) return null;
            if (goals.Length > WorkspaceImportLimits.MaxCollectionGoals) return $"The collection goals section {Invalid}";
            var validator = new SetCollectionGoalValidator();
            var seen = new HashSet<(CollectionKind, int)>();
            foreach (var goal in goals)
            {
                if (goal is null || !seen.Add((goal.Kind, goal.CollectibleId))) return $"A collection goal {Invalid}";
                var set = new SetCollectionGoal(workspace, goal.Kind, goal.CollectibleId, goal.BlockMinutes, goal.SharedRun);
                if (!validator.Validate(set).IsValid || !set.Handle(new CollectionGoalBook(workspace, [], false)).TryGetResult(out var recorded))
                    return $"A collection goal {Invalid}";
                Events.Add(new(workspace, recorded));
                if (goal.ManuallyAcquiredAt is { } acquiredAt)
                    Events.Add(At(new(workspace, new CollectionProgressMarked(goal.Kind, goal.CollectibleId, true)), acquiredAt));
            }

            if (goals.Length > 0) Sections.Add(new(WorkspaceImportSections.CollectionGoals, goals.Length, 0));
            return null;
        }

        string? AddReputationGoals()
        {
            if (export.ReputationGoals is not { } goals) return null;
            int restored = 0, skipped = 0;
            var validator = new SetReputationGoalValidator();
            var seen = new HashSet<(Guid, int)>();
            foreach (var goal in goals)
            {
                if (goal is null || goal.CharacterId == Guid.Empty || !seen.Add((goal.CharacterId, goal.Faction))) return $"A reputation goal {Invalid}";
                var owner = Character(goal.CharacterId);
                var set = new SetReputationGoal(workspace, owner ?? CharacterId.New(), goal.Faction, goal.Target);
                if (!validator.Validate(set).IsValid) return $"A reputation goal {Invalid}";
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                    continue;
                }

                Events.Add(At(new(owner, set.Event()), goal.SetAt));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.ReputationGoals, restored, skipped));
            return null;
        }

        string? AddGearUpgradeGoals()
        {
            if (export.GearUpgradeGoals is not { } goals) return null;
            int restored = 0, skipped = 0;
            var validator = new SetGearUpgradeGoalValidator();
            var seen = new HashSet<(Guid, int)>();
            foreach (var goal in goals)
            {
                // The character has one open goal per slot; two for one slot would leave whichever came last.
                if (goal is null || goal.CharacterId == Guid.Empty || !seen.Add((goal.CharacterId, goal.Slot))) return $"A gear upgrade goal {Invalid}";
                var owner = Character(goal.CharacterId);
                var set = new SetGearUpgradeGoal(workspace, owner ?? CharacterId.New(), goal.Slot, goal.ItemId, goal.PathKey);
                if (!validator.Validate(set).IsValid) return $"A gear upgrade goal {Invalid}";
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                    continue;
                }

                Events.Add(At(new(owner, set.Event()), goal.SetAt));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.GearUpgradeGoals, restored, skipped));
            return null;
        }

        string? AddAccountGoals()
        {
            if (export.AccountGoals is not { } goals) return null;
            if (goals.Length > GoalTree.MaximumGoals) return $"The account goals section {Invalid}";
            var byId = new Dictionary<Guid, AccountGoalExport>();
            foreach (var goal in goals)
            {
                if (goal is not { Name: not null, Target: not null, Owners: not null, DependsOn: not null } || goal.Id == Guid.Empty || !byId.TryAdd(goal.Id, goal) ||
                    goal.Owners.Length > GoalTree.MaximumOwners || goal.DependsOn.Length > GoalTree.MaximumDependencies ||
                    goal.Owners.Contains(Guid.Empty) || goal.Owners.Distinct().Count() != goal.Owners.Length ||
                    goal.ParentId == Guid.Empty || goal.DependsOn.Contains(Guid.Empty))
                    return $"An account goal {Invalid}";
            }

            // A link to a goal the file does not hold contradicts the file. A measure names a gold goal the file holds, or it refuses.
            var goldGoals = seed?.FileGoldGoals ?? (export.GoldGoals ?? []).OfType<GoldGoalExport>().Select(gold => gold.Id).ToHashSet();
            if (goals.Any(goal => (goal.ParentId is { } parent && !byId.ContainsKey(parent)) || goal.DependsOn.Any(dependency => !byId.ContainsKey(dependency)) ||
                    (goal.Target is { Measure: GoalMeasure.Gold, GoldGoalId: { } gold } && !goldGoals.Contains(gold))))
                return $"The account goals section {Invalid}";

            // Two graphs, each checked as the goal tree checks it. Sitting under a goal: one parent, no loop, defined parents first.
            var depths = new Dictionary<Guid, int>();
            foreach (var goal in goals)
            {
                var depth = 0;
                var seen = new HashSet<Guid> { goal.Id };
                var step = goal;
                while (step.ParentId is { } parent)
                {
                    if (!seen.Add(parent)) return $"The account goals section {Invalid}";
                    step = byId[parent];
                    depth++;
                }

                depths[goal.Id] = depth;
            }

            var byParent = goals.OrderBy(goal => depths[goal.Id]).ThenBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id).ToList();

            // Waiting on a goal: no loop, and a goal is linked after the goals it waits on. A parent may wait on its own child.
            var byDependency = new List<AccountGoalExport>();
            var linked = new HashSet<Guid>();
            var pending = goals.OrderBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id).ToList();
            while (pending.Count > 0)
            {
                var ready = pending.Where(goal => goal.DependsOn.All(linked.Contains)).ToList();
                if (ready.Count == 0) return $"The account goals section {Invalid}";
                foreach (var goal in ready)
                {
                    byDependency.Add(goal);
                    linked.Add(goal.Id);
                }

                pending.RemoveAll(goal => linked.Contains(goal.Id));
            }

            // The whole graph goes through the commands first. A character the file lacks stands in as a placeholder, so
            // that leaving the goal out later cannot hide a problem with its target, links or depth.
            var defineValidator = new DefineAccountGoalValidator();
            var linkValidator = new LinkAccountGoalValidator();
            var tree = seed?.Tree ?? new GoalTree(workspace, [], false);
            var defined = new Dictionary<Guid, AccountGoalDefined>();
            foreach (var goal in byParent.Where(goal => !AlreadyHeld(goal)))
            {
                var target = goal.Target is { Measure: GoalMeasure.Gold, GoldGoalId: { } gold } ? goal.Target with { GoldGoalId = GoldGoalFor(gold).Value } : goal.Target;
                var define = new DefineAccountGoal(workspace, AccountGoalFor(goal.Id), goal.Name, target, goal.Owners.Select(owner => Character(owner) ?? CharacterId.New()).ToArray(),
                    goal.Deadline, goal.ParentId is { } parentId ? AccountGoalFor(parentId) : null, null);
                if (!defineValidator.Validate(define).IsValid || !define.DecideDefinition(tree).TryGetResult(out var recorded))
                    return $"The account goal \"{Shown(goal.Name)}\" {Unplaceable}";
                defined[goal.Id] = recorded;
                tree = tree with { Goals = [.. tree.Goals, new AccountGoal(recorded.GoalId, recorded.Name, recorded.Target, recorded.Owners, recorded.Deadline, recorded.ParentId, [], goal.DefinedAt, null)] };
            }

            var links = new Dictionary<Guid, AccountGoalLinked>();
            foreach (var goal in byDependency.Where(goal => goal.DependsOn.Length > 0 && !AlreadyHeld(goal)))
            {
                var link = new LinkAccountGoal(workspace, AccountGoalFor(goal.Id), goal.ParentId is { } parentId ? AccountGoalFor(parentId) : null, goal.DependsOn.Select(AccountGoalFor).ToArray());
                if (!linkValidator.Validate(link).IsValid || !link.Handle(tree).TryGetResult(out var recorded))
                    return $"The account goal \"{Shown(goal.Name)}\" {Unplaceable}";
                links[goal.Id] = recorded;
                tree = tree with { Goals = [.. tree.Goals.Select(existing => existing.Id == recorded.GoalId ? existing with { ParentId = recorded.ParentId, DependsOn = recorded.DependsOn } : existing)] };
            }

            // Now the goals the file cannot place: for a character it lacks, or measuring a gold goal that was left out. What
            // sits under or waits on a left-out goal goes with it, so the tree has no dangling link.
            var leftOut = new HashSet<Guid>();
            var held = goals.Where(AlreadyHeld).Select(goal => goal.Id).ToHashSet();
            foreach (var goal in goals.Where(goal => !held.Contains(goal.Id)))
            {
                if (goal.Owners.Any(owner => Character(owner) is null))
                {
                    leftOut.Add(goal.Id);
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                }
                else if (goal.Target is { Measure: GoalMeasure.Gold, GoldGoalId: { } gold } && _skippedGoldGoals.Contains(gold))
                {
                    leftOut.Add(goal.Id);
                    Warn(WorkspaceImportWarnings.AccountGoalGoldGoalLeftOut);
                }
            }

            for (var grew = true; grew;)
            {
                grew = false;
                foreach (var goal in goals.Where(candidate => !leftOut.Contains(candidate.Id) && !held.Contains(candidate.Id) &&
                    ((candidate.ParentId is { } parent && leftOut.Contains(parent)) || candidate.DependsOn.Any(leftOut.Contains))))
                {
                    leftOut.Add(goal.Id);
                    Warn(WorkspaceImportWarnings.AccountGoalLinkedToLeftOut);
                    grew = true;
                }
            }

            // Replay order the reducer needs: every goal defined after its parent, then the dependencies, then the done marks.
            foreach (var goal in byParent.Where(goal => defined.ContainsKey(goal.Id) && !leftOut.Contains(goal.Id)))
            {
                Events.Add(At(new(workspace, defined[goal.Id]), goal.DefinedAt));
                _restoredAccountGoals.Add(goal.Id);
            }
            foreach (var goal in byDependency.Where(goal => links.ContainsKey(goal.Id) && !leftOut.Contains(goal.Id))) Events.Add(At(new(workspace, links[goal.Id]), goal.DefinedAt));
            foreach (var goal in byParent.Where(goal => goal.MarkedDoneAt is not null && defined.ContainsKey(goal.Id) && !leftOut.Contains(goal.Id)))
                Events.Add(At(new(workspace, new AccountGoalCompletionMarked(AccountGoalFor(goal.Id), true)), goal.MarkedDoneAt!.Value));

            if (goals.Length > 0) Sections.Add(new(WorkspaceImportSections.AccountGoals, goals.Length - held.Count - leftOut.Count, leftOut.Count));
            return null;
        }
    }
}
