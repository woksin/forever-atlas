using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workshop;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.SkillPath.Plan;

/// <summary>
/// An estimated skill route for one character and profession. Every amount is an expectation, not a promise:
/// crafts per skill point are random, so the plan gives expected crafts and a buffer rather than an exact count.
/// </summary>
[ReadModel]
public record SkillPathPlan(
    string Status,
    string CharacterName,
    string ProfessionKey,
    string Objective,
    int CurrentSkill,
    int TargetSkill,
    int ReachedSkill,
    decimal ExpectedCrafts,
    long ExpectedGrossSpendCopper,
    long ExpectedRecoveryCopper,
    long ExpectedNetCostCopper,
    long TrainingCostCopper,
    bool UsesMarketPrices,
    IEnumerable<SkillPathSegment> Segments,
    IEnumerable<SkillPathMaterial> Materials,
    IEnumerable<SkillPathCandidate> Candidates,
    IEnumerable<string> Assumptions,
    IEnumerable<string> Gaps)
{
    public const string Planned = "planned";
    public const string Partial = "partial";
    public const string Unavailable = "unavailable";

    // One-sided 90% quantile of the normal distribution, used for the craft buffer.
    const double BufferQuantile = 1.2816;

    public static async Task<SkillPathPlan> PlanSkillPath(
        WorkspaceId workspaceId,
        CharacterId characterId,
        string professionKey,
        int targetSkill,
        bool includeLearnable,
        string objective,
        string marketKey,
        IReadModels rm,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups,
        IVendorPriceLookup vendorPrices)
    {
        var key = ProfessionKeys.Normalize(professionKey);
        var goal = objective == SkillPathOptimizer.GrossObjective ? SkillPathOptimizer.GrossObjective : SkillPathOptimizer.NetObjective;
        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        var profession = state.Professions.FirstOrDefault(candidate => candidate.CharacterId == characterId && candidate.ProfessionKey == key);
        if (profession is null || !profession.SkillKnown)
        {
            return Empty(key, goal, targetSkill, "The skill of this character in this profession is unknown. Import it or record it manually.");
        }

        var prices = await PriceBook.Load(priceLookups, marketKey, snapshot.AvailableTotals(), [], workspaceId);
        var costing = new CraftCosting(prices);
        var request = new SkillPathRequest(key, profession.Skill, targetSkill, profession.KnownRecipeIds, includeLearnable, goal);
        var catalog = state.Catalog.Recipes.Where(recipe => recipe.ProfessionKey == key).ToArray();
        // A difficulty color at one skill rank does not establish a skill-up curve at any future rank.
        var fixtures = catalog.Where(recipe => !recipe.IsObserved).ToArray();
        var floors = await WorkshopVendorFloors.Load(workspaceId, fixtures.Select(recipe => recipe.Output.ItemId), rm, vendorPrices);
        decimal Recovery(CatalogRecipe recipe) => floors.GetValueOrDefault(recipe.Output.ItemId)?.TotalFor(recipe.Output.Quantity) ?? 0;
        var route = SkillPathOptimizer.Plan(request, costing, fixtures, Recovery);
        var segments = SegmentsOf(route, profession).ToArray();
        var training = route.Learned.Sum(recipe => recipe.TrainingCostCopper ?? 0);
        var gross = segments.Sum(segment => segment.GrossSpendCopper);
        var recovery = segments.Sum(segment => segment.RecoveryCopper);
        var status = targetSkill <= profession.Skill || route.ReachedSkill >= targetSkill ? Planned :
            route.ReachedSkill > profession.Skill ? Partial : Unavailable;
        return new(
            status, profession.CharacterName, key, goal, profession.Skill, targetSkill, route.ReachedSkill,
            decimal.Round(route.Steps.Sum(step => 1m / step.Chance), 1),
            gross + training, recovery, gross + training - recovery, training, prices.HasMarketPrices,
            segments,
            [.. MaterialsOf(route, costing)],
            [.. CandidatesOf(profession, costing, goal, fixtures, Recovery)],
            [.. AssumptionsOf(profession, prices, route), .. VendorEvidence(floors, snapshot.Now), .. prices.SourceEvidence()],
            [.. GapsOf(profession, route, targetSkill, catalog, costing)]);
    }

    static SkillPathPlan Empty(string professionKey, string objective, int targetSkill, string gap) => new(
        Unavailable, string.Empty, professionKey, objective, 0, targetSkill, 0, 0m, 0, 0, 0, 0, false, [], [], [], [], [gap]);

    static IEnumerable<SkillPathSegment> SegmentsOf(SkillPathRoute route, EffectiveProfession profession)
    {
        var start = 0;
        while (start < route.Steps.Count)
        {
            var end = start;
            while (end + 1 < route.Steps.Count && route.Steps[end + 1].Recipe.RecipeId == route.Steps[start].Recipe.RecipeId)
            {
                end++;
            }

            var steps = route.Steps.Skip(start).Take(end - start + 1).ToArray();
            var recipe = steps[0].Recipe;
            var expected = steps.Sum(step => 1m / step.Chance);
            var variance = steps.Sum(step => (double)((1m - step.Chance) / (step.Chance * step.Chance)));
            var gross = expected * steps[0].GrossPerCraft;
            var recovered = expected * steps[0].RecoveryPerCraft;
            var isKnown = profession.Knows(recipe.RecipeId);
            yield return new(
                steps[0].Skill, steps[^1].Skill + 1, recipe.RecipeId, recipe.Name, isKnown,
                decimal.Round(expected, 1), (int)Math.Ceiling((double)expected + (BufferQuantile * Math.Sqrt(variance))),
                steps.Min(step => step.Chance), steps.Max(step => step.Chance),
                Copper(gross), Copper(recovered), Copper(gross - recovered), Copper((gross - recovered) / steps.Length),
                isKnown ? null : recipe.TrainingCostCopper);
            start = end + 1;
        }
    }

    static IEnumerable<SkillPathMaterial> MaterialsOf(SkillPathRoute route, CraftCosting costing)
    {
        var materials = new SortedDictionary<int, decimal>();
        foreach (var step in route.Steps)
        {
            foreach (var reagent in step.Recipe.Reagents)
            {
                costing.AddRawMaterials(reagent.ItemId, reagent.Quantity / step.Chance, materials);
            }
        }

        foreach (var (itemId, quantity) in materials)
        {
            var needed = (long)Math.Ceiling(quantity);
            var owned = costing.Prices.Owned(itemId);
            var price = costing.Prices.Acquisition(itemId);
            yield return new(itemId, SyntheticCatalog.ItemLabel(itemId), needed, owned, Math.Max(0, needed - owned), price.Copper, price.Basis);
        }
    }

    static IEnumerable<SkillPathCandidate> CandidatesOf(
        EffectiveProfession profession, CraftCosting costing, string objective, IEnumerable<CatalogRecipe> fixtures,
        Func<CatalogRecipe, decimal> recoveryOf)
    {
        foreach (var recipe in fixtures)
        {
            var chance = SkillColor.Chance(recipe, profession.Skill);
            var gross = costing.CostOf(recipe);
            var recovery = recoveryOf(recipe);
            var perPoint = gross is null || chance <= 0m || recipe.CooldownGroup is not null
                ? (long?)null
                : Copper(SkillPathOptimizer.Metric(objective, gross.Value, recovery) / chance);
            var note = recipe.CooldownGroup is not null ? "Cooldown recipe: cannot be repeated for skill." :
                gross is null ? "A reagent has no known price." :
                chance <= 0m ? (profession.Skill < recipe.RequiredSkill ? "Skill too low." : "Grey: gives no skill.") : string.Empty;
            yield return new(
                recipe.RecipeId, recipe.Name, profession.Knows(recipe.RecipeId), SkillColor.Of(recipe, profession.Skill), chance,
                gross is null ? null : Copper(gross.Value), Copper(recovery), gross is null ? null : Copper(gross.Value - recovery), perPoint, note);
        }
    }

    static IEnumerable<string> AssumptionsOf(EffectiveProfession profession, PriceBook prices, SkillPathRoute route)
    {
        yield return SyntheticCatalog.Notice;
        yield return SkillColor.ChanceModel;
        yield return "Expected crafts are 1/chance per skill point, re-evaluated at every skill level. Replan after real skill-ups; the buffer covers about 90% of outcomes (normal approximation).";
        yield return "Recovery counts only quoted NPC sell prices. Unknown prices contribute no recovery to the estimate; auction sales and disenchanting are not assumed.";
        yield return "Reagent costing and recipe skill-up thresholds can still use the synthetic catalog.";
        yield return prices.HasMarketPrices
            ? "Reagents are costed at the cheaper of vendor price and auction ask. An ask is not a guaranteed purchase price for the whole quantity."
            : "No market source is registered, so auction prices are unknown. Reagents without a vendor are valued at the vendor sale value of owned stock.";
        yield return "First version: owned stock, market depth, reserves and trainer access are not constraints of the route. The materials list shows what is owned.";
        if (profession.Source == ProfessionState.Manual)
        {
            yield return "The current skill is a manual entry, not an observation.";
        }

        if (profession.Knowledge == Knowledge.Stale)
        {
            yield return "The current skill is stale; it was recorded more than seven days ago.";
        }

        if (route.Learned.Any(recipe => recipe.TrainingCostCopper is null))
        {
            yield return "A recipe to learn has no known training cost; it is counted as zero.";
        }
    }

    static IEnumerable<string> VendorEvidence(IReadOnlyDictionary<int, VendorFloorQuote> floors, DateTimeOffset now)
    {
        foreach (var quote in floors.Values.OrderBy(quote => quote.ItemId))
        {
            var source = quote.IsFixture ? $"fixture catalog {quote.Source} (synthetic)" : $"{quote.Source}, {ObservedVendorTime(quote.ObservedAt, now)}";
            yield return $"Vendor recovery basis for item #{quote.ItemId}: {quote.UnitCopper}c per unit · {source}.";
        }
    }

    static string ObservedVendorTime(DateTimeOffset? observedAt, DateTimeOffset now) => observedAt is null ? "observation time unknown; verify first" :
        $"observed {observedAt:u}{(observedAt < now.AddDays(-Knowledge.StaleAfterDays) || observedAt > now ? " (stale or clock mismatch; verify first)" : "")}";

    static IEnumerable<string> GapsOf(EffectiveProfession profession, SkillPathRoute route, int targetSkill, CatalogRecipe[] catalog, CraftCosting costing)
    {
        if (targetSkill <= profession.Skill)
        {
            yield return "The target skill is not above the current skill.";
            yield break;
        }

        if (profession.MaxSkill is { } max && targetSkill > max)
        {
            yield return $"The target is above the current maximum skill of {max}; a trainer step is needed that the catalog does not price.";
        }

        if (route.ReachedSkill < targetSkill)
        {
            yield return $"No known, costed recipe gives skill from {route.ReachedSkill}. The route stops there instead of guessing.";
        }

        if (catalog.Any(recipe => recipe.IsObserved))
        {
            yield return "Observed recipes do not provide skill-up thresholds or training costs, so they are not used to estimate future skill gains.";
        }

        foreach (var recipe in catalog.Where(recipe => !recipe.IsObserved && recipe.CooldownGroup is null && costing.CostOf(recipe) is null))
        {
            yield return $"{recipe.Name} is left out: a reagent has no known price.";
        }
    }

    static long Copper(decimal value) => (long)Math.Ceiling(value);
}

/// <summary>
/// A stretch of skill levels served by one recipe. Skill rises from <paramref name="FromSkill"/> to <paramref name="ToSkill"/>.
/// </summary>
public record SkillPathSegment(
    int FromSkill,
    int ToSkill,
    int RecipeId,
    string RecipeName,
    bool IsKnown,
    decimal ExpectedCrafts,
    int BufferedCrafts,
    decimal MinChance,
    decimal MaxChance,
    long GrossSpendCopper,
    long RecoveryCopper,
    long NetCostCopper,
    long NetCostPerPointCopper,
    long? TrainingCostCopper);

public record SkillPathMaterial(
    int ItemId,
    string Name,
    long ExpectedQuantity,
    long OwnedQuantity,
    long ShortfallQuantity,
    long? UnitCopper,
    string Basis);

/// <summary>
/// One recipe compared at the current skill: what a craft costs, returns and costs per expected skill point.
/// </summary>
public record SkillPathCandidate(
    int RecipeId,
    string RecipeName,
    bool IsKnown,
    string Color,
    decimal SkillUpChance,
    long? GrossPerCraftCopper,
    long RecoveryPerCraftCopper,
    long? NetPerCraftCopper,
    long? PerExpectedPointCopper,
    string Note);
