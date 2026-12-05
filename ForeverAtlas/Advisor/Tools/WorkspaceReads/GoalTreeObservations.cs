using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Overview;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    const int MaximumGoalSteps = GoalTree.MaximumOwners + 1;
    static readonly Dictionary<GoalStepKind, (string Text, string Screen)> _stepDescriptions = new()
    {
        [GoalStepKind.ImportObservation] = ("Import a newer observation.", "Welcome"),
        [GoalStepKind.SetGoldGoal] = ("Set or choose a gold goal.", "Ledger"),
        [GoalStepKind.ReviewGoldPace] = ("Review the observed gold pace.", "Ledger"),
        [GoalStepKind.FarmGold] = ("Review farming options for this goal.", "Farming"),
        [GoalStepKind.LevelCharacter] = ("Work on the remaining levels.", "Progression"),
        [GoalStepKind.EarnReputation] = ("Work on the missing reputation standings.", "Progression"),
        [GoalStepKind.RaiseProfession] = ("Raise the profession skill.", "Professions"),
        [GoalStepKind.TransferFromCharacter] = ("Review observed transferable stock.", "Inventory"),
        [GoalStepKind.BuyOnMarket] = ("Check the market for the missing items.", "Market"),
        [GoalStepKind.CraftInWorkshop] = ("Check whether the missing items can be crafted.", "Workshop"),
        [GoalStepKind.AddCollectionTarget] = ("Choose a collection target.", "Guide"),
        [GoalStepKind.PlanCollection] = ("Plan the collection target.", "Guide"),
        [GoalStepKind.MarkDone] = ("Mark the goal done when complete.", "Account Goals"),
        [GoalStepKind.ShoppingNeed] = ("Review this shopping need:", "Workshop"),
        [GoalStepKind.MailRoute] = ("Review the mail route to:", "Inventory"),
        [GoalStepKind.RestockTarget] = ("Review the restock target for:", "Inventory"),
        [GoalStepKind.Recipe] = ("Review this recipe:", "Workshop"),
        [GoalStepKind.ProductionPlan] = ("Continue this production plan:", "Workshop"),
        [GoalStepKind.FarmRoute] = ("Review this recorded farm route:", "Farming")
    };

    public async Task<ObservationPage<AccountGoalObservation>> AccountGoals(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var tree = (await First(GoalTreeOverview.GoalTreeInWorkspace(scope.WorkspaceId, _models, _clock), token)).Single();
        var roster = await _models.Current<CharacterDirectoryEntry>(row => row.WorkspaceId == scope.WorkspaceId && row.RetiredAt == null).WaitAsync(token);
        var names = roster.ToDictionary(row => row.Id, row => row.Name.Value);
        var rows = tree.Goals.OrderBy(goal => goal.GoalId.Value).Select(goal => AccountGoal(goal, names));
        return Observations(rows, page, new("Forever Atlas account goals and retained observations", tree.EvaluatedAt, tree.ContainsDemoData));
    }

    static AccountGoalObservation AccountGoal(AccountGoalProgress goal, IReadOnlyDictionary<CharacterId, string> names) => new(
        goal.GoalId.Value, goal.ParentId?.Value, Clip(goal.Name), goal.State.ToString(), goal.Target.Measure.ToString(),
        goal.Observed, goal.Required, Shortfall(goal), goal.IsLowerBound, goal.OldestObservedAt, ClipText(goal.SubjectName),
        goal.SubjectMissing, goal.Deadline, goal.IsOverdue, goal.Owners.Count(), goal.UnknownOwners,
        [.. goal.Owners.Take(GoalTree.MaximumOwners).Where(names.ContainsKey).Select(id => new GoalOwnerObservation(id.Value, Clip(names[id])))],
        [.. goal.WaitingOn.Take(GoalTree.MaximumDependencies).Select(id => id.Value)],
        [.. goal.NextSteps.Take(MaximumGoalSteps).Select(step => NextStep(step, names))]);

    static long? Shortfall(AccountGoalProgress goal) => goal.Observed is { } observed && goal.Required is { } required
        ? Math.Max(0, required - observed) : null;

    static GoalNextStepObservation NextStep(GoalStep step, IReadOnlyDictionary<CharacterId, string> names)
    {
        var (text, screen) = _stepDescriptions.GetValueOrDefault(step.Kind, ("Review this goal.", "Account Goals"));
        var character = step.CharacterId is { } id && names.TryGetValue(id, out var name) ? new GoalOwnerObservation(id.Value, Clip(name)) : null;
        return new(Clip(step.Name is { } label ? $"{text} {label}" : text), Clip(screen), character, step.ItemId, step.Amount);
    }
}

public sealed record AccountGoalObservation(Guid GoalId, Guid? ParentId, string Name, string State, string Measure, long? Observed,
    long? Required, long? Shortfall, bool IsLowerBound, DateTimeOffset? OldestObservedAt, string? SubjectName, bool SubjectMissing,
    DateTimeOffset? Deadline, bool IsOverdue, int OwnerCount, int UnknownOwners, GoalOwnerObservation[] Owners, Guid[] WaitingOn,
    GoalNextStepObservation[] NextSteps);
public sealed record GoalOwnerObservation(Guid CharacterId, string Name);
public sealed record GoalNextStepObservation(string Text, string TargetScreen, GoalOwnerObservation? Character, int? ItemId, long? Amount);
