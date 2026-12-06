using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Reputation.Progress;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Planning;

internal static class TurnInPlans
{
    internal static TurnInPlan[] For(TurnInRecipe[] recipes, CharacterDetail character, AccountSnapshot stock, IEnumerable<ItemInfo> items, ReputationState? standing)
    {
        var catalog = items.Select(item => item.Observation).ToArray();
        var names = catalog.ToLookup(item => item.Name.Trim(), StringComparer.OrdinalIgnoreCase);
        var ids = catalog.ToLookup(item => item.ItemId);
        var holdings = stock.Holdings.ToLookup(row => row.ItemId);
        return [.. recipes.OrderBy(recipe => recipe.FactionId).Select(recipe =>
        {
            (int? id, string? name) = recipe.ItemId is { } itemId ? (itemId, ids[itemId].FirstOrDefault()?.Name) : Resolve(recipe, names);
            return Plan(recipe, id, name, character, stock, id is { } key ? holdings[key] : [], standing);
        })];
    }

    static TurnInPlan Plan(TurnInRecipe recipe, int? id, string? name, CharacterDetail character, AccountSnapshot stock,
        IEnumerable<Holding> holdings, ReputationState? standing)
    {
        var goal = GoalEvidence.For(recipe.FactionId, standing, stock.Now);
        if (id is null) return new(recipe, null, name, [], null, null, goal.IsSet, goal.ObservedAt, Shortfall(goal.Remaining, null), null);

        var pool = TurnInStock.For(stock, character, holdings);
        var handIns = pool.HasEvidence ? new TurnInRange(pool.Fresh / recipe.ItemsPerHandIn, pool.Possible / recipe.ItemsPerHandIn) : null;
        var rep = handIns is null ? null : new TurnInRange(handIns.Low * recipe.ReputationPerHandIn, handIns.High * recipe.ReputationPerHandIn);
        return new(recipe, id, name, pool.Evidence, handIns, rep, goal.IsSet, goal.ObservedAt, Shortfall(goal.Remaining, rep), Shopping(recipe, pool, goal));
    }

    static TurnInRange? Shortfall(int? remaining, TurnInRange? rep) => remaining switch
    {
        0 => new(0, 0),
        { } points when rep is not null => new(Math.Max(0, points - rep.High), Math.Max(0, points - rep.Low)),
        _ => null
    };

    static long? Shopping(TurnInRecipe recipe, TurnInStock pool, GoalEvidence goal) =>
        pool.Exact && goal.Current && goal.Remaining is > 0 ? ItemsMissing(goal.Remaining.Value, recipe, pool.Fresh) : null;

    static long ItemsMissing(int points, TurnInRecipe recipe, long available) =>
        Math.Max(0, ((points + (long)recipe.ReputationPerHandIn - 1) / recipe.ReputationPerHandIn) * recipe.ItemsPerHandIn - available);

    static (int? Id, string? Name) Resolve(TurnInRecipe recipe, ILookup<string, ItemInfoObservation> names)
    {
        var ids = names[recipe.ItemName!].Select(item => item.ItemId).Distinct().Take(2).ToArray();
        return (ids.Length == 1 ? ids[0] : null, recipe.ItemName);
    }

    sealed record GoalEvidence(bool IsSet, int? Remaining, DateTimeOffset? ObservedAt, bool Current)
    {
        public static GoalEvidence For(int factionId, ReputationState? standing, DateTimeOffset now)
        {
            if (standing is null || !standing.Goals.Any(goal => goal.Faction.Value == factionId)) return new(false, null, null, false);
            if (standing is { Completeness: SectionCompleteness.Unknown } || standing.ObservedAt > now) return new(true, null, null, false);
            var progress = ReputationEstimates.For(factionId, standing);
            var at = progress.Observed ? standing.ObservedAt : null;
            return new(true, progress.RemainingToGoal is >= 0 ? progress.RemainingToGoal : null, at,
                Knowledge.Of(standing.Completeness, at, now) == Knowledge.Known);
        }
    }
}
