using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Market.Selling.Advisor;

internal sealed record SellStack(CharacterDetail Character, int ItemId, int Number, int Quantity, Holding Holding, string? Source, SellProtection Protection)
{
    internal bool IsCurrent(DateTimeOffset now) => Holding.Knowledge == Knowledge.Known && Holding.ObservedAt <= now;
}

internal readonly record struct SellProtection(bool KeepList, string? PlanName, bool RaidPrep, bool Reserve)
{
    /// <summary>Within the owning character's restock target (ADR 0125).</summary>
    internal bool Restock { get; init; }

    internal bool IsProtected => KeepList || PlanName is not null || RaidPrep || Reserve || Restock;

    internal IEnumerable<string> Reasons()
    {
        if (KeepList) yield return "On the workspace keep-list.";
        if (PlanName is not null) yield return "Reagent for an unfinished saved production plan.";
        if (RaidPrep) yield return "Required by a raid prep template or assignment.";
        if (Reserve) yield return "Protected by the workspace reserve (whole stack).";
        if (Restock) yield return "Restock target: kept up to this character's target quantity (whole stack).";
    }
}

internal static class SellStock
{
    internal static IEnumerable<SellStack> Protect(AccountSnapshot snapshot, IEnumerable<SavedPlan> savedPlans, RaidPrepBook? book, int[] keepItemIds)
    {
        var keep = keepItemIds.ToHashSet();
        var planned = savedPlans.Where(plan => plan.CompletedSteps.Distinct().Count() < plan.Snapshot.StepCount)
            .OrderBy(plan => plan.Name, StringComparer.Ordinal)
            .SelectMany(plan => plan.Snapshot.Reagents.Select(reagent => (reagent.ItemId, plan.Name)))
            .GroupBy(reagent => reagent.ItemId).ToDictionary(group => group.Key, group => group.First().Name);
        var raid = RaidItems(book);
        var transferableRaidItems = raid.Select(requirement => requirement.Item2).ToHashSet();
        var reserves = snapshot.Reserves.ToDictionary(reserve => reserve.ItemId, reserve => reserve.Quantity);
        foreach (var stack in Stacks(snapshot).OrderByDescending(stack => stack.IsCurrent(snapshot.Now))
                     .ThenByDescending(stack => stack.Holding.IsTransferable)
                     .ThenBy(stack => stack.Holding.Location == InventoryLocation.Bank ? 0 : 1)
                     .ThenBy(stack => stack.Character.Id.Value).ThenBy(stack => stack.Number))
        {
            var raidNeeded = stack.Holding.IsTransferable ? transferableRaidItems.Contains(stack.ItemId)
                : raid.Contains((null, stack.ItemId)) || raid.Contains((stack.Character.Id, stack.ItemId));
            var protection = new SellProtection(keep.Contains(stack.ItemId), planned.GetValueOrDefault(stack.ItemId), raidNeeded, false);
            if (!protection.IsProtected && reserves.GetValueOrDefault(stack.ItemId) > 0)
            {
                protection = protection with { Reserve = true };
                if (stack.IsCurrent(snapshot.Now)) reserves[stack.ItemId] -= stack.Quantity;
            }
            yield return stack with { Protection = protection };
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
                        yield return new(character, item.ItemId, index, item.Quantity, holding, section.Source, default);
                }
            }
        }
    }
}
