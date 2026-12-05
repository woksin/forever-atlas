using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Market.Selling.Advisor;

internal sealed record SellStack(CharacterDetail Character, int ItemId, int Number, int Quantity, Holding Holding, string? Source, string[] KeepReasons)
{
    internal bool IsCurrent(DateTimeOffset now) => Holding.Knowledge == Knowledge.Known && Holding.ObservedAt <= now;
}

internal static class SellStock
{
    internal static IEnumerable<SellStack> Protect(AccountSnapshot snapshot, IEnumerable<SavedPlan> savedPlans, RaidPrepBook? book, int[] keepItemIds)
    {
        var keep = keepItemIds.ToHashSet();
        var planned = savedPlans.Where(plan => plan.CompletedSteps.Distinct().Count() < plan.Snapshot.StepCount)
            .SelectMany(plan => plan.Snapshot.Reagents.Select(reagent => reagent.ItemId)).ToHashSet();
        var raid = RaidItems(book);
        var transferableRaidItems = raid.Select(requirement => requirement.Item2).ToHashSet();
        var reserves = snapshot.Reserves.ToDictionary(reserve => reserve.ItemId, reserve => reserve.Quantity);
        foreach (var stack in Stacks(snapshot).OrderByDescending(stack => stack.IsCurrent(snapshot.Now))
                     .ThenByDescending(stack => stack.Holding.IsTransferable)
                     .ThenBy(stack => stack.Holding.Location == InventoryLocation.Bank ? 0 : 1)
                     .ThenBy(stack => stack.Character.Id.Value).ThenBy(stack => stack.Number))
        {
            var reasons = new List<string>();
            if (keep.Contains(stack.ItemId)) reasons.Add("On the workspace keep-list.");
            if (planned.Contains(stack.ItemId)) reasons.Add("Reagent for an unfinished saved production plan.");
            var raidNeeded = stack.Holding.IsTransferable ? transferableRaidItems.Contains(stack.ItemId)
                : raid.Contains((null, stack.ItemId)) || raid.Contains((stack.Character.Id, stack.ItemId));
            if (raidNeeded) reasons.Add("Required by a raid prep template or assignment.");
            if (reasons.Count == 0 && reserves.GetValueOrDefault(stack.ItemId) > 0)
            {
                reasons.Add("Protected by the workspace reserve (whole stack).");
                if (stack.IsCurrent(snapshot.Now)) reserves[stack.ItemId] -= stack.Quantity;
            }
            yield return stack with { KeepReasons = [.. reasons] };
        }
    }

    static HashSet<(CharacterId?, int)> RaidItems(RaidPrepBook? book)
    {
        if (book is not { IsDeleted: false }) return [];
        return book.Templates.SelectMany(template => template.Items.Select(item => (item.CharacterId, item.ItemId)))
            .Concat(book.Assignments.SelectMany(assignment => assignment.Items.Select(item => ((CharacterId?)assignment.CharacterId, item.ItemId))))
            .ToHashSet();
    }

    static IEnumerable<SellStack> Stacks(AccountSnapshot snapshot)
    {
        var holdings = snapshot.Holdings.Where(snapshot.IsAvailableStock)
            .ToDictionary(holding => (holding.CharacterId, holding.Location, holding.ItemId));
        foreach (var character in snapshot.Characters)
        {
            foreach (var (location, section) in new (string, InventorySection?)[]
            {
                (InventoryLocation.Bags, character.Bags), (InventoryLocation.Bank, character.Bank), (InventoryLocation.Mail, character.Mail)
            })
            {
                if (section?.Items is not { } items) continue;
                var index = 0;
                foreach (var item in items)
                {
                    index++;
                    if (item.Quantity > 0 && holdings.TryGetValue((character.Id, location, item.ItemId), out var holding))
                        yield return new(character, item.ItemId, index, item.Quantity, holding, section.Source, []);
                }
            }
        }
    }
}
