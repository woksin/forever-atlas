using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Progression.RaidPrep.Readiness;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.RaidPrep.PlanChecking;

public enum PlanCheckKind { Missing, Short, CannotCheck }

public enum PlanCheckReason { ItemNotObserved, StockNotConfirmed, SlotNotObserved, ClassNotObserved, ClassEligibilityUnavailable }

public enum PlanCheckActionCode { OpenMarketItem, ReviewInventory }

public record PlanCheckAction(PlanCheckActionCode Code, string Target);

public record PlanCheckProblem(
    PlanCheckKind Kind, int ItemId, string? ItemName, long Needed, long? Held, PlanCheckAction Action, PlanCheckReason? Reason = null);

public record PlanCheckSummary(string Headline, int Missing, int Short, int CannotCheck)
{
    internal static PlanCheckSummary Of(PlanCheckProblem[] problems)
    {
        var missing = problems.Count(problem => problem.Kind == PlanCheckKind.Missing);
        var shortCount = problems.Count(problem => problem.Kind == PlanCheckKind.Short);
        var cannotCheck = problems.Count(problem => problem.Kind == PlanCheckKind.CannotCheck);
        var breakdown = new[] { (missing, "missing"), (shortCount, "short"), (cannotCheck, "cannot check") }
            .Where(entry => entry.Item1 > 0).Select(entry => FormattableString.Invariant($"{entry.Item1} {entry.Item2}"));
        var headline = problems.Length switch
        {
            0 => "No item problems found",
            1 => $"1 problem: {string.Join(", ", breakdown)}",
            var total => FormattableString.Invariant($"{total} problems: {string.Join(", ", breakdown)}"),
        };
        return new(headline, missing, shortCount, cannotCheck);
    }
}

/// <summary>An item check for one assigned raid prep checklist; no stock is reserved or changed.</summary>
[ReadModel]
public record RaidPrepPlanCheck(WorkspaceId WorkspaceId, RaidPrepAssignmentId AssignmentId, int PlannedRuns, PlanCheckSummary Summary, PlanCheckProblem[] Problems)
{
    internal const int MaximumRuns = 999;

    public static async Task<RaidPrepPlanCheck?> CheckRaidPrepAssignment(WorkspaceId workspaceId, RaidPrepAssignmentId assignmentId,
        int plannedRuns, IReadModels models, TimeProvider clock)
    {
        if (plannedRuns is < 1 or > MaximumRuns) return null;
        if (await FindAssignment(workspaceId, assignmentId, models) is not { } selection) return null;
        var (_, assignment) = selection;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        if (snapshot.Characters.FirstOrDefault(character => character.Id == assignment.CharacterId) is not { } character) return null;

        var groupBook = await models.GetInstanceById<ConsumableGroupBook>(workspaceId.Value);
        var requirements = Requirements(assignment.Items, new GroupTargets(groupBook?.Groups ?? []));
        var stock = RaidPrepStock.For(character, snapshot, snapshot.Now);
        var itemIds = requirements.SelectMany(requirement => requirement.StockItemIds).Distinct().ToArray();
        var holdings = itemIds.ToDictionary(id => id, id => ToPlanStock(stock.Evaluate(new RaidPrepRequirement(id, string.Empty, 1))));
        var catalog = (await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId && itemIds.Contains(item.Observation.ItemId)))
            .ToDictionary(item => item.Observation.ItemId, item => item.Observation);
        var problems = PlanChecker.Check(new(plannedRuns, requirements, []), new(character.Id, character.Class), holdings, catalog);
        return new(workspaceId, assignmentId, plannedRuns, PlanCheckSummary.Of(problems), problems);
    }

    internal static async Task<(WorkspaceContents Workspace, RaidPrepAssignment Assignment)?> FindAssignment(
        WorkspaceId workspaceId, RaidPrepAssignmentId assignmentId, IReadModels models)
    {
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;
        if (await models.GetInstanceById<RaidPrepBook>(workspaceId.Value) is not { IsDeleted: false } book) return null;
        var assignment = book.Assignments.FirstOrDefault(assignment => assignment.Id == assignmentId);
        if (assignment is not { Items.Length: > 0 }) return null;
        return await AllowsAssignment(workspaceId, assignment, models) ? (workspace, assignment) : null;
    }

    static async Task<bool> AllowsAssignment(WorkspaceId workspaceId, RaidPrepAssignment assignment, IReadModels models) =>
        assignment.RaidPlanId is not { } planId ||
        (await RaidPlan.RaidPlanById(workspaceId, planId, models) is { Cancelled: false } raid &&
            (!raid.Characters.Any() || raid.Characters.Contains(assignment.CharacterId)));

    // Raid prep treats members of a substitution group as one requirement with the highest member target.
    internal static PlanRequirement[] Requirements(RaidPrepRequirement[] items, GroupTargets groups) =>
        [.. items.Where(item => !groups.Includes(item.ItemId))
            .Select(item => new PlanRequirement(item.ItemId, item.ItemName, item.RequiredQuantity, [item.ItemId])),
         .. groups.Grouped(items, item => item.ItemId).Select(group =>
            new PlanRequirement(group.First().ItemId, group.Key.Name, group.Max(item => item.RequiredQuantity), group.Key.ItemIds))];

    // MissingQuantity has a value only when every policy-counted section can confirm an exact count.
    static PlanStock ToPlanStock(RaidPrepItemReadiness item) => new(item.FreshUsableQuantity, item.MissingQuantity.HasValue);
}
