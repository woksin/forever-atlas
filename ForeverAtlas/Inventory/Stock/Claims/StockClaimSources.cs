using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Stock.Claims;

internal sealed class StockClaimSources
{
    readonly IReadOnlyDictionary<CharacterId, string> _owners;
    readonly IReadOnlySet<int> _keep;
    readonly ILookup<int, Floor> _restock;
    readonly ILookup<int, StockClaim> _crafts;
    readonly ILookup<int, WantedItem> _wanted;
    readonly ILookup<int, Floor> _goals;
    readonly ILookup<int, Floor> _reserves;
    readonly ILookup<int, StockClaim> _opportunities;
    readonly ILookup<int, StockClaim> _questNeeds;

    StockClaimSources(AccountSnapshot snapshot, StockIntent intent, WantedItem[] wanted, AccountGoal[] goals,
        IEnumerable<OpportunityPlans> opportunities)
    {
        _owners = snapshot.Characters.ToDictionary(character => character.Id, character => character.Name.Value);
        _keep = intent.Keep.ToHashSet();
        _restock = intent.Restock.Where(profile => _owners.ContainsKey(profile.CharacterId)).SelectMany(profile => profile.Items.Select(target =>
            (target.ItemId, Floor: new Floor("restock", target.Note, [profile.CharacterId], target.TargetQuantity))))
            .ToLookup(row => row.ItemId, row => row.Floor);
        _crafts = intent.Plans.OrderBy(plan => plan.Name?.Value, StringComparer.Ordinal).ThenBy(plan => plan.Id.Value)
            .SelectMany(plan => CraftClaims.ForPlan(plan, _owners)).ToLookup(row => row.ItemId, row => row.Claim);
        _wanted = wanted.Where(item => _owners.ContainsKey(item.OwnerId)).ToLookup(item => item.ItemId);
        _goals = goals.Where(IsItemGoal).OrderBy(goal => goal.Id.Value).Select(GoalFloor).Where(row => row.HasValue)
            .Select(row => row.GetValueOrDefault()).ToLookup(row => row.ItemId, row => row.Floor);
        _reserves = snapshot.Reserves.Where(reserve => reserve.Quantity > 0 || !string.IsNullOrWhiteSpace(reserve.Earmark))
            .ToLookup(reserve => reserve.ItemId, reserve => new Floor("reserve", reserve.Earmark, [], reserve.Quantity > 0 ? reserve.Quantity : null));
        _questNeeds = AltQuestItemObjective.From(snapshot.Characters, snapshot.Now)
            .Where(row => row.ClaimsStockAt(snapshot.Now))
            .ToLookup(row => row.Objective.ItemId!.Value, row => new StockClaim("questNeed", row.Objective.QuestTitle,
                [row.CharacterName], row.Objective.Need, row.Objective.Need ?? 0));
        _opportunities = opportunities.Where(plan => plan.HasActiveAllocations(snapshot.Now))
            .SelectMany(plan => plan.ItemClaims.Select(claim => (claim.ItemId, Claim: new StockClaim("opportunityPlan",
                plan.Scenario.Strategy, claim.CharacterId is { } id && _owners.TryGetValue(id, out var owner) ? [owner] : [],
                claim.Quantity, claim.Quantity)))).ToLookup(row => row.ItemId, row => row.Claim);
    }

    internal static async Task<StockClaimSources> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, StockIntent intent, IReadModels models)
    {
        var wanted = await models.GetInstanceById<WantedList>(workspaceId.Value);
        var tree = await models.GetInstanceById<GoalTree>(workspaceId.Value);
        return new(snapshot, intent, wanted?.Items ?? [], tree is { IsDeleted: false } ? tree.Goals : [],
            await OpportunityPlans.Read(workspaceId, models));
    }

    internal bool IsKeepListed(int itemId) => _keep.Contains(itemId);

    internal IEnumerable<StockClaim> ForItem(int itemId)
    {
        if (IsKeepListed(itemId)) yield return new("keepList", null, [], null, 0);
        foreach (var floor in FloorsFor(itemId)) yield return floor;
        foreach (var craft in _crafts[itemId]) yield return craft;
        foreach (var questNeed in _questNeeds[itemId]) yield return questNeed;
        foreach (var opportunity in _opportunities[itemId]) yield return opportunity;
        foreach (var item in _wanted[itemId]) yield return new("wanted", item.Note, [_owners[item.OwnerId]], null, 0);
    }

    IEnumerable<StockClaim> FloorsFor(int itemId)
    {
        var restock = _restock[itemId].ToDictionary(floor => floor.Owners[0], floor => floor.Quantity ?? 0);
        var stockFloor = restock.Values.Sum();
        foreach (var floor in _restock[itemId]) yield return Claim(floor, floor.Quantity ?? 0);

        // A scoped group shares the same floor. Different groups don't reuse extra goal units;
        // they may both reuse character restock that is already counted.
        foreach (var group in _goals[itemId].Where(goal => goal.Owners.Length > 0).GroupBy(goal => goal.Scope))
        {
            var covered = group.First().Owners.Sum(owner => restock.GetValueOrDefault(owner));
            foreach (var claim in AddToFloor(group.OrderByDescending(goal => goal.Quantity), covered))
            {
                stockFloor += claim.CountedQuantity;
                yield return claim;
            }
        }

        var workspaceFloors = _reserves[itemId].Concat(_goals[itemId].Where(goal => goal.Owners.Length == 0)
            .OrderByDescending(goal => goal.Quantity));
        foreach (var claim in AddToFloor(workspaceFloors, stockFloor)) yield return claim;
    }

    IEnumerable<StockClaim> AddToFloor(IEnumerable<Floor> floors, long covered)
    {
        foreach (var floor in floors)
        {
            var extra = Math.Max(0, (floor.Quantity ?? 0) - covered);
            covered += extra;
            yield return Claim(floor, extra);
        }
    }

    static bool IsItemGoal(AccountGoal goal) =>
        goal.MarkedDoneAt is null && goal.Target.Measure == GoalMeasure.ItemsHeld && goal.Target.ItemId is > 0;

    (int ItemId, Floor Floor)? GoalFloor(AccountGoal goal)
    {
        var active = goal.Owners.Where(_owners.ContainsKey).Distinct().OrderBy(owner => owner.Value).ToArray();
        if (goal.Owners.Length > 0 && active.Length == 0) return null;
        return (goal.Target.ItemId!.Value, new("goal", goal.Name, active, goal.Target.Amount is > 0 ? goal.Target.Amount : null));
    }

    StockClaim Claim(Floor floor, long counted) =>
        new(floor.Source, floor.Name, [.. floor.Owners.Select(owner => _owners[owner])], floor.Quantity, counted);

    sealed record Floor(string Source, string? Name, CharacterId[] Owners, long? Quantity)
    {
        internal string Scope => string.Join(",", Owners.Select(owner => owner.Value));
    }
}
