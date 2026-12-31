using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Localization;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Today.Advice;
using ForeverAtlas.Workshop;
using ForeverAtlas.Workshop.Comparison.Compare;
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
    IEnumerable<EvidenceNote> Assumptions,
    IEnumerable<EvidenceNote> Gaps,
    IEnumerable<EvidenceNote> StatedDefaults)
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
            return Empty(key, goal, targetSkill, new("professions.skill-unknown", "The skill of this character in this profession is unknown. Import it or record it manually.", []));
        }

        var prices = await PriceBook.Load(priceLookups, marketKey, snapshot.AvailableTotals(), [], workspaceId);
        var costing = new CraftCosting(prices);
        var request = new SkillPathRequest(key, profession.Skill, targetSkill, profession.KnownRecipeIds, includeLearnable, goal);
        var catalog = state.Catalog.Recipes.Where(recipe => recipe.ProfessionKey == key).ToArray();
        var characterBands = (await rm.Current<RecipeDifficultyBands>(row => row.WorkspaceId == workspaceId && row.CharacterId == characterId)).FirstOrDefault();
        var build = snapshot.Characters.FirstOrDefault(character => character.Id == characterId)?.ClientBuild?.Build;
        var scan = ObservedSkillBands.AtCurrentSkill(characterBands, profession, build, snapshot.Now);
        var bands = ObservedSkillBands.Match(scan, characterId, catalog);
        var recipes = WithCatalogEstimates(state.Catalog, key, catalog, bands).ToArray();
        var floors = await WorkshopVendorFloors.Load(workspaceId, recipes.Select(recipe => recipe.Output.ItemId), rm, vendorPrices);
        decimal Recovery(CatalogRecipe recipe) => floors.GetValueOrDefault(recipe.Output.ItemId)?.TotalFor(recipe.Output.Quantity) ?? 0;
        var route = SkillPathOptimizer.Plan(request, costing, recipes, Recovery, bands);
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
            [.. CandidatesOf(profession, costing, goal, recipes, Recovery, bands)],
            [.. AssumptionsOf(profession, prices, route), .. VendorEvidence(floors, snapshot.Now), .. prices.SourceNotes()],
            [.. GapsOf(profession, route, targetSkill, catalog, costing, bands.Count > 0)],
            [.. StatedDefaultsOf(prices, UnquotedOutputInRoute(segments, recipes, floors), bands.Count > 0)]);
    }

    // True only when an output of the route has no quoted NPC price; a quoted price of 0 is a real value, not a default.
    static bool UnquotedOutputInRoute(IEnumerable<SkillPathSegment> segments, IEnumerable<CatalogRecipe> recipes, IReadOnlyDictionary<int, VendorFloorQuote> floors)
    {
        var onRoute = segments.Select(segment => segment.RecipeId).ToHashSet();
        return recipes.Any(recipe => onRoute.Contains(recipe.RecipeId) && !floors.ContainsKey(recipe.Output.ItemId));
    }

    /// <summary>
    /// One sentence for each default that replaced an empty input in this plan, shown beside the figures it changes.
    /// The wording is the same rule the computation applies, so the client never restates it.
    /// </summary>
    static IEnumerable<EvidenceNote> StatedDefaultsOf(PriceBook prices, bool outputWithoutNpcPrice, bool hasObservedBands)
    {
        if (!prices.HasMarketPrices)
        {
            yield return AdviceNotes.SkillNoAuctionDefault();
        }

        if (outputWithoutNpcPrice)
        {
            yield return AdviceNotes.SkillNoNpcPriceDefault();
        }

        if (!hasObservedBands)
        {
            yield return AdviceNotes.SkillNoColourDefault();
        }
    }

    static IEnumerable<CatalogRecipe> WithCatalogEstimates(
        RecipeLookup catalog, string key, CatalogRecipe[] recipes, IReadOnlyDictionary<int, string> bands)
    {
        // The catalog aliases a fixture to an observed recipe only when there is one match by profession and output.
        // Carry over the estimated thresholds, never the fixture's reagents, output quantity or training cost.
        var estimates = SyntheticCatalog.RecipesOf(key)
            .Select(fixture => (Fixture: fixture, Alias: catalog.Find(fixture.RecipeId)))
            .Where(entry => entry.Alias is { IsObserved: true })
            .GroupBy(entry => entry.Alias!.RecipeId)
            .Where(matches => matches.Count() == 1)
            .ToDictionary(matches => matches.Key, matches => matches.Single().Fixture);
        foreach (var recipe in recipes.Where(recipe => !recipe.IsObserved || bands.ContainsKey(recipe.RecipeId)))
        {
            yield return estimates.TryGetValue(recipe.RecipeId, out var estimate) ? recipe with
            {
                RequiredSkill = estimate.RequiredSkill,
                YellowAt = estimate.YellowAt,
                GreenAt = estimate.GreenAt,
                GreyAt = estimate.GreyAt,
                CooldownGroup = recipe.CooldownGroup ?? estimate.CooldownGroup
            } : recipe;
        }
    }

    static SkillPathPlan Empty(string professionKey, string objective, int targetSkill, EvidenceNote gap) => new(
        Unavailable, string.Empty, professionKey, objective, 0, targetSkill, 0, 0m, 0, 0, 0, 0, false, [], [], [], [], [gap], []);

    static IEnumerable<SkillPathSegment> SegmentsOf(SkillPathRoute route, EffectiveProfession profession)
    {
        var start = 0;
        while (start < route.Steps.Count)
        {
            var end = start;
            while (end + 1 < route.Steps.Count && route.Steps[end + 1].Recipe.RecipeId == route.Steps[start].Recipe.RecipeId &&
                route.Steps[end + 1].UsesObservedBand == route.Steps[start].UsesObservedBand)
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
                isKnown ? null : recipe.TrainingCostCopper)
            {
                UsesObservedBand = steps[0].UsesObservedBand
            };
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
        EffectiveProfession profession, CraftCosting costing, string objective, IEnumerable<CatalogRecipe> recipes,
        Func<CatalogRecipe, decimal> recoveryOf, IReadOnlyDictionary<int, string> bands)
    {
        foreach (var recipe in recipes)
        {
            var band = bands.GetValueOrDefault(recipe.RecipeId);
            var chance = band is null ? SkillColor.Chance(recipe, profession.Skill) : ObservedSkillBands.EstimatedChance(band);
            var gross = costing.CostOf(recipe);
            var recovery = recoveryOf(recipe);
            var perPoint = gross is null || chance <= 0m || recipe.CooldownGroup is not null
                ? (long?)null
                : Copper(SkillPathOptimizer.Metric(objective, gross.Value, recovery) / chance);
            EvidenceNote? note = recipe.CooldownGroup is not null
                ? new("professions.candidate-cooldown", "Cooldown recipe: cannot be repeated for skill.", [])
                : gross is null ? new("professions.candidate-unpriced", "A reagent has no known price.", [])
                : chance > 0m ? null
                : band is null && profession.Skill < recipe.RequiredSkill ? new("professions.candidate-too-low", "Skill too low.", [])
                : new("professions.candidate-grey", "Grey: gives no skill.", []);
            yield return new(
                recipe.RecipeId, recipe.Name, profession.Knows(recipe.RecipeId), band ?? SkillColor.Of(recipe, profession.Skill), chance,
                gross is null ? null : Copper(gross.Value), Copper(recovery), gross is null ? null : Copper(gross.Value - recovery), perPoint, note)
            {
                UsesObservedBand = band is not null
            };
        }
    }

    static IEnumerable<EvidenceNote> AssumptionsOf(EffectiveProfession profession, PriceBook prices, SkillPathRoute route)
    {
        yield return WorkshopNotes.SyntheticCatalogNotice();
        yield return new("professions.chance-model", SkillColor.ChanceModel, []);
        yield return new("professions.expected-crafts", "Expected crafts are 1/chance per skill point, re-evaluated at every skill level. Replan after real skill-ups; the buffer covers about 90% of outcomes (normal approximation).", []);
        yield return new("professions.recovery", "Recovery counts only quoted NPC sell prices. Unknown prices contribute no recovery to the estimate; auction sales and disenchanting are not assumed.", []);
        yield return new("professions.catalog-estimate", "Reagent costing and recipe skill-up thresholds can still use the synthetic catalog.", []);
        yield return prices.HasMarketPrices
            ? new("professions.market-price", "Reagents are costed at the cheaper of vendor price and auction ask. An ask is not a guaranteed purchase price for the whole quantity.", [])
            : new("professions.no-market-price", "No market source is registered, so auction prices are unknown. Reagents without a vendor are valued at the vendor sale value of owned stock.", []);
        yield return new("professions.route-limits", "First version: owned stock, market depth, reserves and trainer access are not constraints of the route. The materials list shows what is owned.", []);
        if (profession.Source == ProfessionState.Manual)
        {
            yield return new("professions.manual-skill", "The current skill is a manual entry, not an observation.", []);
        }

        if (profession.Knowledge == Knowledge.Stale)
        {
            yield return new("professions.stale-skill", "The current skill is stale; it was recorded more than seven days ago.", []);
        }

        if (route.Learned.Any(recipe => recipe.TrainingCostCopper is null))
        {
            yield return new("professions.unknown-training-cost", "A recipe to learn has no known training cost; it is counted as zero.", []);
        }
    }

    static IEnumerable<EvidenceNote> VendorEvidence(IReadOnlyDictionary<int, VendorFloorQuote> floors, DateTimeOffset now)
    {
        foreach (var quote in floors.Values.OrderBy(quote => quote.ItemId))
        {
            var prefix = $"Vendor recovery basis for item #{quote.ItemId}: {quote.UnitCopper}c per unit · ";
            string[] values = [Number(quote.ItemId), Number(quote.UnitCopper), quote.Source];
            if (quote.IsFixture)
            {
                yield return new("professions.vendor-fixture", $"{prefix}fixture catalog {quote.Source} (synthetic).", values);
            }
            else if (quote.ObservedAt is not { } observedAt)
            {
                yield return new("professions.vendor-undated", $"{prefix}{quote.Source}, observation time unknown; verify first.", values);
            }
            else
            {
                string[] observed = [.. values, observedAt.ToString("O", CultureInfo.InvariantCulture)];
                yield return observedAt < now.AddDays(-Knowledge.StaleAfterDays) || observedAt > now
                    ? new("professions.vendor-stale", $"{prefix}{quote.Source}, observed {observedAt:u} (stale or clock mismatch; verify first).", observed)
                    : new("professions.vendor-observed", $"{prefix}{quote.Source}, observed {observedAt:u}.", observed);
            }
        }
    }

    static IEnumerable<EvidenceNote> GapsOf(
        EffectiveProfession profession, SkillPathRoute route, int targetSkill, CatalogRecipe[] catalog, CraftCosting costing, bool hasObservedBands)
    {
        if (targetSkill <= profession.Skill)
        {
            yield return new("professions.target-not-above-current", "The target skill is not above the current skill.", []);
            yield break;
        }

        if (profession.MaxSkill is { } max && targetSkill > max)
        {
            yield return new("professions.target-above-cap", $"The target is above the current maximum skill of {max}; a trainer step is needed that the catalog does not price.", [Number(max)]);
        }

        if (route.ReachedSkill < targetSkill)
        {
            yield return new("professions.route-stops", $"No known, costed recipe gives skill from {route.ReachedSkill}. The route stops there instead of guessing.", [Number(route.ReachedSkill)]);
        }

        if (catalog.Any(recipe => recipe.IsObserved))
        {
            yield return hasObservedBands
                ? new("professions.threshold-with-observation", "Recipes without estimated thresholds can only be planned at a skill with a matching observation.", [])
                : new("professions.threshold-unknown", "Observed recipes do not provide skill-up thresholds or training costs, so they are not used to estimate future skill gains.", []);
        }

        foreach (var recipe in catalog.Where(recipe => !recipe.IsObserved && recipe.CooldownGroup is null && costing.CostOf(recipe) is null))
        {
            yield return new("professions.recipe-unpriced", $"{recipe.Name} is left out: a reagent has no known price.", [recipe.Name]);
        }
    }

    static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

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
    long? TrainingCostCopper)
{
    public bool UsesObservedBand { get; init; }
}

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
    EvidenceNote? Note)
{
    public bool UsesObservedBand { get; init; }
}
