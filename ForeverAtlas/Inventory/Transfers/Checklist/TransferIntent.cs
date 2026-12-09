using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Transfers.Checklist;

internal sealed class TransferIntent
{
    readonly ILookup<CharacterId, TransferNeed> _needs;
    readonly ILookup<int, ScopedStockFloor> _sharedFloors;

    TransferIntent(RestockProfile[] restock, SavedPlan[] plans, AccountGoal[] goals, HashSet<CharacterId> active)
    {
        Restock = restock;
        Plans = plans;
        var floors = goals.Where(goal => goal.MarkedDoneAt is null && goal.Target.Measure == GoalMeasure.ItemsHeld &&
                goal.Target.ItemId is > 0 && goal.Target.Amount is > 0)
            .Select(goal => new ScopedStockFloor(goal.Target.ItemId!.Value, goal.Target.Amount!.Value,
                [.. goal.Owners.Where(active.Contains).Distinct()])).ToArray();
        _sharedFloors = floors.Where(floor => floor.Owners.Length > 1).ToLookup(floor => floor.ItemId);
        _needs = restock.Where(profile => active.Contains(profile.CharacterId)).SelectMany(profile => profile.Items.Select(target =>
                new IntentRow(profile.CharacterId, target.ItemId, target.ItemName, target.TargetQuantity, 0, 0)))
            .Concat(floors.Where(floor => floor.Owners.Length == 1).Select(floor => new IntentRow(floor.Owners[0], floor.ItemId, null, 0, floor.Quantity, 0)))
            .Concat(plans.SelectMany(plan => CraftInputs(plan, active)))
            .GroupBy(row => (row.Owner, row.ItemId))
            .Select(group => (group.Key.Owner, Need: new TransferNeed(group.Key.ItemId,
                group.Select(row => row.ItemName).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name)),
                group.Max(row => row.Restock), group.Max(row => row.Goal), group.Sum(row => row.Craft))))
            .Where(row => row.Need.Quantity > 0).ToLookup(row => row.Owner, row => row.Need);
    }

    internal RestockProfile[] Restock { get; }
    internal SavedPlan[] Plans { get; }

    internal static async Task<TransferIntent> Load(WorkspaceId workspaceId, CharacterDetail[] roster, IReadModels models)
    {
        var profiles = await models.Current<RestockProfile>(row => row.WorkspaceId == workspaceId);
        var restock = EffectiveRestock.Apply(await RestockTemplateBook.Load(workspaceId, models), roster, profiles);
        var plans = await models.Current<SavedPlan>(row => row.WorkspaceId == workspaceId && !row.IsArchived);
        var tree = await models.GetInstanceById<GoalTree>(workspaceId.Value);
        return new(restock, [.. plans], tree is { IsDeleted: false } ? tree.Goals : [], roster.Select(row => row.Id).ToHashSet());
    }

    internal IEnumerable<TransferNeed> ForRecipient(CharacterId recipient) => _needs[recipient].OrderBy(need => need.ItemId);
    internal TransferNeed? NeedFor(CharacterId recipient, int itemId) => _needs[recipient].FirstOrDefault(need => need.ItemId == itemId);
    internal IEnumerable<ScopedStockFloor> SharedFloorsFor(int itemId) => _sharedFloors[itemId];

    static IEnumerable<IntentRow> CraftInputs(SavedPlan plan, HashSet<CharacterId> active)
    {
        if (!PlanNeeds.IsUnfinished(plan)) return [];
        var firstCraft = plan.Snapshot.Plan.Shopping.Count() + plan.Snapshot.Plan.Transfers.Count();
        var steps = plan.Snapshot.Plan.CraftSteps.Select((step, index) =>
            (Index: firstCraft + index, Owner: step.CrafterId ?? plan.Snapshot.Inputs.CrafterId)).ToArray();
        var done = plan.CompletedSteps.ToHashSet();
        var open = steps.Where(step => step.Owner is not null && active.Contains(step.Owner) && !done.Contains(step.Index))
            .ToDictionary(step => step.Index, step => step.Owner!);
        if (open.Count == 0) return [];

        if (plan.StepInputs is { } inputs)
            return inputs.Where(input => input.Quantity > 0 && open.ContainsKey(input.StepIndex))
                .Select(input => new IntentRow(open[input.StepIndex], input.ItemId, null, 0, 0, input.Quantity));

        var owner = open.Values.First();
        return steps.All(step => step.Owner == owner) ? LegacyInputs(plan, owner) : [];
    }

    // The legacy total cannot be assigned to an individual craft step or divided among crafters.
    static IEnumerable<IntentRow> LegacyInputs(SavedPlan plan, CharacterId owner) =>
        PlanNeeds.ReagentsNeeded(plan).Reagents.Where(reagent => reagent.Value > 0)
            .Select(reagent => new IntentRow(owner, reagent.Key, null, 0, 0, reagent.Value));

    sealed record IntentRow(CharacterId Owner, int ItemId, string? ItemName, long Restock, long Goal, long Craft);
}

internal sealed record ScopedStockFloor(int ItemId, long Quantity, CharacterId[] Owners);
