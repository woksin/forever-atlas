using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Workshop.Production.Queue;

public record CraftQueueHolding(string CharacterName, string Location, string Knowledge, long Quantity);

public record CraftQueueMaterial(int ItemId, long Required, long InBags, long NotSeenInBags, CraftQueueHolding[] Elsewhere);

[ReadModel]
public record CraftQueueStep(int StepIndex, CraftQueueMaterial[] Materials)
{
    public static async Task<IEnumerable<CraftQueueStep>> CraftQueueForSavedPlan(
        WorkspaceId workspaceId, PlanId planId, Guid revision, IReadModels rm, AccountSnapshots snapshots)
    {
        var plan = await SavedPlan.FindInWorkspace(workspaceId, planId, rm);
        if (plan is null || plan.Revision != revision || plan.StepInputs is not { } inputs) return [];
        return MaterialsFor(plan, inputs, await snapshots.Read(workspaceId, rm));
    }

    // Indices still address the saved checklist, even when displaying restored plans in queue order.
    internal static IEnumerable<(CraftStep Craft, int StepIndex)> Ordered(ProductionPlan plan)
    {
        var offset = plan.Shopping.Count() + plan.Transfers.Count();
        return plan.CraftSteps.Select((craft, index) => (Craft: craft, StepIndex: offset + index))
            .OrderByDescending(row => row.Craft.IsIntermediate).ThenBy(row => row.Craft.Order);
    }

    static IEnumerable<CraftQueueStep> MaterialsFor(SavedPlan plan, PlanStepInput[] inputs, AccountSnapshot account)
    {
        var complete = plan.CompletedSteps.ToHashSet();
        var byStep = inputs.Where(input => input.Quantity > 0).ToLookup(input => input.StepIndex);
        var relevant = inputs.Select(input => input.ItemId).ToHashSet();
        var holdings = account.Holdings.Where(holding => relevant.Contains(holding.ItemId) && account.IsAvailableStock(holding) &&
            holding.Knowledge is Knowledge.Known or Knowledge.Stale).ToLookup(holding => holding.ItemId);
        var bagBudget = new BagBudget(holdings.SelectMany(item => item), account);
        foreach (var (craft, index) in Ordered(plan.Snapshot.Plan))
        {
            if (complete.Contains(index)) continue;
            var materials = byStep[index].GroupBy(input => input.ItemId).OrderBy(item => item.Key).Select(item =>
            {
                var required = item.Sum(input => input.Quantity);
                var inBags = craft.CrafterId is { } crafter ? bagBudget.Take(crafter, item.Key, required) : 0;
                var elsewhere = holdings[item.Key]
                    .Where(holding => IsHint(holding, craft.CrafterId))
                    .GroupBy(holding => (holding.CharacterId, holding.CharacterName, holding.Location, holding.Knowledge))
                    .Select(group => new CraftQueueHolding(group.Key.CharacterName, group.Key.Location, group.Key.Knowledge,
                        group.Sum(holding => holding.CharacterId == craft.CrafterId ? holding.Quantity : holding.TransferCandidateQuantity)))
                    .OrderBy(holding => holding.CharacterName, StringComparer.Ordinal).ThenBy(holding => holding.Location, StringComparer.Ordinal)
                    .ThenBy(holding => holding.Knowledge, StringComparer.Ordinal);
                return new CraftQueueMaterial(item.Key, required, inBags, required - inBags, [.. elsewhere]);
            });
            yield return new(index, [.. materials]);
        }
    }

    static bool IsHint(Holding holding, CharacterId? crafter) =>
        holding.CharacterId == crafter ? holding.Location != InventoryLocation.Bags || holding.Knowledge == Knowledge.Stale : holding.TransferCandidateQuantity > 0;

    sealed class BagBudget
    {
        readonly Dictionary<(CharacterId CharacterId, int ItemId), long> _bags;
        readonly Dictionary<int, long> _afterReserves;

        internal BagBudget(IEnumerable<Holding> holdings, AccountSnapshot account)
        {
            _bags = holdings.Where(holding => holding is { Location: InventoryLocation.Bags, Knowledge: Knowledge.Known })
                .GroupBy(holding => (holding.CharacterId, holding.ItemId))
                .ToDictionary(group => group.Key, group => group.Sum(holding => holding.Quantity));
            _afterReserves = _bags.GroupBy(bag => bag.Key.ItemId)
                .ToDictionary(group => group.Key, group => Math.Max(0, group.Sum(bag => bag.Value) - account.ReserveFor(group.Key)));
        }

        internal long Take(CharacterId crafter, int itemId, long required)
        {
            var key = (crafter, itemId);
            if (!_bags.TryGetValue(key, out var bags)) return 0;
            var inBags = Math.Min(required, Math.Min(bags, _afterReserves[itemId]));
            _bags[key] -= inBags;
            _afterReserves[itemId] -= inBags;
            return inBags;
        }
    }
}
