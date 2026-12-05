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
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Reputation.GoalSetting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

// Player-authored goals (ADR 0136, amended). Each entry goes through the validator of the command the screen uses and
// becomes the event that command records. Only open goals are in the file, so there is nothing to replay but their
// current state.
public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        GoldGoalId GoldGoalFor(Guid oldId) => new(ObservationIdentifier.For("imported-gold-goal", workspace, oldId.ToString("N")));

        AccountGoalId AccountGoalFor(Guid oldId) => new(ObservationIdentifier.For("imported-account-goal", workspace, oldId.ToString("N")));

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
                if (!validator.Validate(set).IsValid || !set.Handle(new GoldGoalBook(workspace, [], false)).TryGetResult(out var recorded))
                    return $"The gold goal \"{Shown(goal.Name)}\" {Invalid}";
                if (goal.CharacterId is not null && owner is null)
                {
                    skipped++;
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
                var set = new SetReputationGoal(owner ?? CharacterId.New(), goal.Faction, goal.Target);
                if (!validator.Validate(set).IsValid) return $"A reputation goal {Invalid}";
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                    continue;
                }

                Events.Add(At(new(owner, set.Handle()), goal.SetAt));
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
                var set = new SetGearUpgradeGoal(owner ?? CharacterId.New(), goal.Slot, goal.ItemId, goal.PathKey);
                if (!validator.Validate(set).IsValid) return $"A gear upgrade goal {Invalid}";
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                    continue;
                }

                Events.Add(At(new(owner, set.Handle()), goal.SetAt));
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

            // A link to a goal the file does not hold, or a goal that waits on itself, contradicts the file.
            if (goals.Any(goal => (goal.ParentId is { } parent && !byId.ContainsKey(parent)) || goal.DependsOn.Any(dependency => !byId.ContainsKey(dependency))))
                return $"The account goals section {Invalid}";

            // Parents and dependencies are replayed before the goals that name them. What cannot be placed is a cycle.
            var remaining = goals.OrderBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id).ToList();
            var ordered = new List<AccountGoalExport>();
            var placed = new HashSet<Guid>();
            while (remaining.Count > 0)
            {
                var ready = remaining.Where(goal => (goal.ParentId is not { } parent || placed.Contains(parent)) && goal.DependsOn.All(placed.Contains)).ToList();
                if (ready.Count == 0) return $"The account goals section {Invalid}";
                foreach (var goal in ready)
                {
                    ordered.Add(goal);
                    placed.Add(goal.Id);
                }

                remaining.RemoveAll(goal => placed.Contains(goal.Id));
            }

            // A goal for a character the file does not have is left out, and so is everything that sits under it or waits on it.
            var leftOut = new HashSet<Guid>();
            foreach (var goal in ordered)
            {
                if (goal.Owners.Any(owner => Character(owner) is null))
                {
                    leftOut.Add(goal.Id);
                    Warn(WorkspaceImportWarnings.GoalCharacterNotFound);
                }
                else if ((goal.ParentId is { } parent && leftOut.Contains(parent)) || goal.DependsOn.Any(leftOut.Contains))
                {
                    leftOut.Add(goal.Id);
                    Warn(WorkspaceImportWarnings.AccountGoalLinkedToLeftOut);
                }
            }

            var validator = new DefineAccountGoalValidator();
            var tree = new GoalTree(workspace, [], false);
            foreach (var goal in ordered.Where(goal => !leftOut.Contains(goal.Id)))
            {
                // A measure that names a gold goal follows it to its new id. A goal the file no longer holds stays unresolved, as it was.
                var target = goal.Target.Measure == GoalMeasure.Gold && goal.Target.GoldGoalId is { } gold && gold != Guid.Empty
                    ? goal.Target with { GoldGoalId = GoldGoalFor(gold).Value }
                    : goal.Target;
                var id = AccountGoalFor(goal.Id);
                var define = new DefineAccountGoal(workspace, id, goal.Name, target, goal.Owners.Select(owner => Character(owner)!).ToArray(), goal.Deadline,
                    goal.ParentId is { } parentId ? AccountGoalFor(parentId) : null, goal.DependsOn.Select(AccountGoalFor).ToArray());
                if (!validator.Validate(define).IsValid || !define.Handle(tree).TryGetResult(out var defined))
                    return $"The account goal \"{Shown(goal.Name)}\" {Invalid}";
                tree = tree with
                {
                    Goals = [.. tree.Goals, new AccountGoal(defined.GoalId, defined.Name, defined.Target, defined.Owners, defined.Deadline, defined.ParentId, defined.DependsOn, goal.DefinedAt, null)]
                };
                Events.Add(At(new(workspace, defined), goal.DefinedAt));
                if (goal.MarkedDoneAt is { } markedAt) Events.Add(At(new(workspace, new AccountGoalCompletionMarked(id, true)), markedAt));
            }

            if (goals.Length > 0) Sections.Add(new(WorkspaceImportSections.AccountGoals, goals.Length - leftOut.Count, leftOut.Count));
            return null;
        }
    }
}
