using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Selling.Advisor;

/// <param name="Bound">Whether the stack was observed as bound to its character. Null when the source does not say (ADR 0128).</param>
internal sealed record SellStack(CharacterDetail Character, int ItemId, int Number, int Quantity, Holding Holding, string? Source, SellProtection Protection,
    bool? Bound = null, long? VendorSellCopper = null, GroupLootTradeWindow? TradeWindow = null)
{
    internal bool IsCurrent(DateTimeOffset now) => Holding.Knowledge == Knowledge.Known && Holding.ObservedAt <= now;

    internal DateTimeOffset? ActiveTradeWindowEnd(DateTimeOffset now)
    {
        if (!IsCurrent(now) || TradeWindow is not { } window || !window.IsValid(Holding.ObservedAt)) return null;
        var end = window.ReadAt.AddSeconds(window.RemainingSeconds);
        return end > now ? end : null;
    }

    internal SellVendorEvidence? CapturedVendor(string? market) => this is { VendorSellCopper: { } copper, Holding.ObservedAt: { } at }
        ? new(market ?? string.Empty, ItemId, copper, "client-bag-bank", at) : null;
}

/// <param name="GearSet">The gear set the item is in, named with its owner when that is another character. Null when it is in none.</param>
internal readonly record struct SellProtection(bool KeepList, string? PlanName, bool RaidPrep, bool Reserve, string? GearSet = null)
{
    /// <summary>Within the owning character's restock target (ADR 0125).</summary>
    internal bool Restock { get; init; }

    internal bool QuestNeed { get; init; }

    internal bool IsProtected => KeepList || PlanName is not null || RaidPrep || Reserve || Restock || QuestNeed || GearSet is not null;

    internal IEnumerable<string> Reasons()
    {
        if (KeepList) yield return "On the workspace keep-list.";
        if (PlanName is not null) yield return "Reagent for an unfinished saved production plan.";
        if (RaidPrep) yield return "Required by a raid prep template or assignment.";
        if (Reserve) yield return "Protected by the workspace reserve (whole stack).";
        if (GearSet is not null) yield return $"In gear set {GearSet}.";
        if (QuestNeed) yield return "Needed for an observed quest objective.";
        if (Restock) yield return "Restock target: kept up to this character's target quantity (whole stack).";
    }
}

internal static class SellStock
{
    internal static async Task<AccountSnapshot> LoadSnapshot(WorkspaceId workspaceId, bool isDemo, IReadModels models, TimeProvider clock)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        // A real import into a demo workspace (or vice versa) is not stock for advice in the opposite mode.
        var characters = snapshot.Characters.Where(character => character.IsDemo == isDemo).ToArray();
        var characterIds = characters.Select(character => character.Id).ToHashSet();
        snapshot = snapshot with
        {
            Characters = characters,
            Holdings = [.. snapshot.Holdings.Where(holding => characterIds.Contains(holding.CharacterId))]
        };
        return snapshot;
    }

    internal static async Task<(SellStack[] Stacks, RestockProfile[] Restock, IReadOnlyList<SavedPlan> Plans)> LoadProtected(
        WorkspaceId workspaceId, AccountSnapshot snapshot, SellPreferences preferences, IReadModels models)
    {
        var plans = await models.Current<SavedPlan>(plan => plan.WorkspaceId == workspaceId && !plan.IsArchived);
        var raidPrep = await models.GetInstanceById<RaidPrepBook>(workspaceId.Value);
        // Compute protections over the entire workspace before applying a character filter.
        var gearSets = await models.Current<CharacterGearSets>(sets => sets.WorkspaceId == workspaceId);
        var profiles = await models.Current<RestockProfile>(profile => profile.WorkspaceId == workspaceId);
        var restock = EffectiveRestock.Apply(await RestockTemplateBook.Load(workspaceId, models), snapshot.Characters, profiles);
        var stacks = Protect(snapshot, plans, raidPrep, preferences.KeepItemIds, gearSets)
            .KeepRestockTargets(restock, snapshot.Now)
            .KeepQuestNeeds(snapshot)
            .ToArray();
        return (stacks, restock, plans);
    }

    internal static IEnumerable<SellStack> Protect(AccountSnapshot snapshot, IEnumerable<SavedPlan> savedPlans, RaidPrepBook? book, int[] keepItemIds,
        IEnumerable<CharacterGearSets>? gearSets = null)
    {
        var inGearSets = GearSetItems(snapshot, gearSets ?? []);
        var keep = keepItemIds.ToHashSet();
        var planned = savedPlans.OrderBy(plan => plan.Name?.Value, StringComparer.Ordinal)
            .SelectMany(plan => PlanNeeds.ReagentsNeeded(plan).Reagents.Keys.Select(itemId => (ItemId: itemId, Name: plan.Name?.Value ?? string.Empty)))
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
            var protection = new SellProtection(keep.Contains(stack.ItemId), planned.GetValueOrDefault(stack.ItemId), raidNeeded, false,
                GearSetOf(inGearSets, stack));
            if (!protection.IsProtected && reserves.GetValueOrDefault(stack.ItemId) > 0)
            {
                protection = protection with { Reserve = true };
                if (stack.IsCurrent(snapshot.Now)) reserves[stack.ItemId] -= stack.Quantity;
            }
            yield return stack with { Protection = protection };
        }
    }

    // An item in any imported gear set of the workspace is kept wherever it is held: set pieces are often banked or mailed between characters.
    internal static Dictionary<int, (CharacterId Owner, string OwnerName, string Set)[]> GearSetItems(AccountSnapshot snapshot, IEnumerable<CharacterGearSets> gearSets)
    {
        var owners = snapshot.Characters.ToDictionary(character => character.Id, character => character.Name.Value);
        return gearSets.Where(sets => owners.ContainsKey(sets.Id))
            .SelectMany(sets => sets.Sets.OrderBy(set => set.Name, StringComparer.Ordinal)
                .SelectMany(set => set.Slots.Where(slot => slot.ItemId is not null).Select(slot => (ItemId: slot.ItemId!.Value, sets.Id, set.Name))))
            .GroupBy(row => row.ItemId)
            .ToDictionary(group => group.Key, group => group.Select(row => (Owner: row.Id, OwnerName: owners[row.Id], Set: row.Name)).Distinct().ToArray());
    }

    static string? GearSetOf(Dictionary<int, (CharacterId Owner, string OwnerName, string Set)[]> inGearSets, SellStack stack) =>
        GearSetOf(inGearSets, stack.ItemId, stack.Character.Id);

    // Also the keep rule of the mail plan (Inventory/MailRouting), so both screens keep the same items.
    internal static string? GearSetOf(Dictionary<int, (CharacterId Owner, string OwnerName, string Set)[]> inGearSets, int itemId, CharacterId holder)
    {
        if (!inGearSets.TryGetValue(itemId, out var sets)) return null;
        var own = sets.FirstOrDefault(set => set.Owner == holder);
        if (own.Set is not null) return own.Set;
        var other = sets.OrderBy(set => set.OwnerName, StringComparer.Ordinal).First();
        return $"{other.Set} ({other.OwnerName})";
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
                        yield return new(character, item.ItemId, index, item.Quantity, holding, section.Source, default,
                            item.Bound, item.VendorSellCopper, item.TradeWindow);
                }
            }
        }
    }
}
