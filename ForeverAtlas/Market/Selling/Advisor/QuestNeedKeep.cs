using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Quests.ItemNeeds;

namespace ForeverAtlas.Market.Selling.Advisor;

internal static class QuestNeedKeep
{
    internal static IEnumerable<SellStack> KeepQuestNeeds(this IEnumerable<SellStack> stacks, AccountSnapshot snapshot)
    {
        var claims = AltQuestItemObjective.From(snapshot.Characters, snapshot.Now).Where(row => row.ClaimsStockAt(snapshot.Now))
            .GroupBy(row => row.Objective.ItemId!.Value)
            .ToDictionary(group => group.Key, group => (Remaining: group.Sum(row => (long)(row.Objective.Need ?? 0)),
                Unknown: group.Any(row => row.Objective.Need is null)));
        foreach (var stack in stacks)
        {
            if (stack.Protection.IsProtected || !claims.TryGetValue(stack.ItemId, out var claim) || (!claim.Unknown && claim.Remaining <= 0))
            {
                yield return stack;
                continue;
            }

            // Only dated, explicitly transferable copies can cover a workspace-wide quest claim.
            if (stack.IsCurrent(snapshot.Now) && stack.Holding.IsTransferable && stack.Bound == false)
                claims[stack.ItemId] = (claim.Remaining - stack.Quantity, claim.Unknown);
            yield return stack with { Protection = stack.Protection with { QuestNeed = true } };
        }
    }
}
