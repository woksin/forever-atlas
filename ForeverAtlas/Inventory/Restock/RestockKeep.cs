using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Market.Selling.Advisor;

namespace ForeverAtlas.Inventory.Restock;

/// <summary>
/// The Sell advisor's restock rule (ADR 0125): a character's bag and bank stacks of an item are kept until they cover
/// its target. Stacks are kept whole, as with the workspace reserve, and a stack kept for another reason counts
/// towards the target. A stale stack is kept without counting, since its quantity may no longer be there.
/// </summary>
internal static class RestockKeep
{
    internal static IEnumerable<SellStack> KeepRestockTargets(this IEnumerable<SellStack> stacks, IEnumerable<RestockProfile> profiles, DateTimeOffset now)
    {
        var remaining = profiles
            .SelectMany(profile => profile.Items.Select(item => (Key: (profile.CharacterId, item.ItemId), Target: (long)item.TargetQuantity)))
            .GroupBy(entry => entry.Key)
            .ToDictionary(group => group.Key, group => group.Max(entry => entry.Target));
        foreach (var stack in stacks)
        {
            var key = (stack.Character.Id, stack.ItemId);
            if (!stack.Holding.IsTransferable || remaining.GetValueOrDefault(key) <= 0)
            {
                yield return stack;
                continue;
            }

            if (stack.IsCurrent(now)) remaining[key] -= stack.Quantity;
            yield return stack with { Protection = stack.Protection with { Restock = true } };
        }
    }
}
