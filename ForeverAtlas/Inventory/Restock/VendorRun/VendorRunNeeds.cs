using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Inventory.Restock.VendorRun;

internal sealed record VendorRunNeed(int ItemId, string? Name, long RestockQuantity, long WorkshopQuantity);

internal static class VendorRunNeeds
{
    internal static IEnumerable<VendorRunNeed> For(CharacterDetail shopper, RestockProfile? profile,
        IEnumerable<SavedPlan> plans, HashSet<CharacterId> members, DateTimeOffset now, GroupTargets? groups = null)
    {
        if (profile is not null)
        {
            foreach (var line in RestockShortfalls.Compare(profile, shopper, now).Lines)
                if (line.Shortfall is > 0 && groups?.Includes(line.ItemId) != true) yield return new(line.ItemId, line.ItemName, line.Shortfall.Value, 0);
        }

        foreach (var plan in plans.Where(PlanNeeds.IsUnfinished))
        {
            // Shopping checklist rows are plan-wide, not per craft step. The producer owns this shopping list.
            if (plan.Snapshot.Plan.ProducerId is not { } buyer || !members.Contains(buyer)) continue;
            var complete = plan.CompletedSteps.ToHashSet();
            foreach (var (line, index) in plan.Snapshot.Plan.Shopping.Select((row, index) => (row, index)))
                if (!complete.Contains(index) && line.Quantity > 0) yield return new(line.ItemId, line.Name, 0, line.Quantity);
        }
    }
}
