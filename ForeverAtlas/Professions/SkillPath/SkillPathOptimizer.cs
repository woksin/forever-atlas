using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Recipes.Bands;

namespace ForeverAtlas.Professions.SkillPath;

public record SkillPathRequest(
    string ProfessionKey,
    int CurrentSkill,
    int TargetSkill,
    IReadOnlySet<int> KnownRecipeIds,
    bool IncludeLearnable,
    string Objective);

public record SkillPathStep(CatalogRecipe Recipe, int Skill, decimal Chance, decimal GrossPerCraft, decimal RecoveryPerCraft)
{
    public bool UsesObservedBand { get; init; }
}

public record SkillPathRoute(IReadOnlyList<SkillPathStep> Steps, IReadOnlyList<CatalogRecipe> Learned, int ReachedSkill, decimal Score);

/// <summary>
/// Skill path optimizer, first version (spec §12.2). Each skill point is a stage: the expected number of crafts
/// for one point is 1/p at that skill, so the expected cost of the point is cost per craft divided by p. The
/// cheapest recipe is chosen again at every skill level, and the set of recipes worth learning is searched
/// exhaustively so a training cost is paid only when the route earns it back. Pure and deterministic.
/// </summary>
public static class SkillPathOptimizer
{
    public const string NetObjective = "net";
    public const string GrossObjective = "gross";

    // Two to the power of this many subsets are searched; more learnable recipes than this are cut by required skill.
    const int MaxLearnable = 10;

    public static SkillPathRoute Plan(SkillPathRequest request, CraftCosting costing) =>
        Plan(request, costing, SyntheticCatalog.RecipesOf(request.ProfessionKey));

    internal static SkillPathRoute Plan(SkillPathRequest request, CraftCosting costing, IEnumerable<CatalogRecipe> recipes,
        Func<CatalogRecipe, decimal>? recovery = null, IReadOnlyDictionary<int, string>? observedBands = null)
    {
        var candidates = Candidates(recipes, costing, recovery ?? Recovery).ToArray();
        var known = candidates.Where(candidate => request.KnownRecipeIds.Contains(candidate.Recipe.RecipeId)).ToArray();
        var learnable = request.IncludeLearnable
            ? candidates
                .Where(candidate => !candidate.Recipe.IsObserved && !request.KnownRecipeIds.Contains(candidate.Recipe.RecipeId) &&
                    candidate.Recipe.RequiredSkill < request.TargetSkill)
                .OrderBy(candidate => candidate.Recipe.RequiredSkill).ThenBy(candidate => candidate.Recipe.RecipeId)
                .Take(MaxLearnable)
                .ToArray()
            : [];

        SkillPathRoute? best = null;
        for (var subset = 0; subset < 1 << learnable.Length; subset++)
        {
            var learned = learnable.Where((_, index) => (subset & (1 << index)) != 0).ToArray();
            var route = Walk(request, [.. known, .. learned], [.. learned.Select(candidate => candidate.Recipe)], observedBands);
            if (best is null || route.ReachedSkill > best.ReachedSkill ||
                (route.ReachedSkill == best.ReachedSkill && route.Score < best.Score))
            {
                best = route;
            }
        }

        return best!;
    }

    /// <summary>
    /// Every recipe of the profession that can be costed and repeated. Cooldown recipes cannot be repeated for skill.
    /// </summary>
    public static IEnumerable<(CatalogRecipe Recipe, decimal Gross, decimal Recovery)> Candidates(string professionKey, CraftCosting costing) =>
        Candidates(SyntheticCatalog.RecipesOf(professionKey), costing, Recovery);

    static IEnumerable<(CatalogRecipe Recipe, decimal Gross, decimal Recovery)> Candidates(
        IEnumerable<CatalogRecipe> recipes, CraftCosting costing, Func<CatalogRecipe, decimal> recovery)
    {
        foreach (var recipe in recipes.Where(recipe => recipe.CooldownGroup is null))
        {
            if (costing.CostOf(recipe) is { } gross)
            {
                yield return (recipe, gross, recovery(recipe));
            }
        }
    }

    /// <summary>
    /// The certain recovery of one craft: selling the output to a vendor. Auction sales are not assumed.
    /// </summary>
    public static decimal Recovery(CatalogRecipe recipe) =>
        (SyntheticCatalog.Item(recipe.Output.ItemId)?.VendorSellCopper ?? 0) * recipe.Output.Quantity;

    public static decimal Metric(string objective, decimal gross, decimal recovery) =>
        objective == GrossObjective ? gross : gross - recovery;

    static SkillPathRoute Walk(
        SkillPathRequest request,
        (CatalogRecipe Recipe, decimal Gross, decimal Recovery)[] available,
        IReadOnlyList<CatalogRecipe> learned,
        IReadOnlyDictionary<int, string>? observedBands)
    {
        var steps = new List<SkillPathStep>();
        var score = learned.Sum(recipe => (decimal)(recipe.TrainingCostCopper ?? 0));
        var skill = request.CurrentSkill;
        for (; skill < request.TargetSkill; skill++)
        {
            SkillPathStep? choice = null;
            var choiceScore = 0m;
            foreach (var (recipe, gross, recovery) in available)
            {
                var band = skill == request.CurrentSkill ? observedBands?.GetValueOrDefault(recipe.RecipeId) : null;
                var chance = band is null ? SkillColor.Chance(recipe, skill) : ObservedSkillBands.EstimatedChance(band);
                if (chance <= 0m)
                {
                    continue;
                }

                var perPoint = Metric(request.Objective, gross, recovery) / chance;
                if (choice is null || perPoint < choiceScore || (perPoint == choiceScore && recipe.RecipeId < choice.Recipe.RecipeId))
                {
                    choice = new(recipe, skill, chance, gross, recovery) { UsesObservedBand = band is not null };
                    choiceScore = perPoint;
                }
            }

            if (choice is null)
            {
                break;
            }

            steps.Add(choice);
            score += choiceScore;
        }

        return new(steps, learned, skill, score);
    }
}
