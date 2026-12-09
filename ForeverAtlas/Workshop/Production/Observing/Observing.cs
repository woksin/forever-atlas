using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Workshop.Production.Observing;

/// <summary>A positive bags/bank observation, not an allocation, a completed step, or proof of absence.</summary>
[ReadModel]
public record PlanHoldingHint(ItemKey ItemId, long ObservedQuantity, long StaleQuantity)
{
    public static async Task<IEnumerable<PlanHoldingHint>> HoldingsForSavedPlan(
        WorkspaceId workspaceId, PlanId planId, Guid revision, IReadModels rm, TimeProvider clock)
    {
        var plan = await SavedPlan.FindInWorkspace(workspaceId, planId, rm);
        if (plan is null || plan.Revision != revision)
        {
            return [];
        }

        var items = plan.Snapshot.Reagents.Select(line => line.ItemId)
            .Concat(plan.Snapshot.Plan.Shopping.Select(line => line.ItemId)).ToHashSet();
        if (items.Count == 0)
        {
            return [];
        }

        var stock = await AccountSnapshot.Load(workspaceId, rm, clock);
        return [.. stock.Holdings
            .Where(holding => holding.IsTransferable && items.Contains(holding.ItemId) && holding.Knowledge is Knowledge.Known or Knowledge.Stale)
            .GroupBy(holding => holding.ItemId)
            .Select(group => new PlanHoldingHint(group.Key, group.Sum(holding => holding.Quantity),
                group.Where(holding => holding.Knowledge == Knowledge.Stale).Sum(holding => holding.Quantity)))];
    }
}
