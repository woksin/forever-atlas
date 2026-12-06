using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Substitutions;

namespace ForeverAtlas.Inventory.Restock.Shortfall;

internal static class GroupedRestock
{
    internal static ConsumableNeed[] Needs(RestockProfile profile, CharacterDetail character, GroupTargets groups, DateTimeOffset now)
    {
        var bags = RestockShortfalls.Counted.From(InventoryLocation.Bags, character.Bags, now);
        var bank = RestockShortfalls.Counted.From(InventoryLocation.Bank, character.Bank, now);
        return [.. groups.Grouped(profile.Items, item => item.ItemId).Select(group =>
        {
            var target = group.OrderBy(item => profile.EvidenceFor(item.ItemId).IsTemplate).ThenByDescending(item => item.TargetQuantity).First();
            return Need(group.Key, target.TargetQuantity, bags, bank);
        })];
    }

    static long? Combine(long? bags, long? bank) => bags is null && bank is null ? null : bags.GetValueOrDefault() + bank.GetValueOrDefault();

    static ConsumableNeed Need(ConsumableGroup group, int target, RestockShortfalls.Counted bags, RestockShortfalls.Counted bank)
    {
        ConsumableMemberStock[] members = [.. group.ItemIds.Select(item => new ConsumableMemberStock(item, Combine(bags.Of(item), bank.Of(item))))];
        var observed = ConsumableNeed.Observed(members);
        long? shortfall = observed >= target ? 0L : bags.IsComplete && bank.IsComplete ? target - observed.GetValueOrDefault() : null;
        var evidence = new[] { bags.Section, bank.Section }.Where(section => section.Knowledge != Knowledge.Unknown).ToArray();
        var age = evidence.Select(section => section.ObservedAt).Min();
        return new(group, target, members, observed, shortfall, age)
        {
            StockIsStale = evidence.Any(section => section.Knowledge == Knowledge.Stale)
        };
    }
}
