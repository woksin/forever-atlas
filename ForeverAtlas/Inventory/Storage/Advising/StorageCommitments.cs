using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Inventory.Storage.Advising;

/// <summary>Workspace-wide protections apply wherever an item is held, not just on the character who needs it.</summary>
sealed record StorageCommitments(
    IReadOnlyDictionary<int, long> PlanNeedsByItem, IReadOnlyDictionary<int, long> RestockNeedsByItem, IReadOnlySet<int> ProtectedItems)
{
    internal static StorageCommitments From(
        IEnumerable<SavedPlan> plans, IEnumerable<ItemReserve> reserves, IEnumerable<RestockProfile> restock,
        IEnumerable<CharacterGearSets> gearSets, IEnumerable<MailRoutingRule> routes)
    {
        var planNeeds = plans.SelectMany(plan => PlanNeeds.ReagentsNeeded(plan).Reagents)
            .Where(need => need.Value > 0).GroupBy(need => need.Key)
            .ToDictionary(item => item.Key, item => item.Sum(need => need.Value));
        var restockNeeds = restock.SelectMany(profile => profile.Items.Select(item => (profile.CharacterId, Item: item)))
            .GroupBy(row => (row.CharacterId, row.Item.ItemId))
            .Select(target => (target.Key.ItemId, Quantity: target.Max(row => row.Item.TargetQuantity)))
            .Where(target => target.Quantity > 0).GroupBy(target => target.ItemId)
            .ToDictionary(item => item.Key, item => item.Sum(target => (long)target.Quantity));

        // Protect explicit matches even if a rule cannot currently mail the item. Plan-following rules
        // are already covered by PlanNeeds. This does not choose a destination or simulate any routing.
        var protectedItems = reserves.Where(reserve => reserve.Quantity > 0 || !string.IsNullOrWhiteSpace(reserve.Earmark))
            .Select(reserve => reserve.ItemId).Concat(planNeeds.Keys).Concat(restockNeeds.Keys)
            .Concat(gearSets.SelectMany(character => character.Sets).SelectMany(set => set.Slots)
                .Where(slot => slot.ItemId.HasValue).Select(slot => slot.ItemId!.Value))
            .Concat(routes.SelectMany(rule => rule.ItemIds)).ToHashSet();

        return new(planNeeds, restockNeeds, protectedItems);
    }
}
