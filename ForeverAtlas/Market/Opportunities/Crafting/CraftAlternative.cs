using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Deals.Finding;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Selling.ListingValues;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workshop.Comparison.Compare;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Crafting;

internal sealed record CraftMarket(WorkspaceId Workspace, MarketKey Key, string GameBuild);

internal sealed record CraftAlternativeRequest(int ItemId, int Units, CharacterId Character, int? RecipeId,
    bool OutputTradabilityVerified, ScenarioTerms Terms)
{
    internal Func<long, ScenarioTerms>? ResolveTerms { get; init; }

    internal ScenarioTerms TermsFor(long units) => ResolveTerms?.Invoke(units) ?? Terms;
}

internal sealed record FreeCraftStock(long Units, long ListableUnits, long? NetAlternativeUnitCopper);

internal sealed record VerifiedVendorSupply(long Units, long UnitCopper);

/// <summary>Caller-verified inputs for this workspace, character, market and evaluation time, not browser input.</summary>
internal sealed record CraftPlayerInputs(IReadOnlyDictionary<int, FreeCraftStock> FreeStock, IReadOnlySet<int> KnownRecipeIds,
    IReadOnlySet<int> VerifiedCraftRecipeIds, IReadOnlyDictionary<int, VerifiedVendorSupply> VendorSupply,
    long? CraftTimeAndCooldownOpportunityCopper);

internal enum CraftConstraint
{
    None, MarketScopeUnverified, TradabilityUnverified, RecipeNotKnown, PlanBlocked, CraftConditionsUnverified,
    FreeStockInsufficient, NetAlternativeValueUnknown
}

internal sealed record CraftPlanEvidence(int RecipeId, CraftStep[] Steps, string[] CooldownGroups, string[] Blockers);

internal sealed record CraftMaterial(int ItemId, long OwnedUnits, long RequiredPurchaseUnits, long PurchasedUnits,
    long? CashCopper, long? OpportunityCopper, OpportunityStatus PurchaseStatus, OpportunityReason PurchaseReason,
    BookEvidence? Evidence, string[] LotIds, bool FromVendor = false);

internal sealed record CraftOption(OpportunityStatus Status, CraftConstraint Constraint = CraftConstraint.None,
    OpportunityReason Reason = OpportunityReason.None)
{
    internal long Units { get; init; }
    internal PositionCost? Cost { get; init; }
    internal PositionEvaluation? Scenario { get; init; }
    internal CraftMaterial[] Materials { get; init; } = [];
    internal CraftPlanEvidence? Plan { get; init; }
    internal ListingValue? WorkshopListingValue { get; init; }

    internal static CraftOption Value(long units, PositionCost cost, ScenarioTerms terms)
    {
        _ = cost.EconomicCopper; // Keep every returned position cost representable, even without exit assumptions.
        var evaluation = ScenarioValuation.EvaluatePosition(units, cost, terms);
        return new(evaluation.Valuation is null ? OpportunityStatus.Blocked : OpportunityStatus.Available, Reason: evaluation.Reason)
        {
            Units = units, Cost = cost, Scenario = evaluation
        };
    }
}

internal sealed record CraftAlternatives(CraftOption Buy, CraftOption Craft, CraftOption UseOwnStock);

/// <summary>Read-only comparison for M3c. The caller authorizes the workspace and supplies eligible free stock.</summary>
internal sealed class CraftAlternative(IBookHistory history, IReadModels models, TimeProvider clock,
    IEnumerable<IItemPriceLookup> lookups, MarketAnalyticsStore? analytics = null)
{
    internal async Task<CraftAlternatives> Evaluate(CraftMarket market, CraftAlternativeRequest request,
        CraftPlayerInputs inputs, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!ValidMarket(market) || !ValidRequest(request))
            return All(new(OpportunityStatus.Blocked, Reason: OpportunityReason.InvalidInputs));
        if (await models.GetInstanceById<WorkspaceContents>(market.Workspace.Value) is not { IsDeleted: false } contents)
            return All(new(OpportunityStatus.Blocked, CraftConstraint.MarketScopeUnverified));

        var snapshot = await AccountSnapshot.Load(market.Workspace, models, clock);
        var character = snapshot.Characters.SingleOrDefault(row => row.Id == request.Character);
        if (character is not { Faction: "Alliance" or "Horde" } || character.IsDemo != contents.IsDemo ||
            MarketKey.For(character.Region.Value, character.Ruleset.Value, character.Faction) != market.Key)
            return All(new(OpportunityStatus.Blocked, CraftConstraint.MarketScopeUnverified));

        var stock = WithFreeStock(snapshot, request.Character, inputs.FreeStock);
        var pricing = new CraftPricing(history, market, snapshot.Now, contents.IsDemo);
        var buy = await WithinCopperBounds(() => pricing.Buy(request, cancellationToken));
        if (!request.OutputTradabilityVerified)
        {
            var blocked = new CraftOption(OpportunityStatus.Blocked, CraftConstraint.TradabilityUnverified);
            return new(buy, blocked, blocked);
        }

        var own = await WithinCopperBounds(() => Task.FromResult(UseOwnStock(request, inputs, snapshot, stock)));
        var craft = await WithinCopperBounds(() => Craft(new(market, request, inputs, stock, contents.IsDemo), pricing, cancellationToken));
        return new(buy, craft, own);
    }

    async Task<CraftOption> Craft(CraftEvaluation evaluation, CraftPricing pricing, CancellationToken cancellationToken)
    {
        var (market, request, inputs, stock, demo) = evaluation;
        if (request.RecipeId is not { } recipeId || !inputs.KnownRecipeIds.Contains(recipeId))
            return new(OpportunityStatus.Blocked, CraftConstraint.RecipeNotKnown);

        var recipes = await KnownForCharacter(evaluation);
        if (!recipes.TryGetValue(recipeId, out var recipe) || recipe.Output.ItemId != request.ItemId)
            return new(OpportunityStatus.Blocked, CraftConstraint.RecipeNotKnown);

        var crafts = (request.Units - 1) / recipe.Output.Quantity + 1;
        var (plan, owned) = await ProductionRequirements.Read(market.Workspace, recipeId, crafts, market.Key.Value, request.Character, stock, models, lookups);
        var cooldowns = plan.CraftSteps.Select(step => recipes.GetValueOrDefault(step.RecipeId)?.CooldownGroup)
            .OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
        var evidence = new CraftPlanEvidence(recipeId, [.. plan.CraftSteps], cooldowns, [.. plan.Blockers]);
        var constraint = CheckPlan(evaluation, plan, crafts, recipes);
        if (constraint != CraftConstraint.None)
            return new(OpportunityStatus.Blocked, constraint) { Plan = evidence };

        var materials = await pricing.Materials(plan.Shopping, owned, inputs, cancellationToken);
        var units = (long)crafts * recipe.Output.Quantity;
        var option = PriceCraft(units, materials, inputs.CraftTimeAndCooldownOpportunityCopper, request.TermsFor(units)) with { Plan = evidence };
        if (demo || option.Cost is null) return option;
        return option with { WorkshopListingValue = await ReadWorkshopListing(market, recipeId) };
    }

    async Task<Dictionary<int, CatalogRecipe>> KnownForCharacter(CraftEvaluation evaluation)
    {
        var (market, request, inputs, stock, demo) = evaluation;
        var state = await ProfessionState.Load(market.Workspace, stock, models);
        var professions = state.Professions.Where(profession => profession.CharacterId == request.Character && profession.Knowledge == Knowledge.Known).ToArray();
        return new KnownRecipes(state.Catalog, professions, demo).All
            .Where(recipe => inputs.KnownRecipeIds.Contains(recipe.RecipeId)).ToDictionary(recipe => recipe.RecipeId);
    }

    static CraftConstraint CheckPlan(CraftEvaluation evaluation, ProductionPlan plan, int crafts, Dictionary<int, CatalogRecipe> recipes)
    {
        // A reduced cooldown batch, unknown intermediate or different producer cannot satisfy this request.
        if (plan.Status == ProductionPlan.Blocked || plan.Quantity != crafts) return CraftConstraint.PlanBlocked;
        if (plan.CraftSteps.Any(step => step.CrafterId != evaluation.Request.Character || !recipes.ContainsKey(step.RecipeId)))
            return CraftConstraint.PlanBlocked;
        return plan.CraftSteps.All(step => evaluation.Inputs.VerifiedCraftRecipeIds.Contains(step.RecipeId))
            ? CraftConstraint.None : CraftConstraint.CraftConditionsUnverified;
    }

    async Task<ListingValue?> ReadWorkshopListing(CraftMarket market, int recipeId)
    {
        // Existing listing history is context only; keep its expected recovery out of explicit scenario arithmetic.
        var comparison = await WorkshopComparison.CompareForWorkspace(market.Workspace, market.Key.Value, models, clock, []);
        var comparedRecipe = comparison.Recipes.FirstOrDefault(row => row.RecipeId == recipeId);
        if (comparedRecipe is null) return null;
        var listing = new CraftListingValues(lookups, models, clock, analytics);
        var enriched = await listing.AddTo([comparedRecipe], market.Workspace, market.Key);
        return enriched.Single().SellThroughValue;
    }

    internal static CraftOption PriceCraft(long units, CraftMaterial[] materials, long? otherOpportunityCopper, ScenarioTerms terms)
    {
        if (materials.FirstOrDefault(line => line.CashCopper is null) is { } missing)
            return new(missing.PurchaseStatus, Reason: missing.PurchaseReason) { Units = units, Materials = materials };
        if (otherOpportunityCopper is not { } other || other < 0 || materials.Any(line => line.OpportunityCopper is null))
            return new(OpportunityStatus.Unknown, CraftConstraint.NetAlternativeValueUnknown) { Units = units, Materials = materials };
        var cost = new PositionCost(materials.Sum(line => line.CashCopper!.Value),
            checked(other + materials.Sum(line => line.OpportunityCopper!.Value)));
        return CraftOption.Value(units, cost, terms) with { Materials = materials };
    }

    static CraftOption UseOwnStock(CraftAlternativeRequest request, CraftPlayerInputs inputs, AccountSnapshot snapshot, AccountSnapshot stock)
    {
        if (inputs.FreeStock.GetValueOrDefault(request.ItemId) is not { } free || free.ListableUnits < request.Units ||
            stock.Holdings.Where(row => row.ItemId == request.ItemId).Sum(row => row.Quantity) < request.Units ||
            EligibleHoldings(snapshot, request.Character).Where(row => row.ItemId == request.ItemId).Sum(row => row.UnboundQuantity) < request.Units)
            return new(OpportunityStatus.Blocked, CraftConstraint.FreeStockInsufficient);
        if (free.NetAlternativeUnitCopper is not { } unit || unit < 0)
            return new(OpportunityStatus.Unknown, CraftConstraint.NetAlternativeValueUnknown) { Units = request.Units };
        var opportunity = checked(unit * request.Units);
        return CraftOption.Value(request.Units, new(0, opportunity), request.TermsFor(request.Units)) with
        {
            Materials = [new(request.ItemId, request.Units, 0, 0, 0, opportunity, OpportunityStatus.NotApplicable, OpportunityReason.None, null, [])]
        };
    }

    static AccountSnapshot WithFreeStock(AccountSnapshot snapshot, CharacterId character, IReadOnlyDictionary<int, FreeCraftStock> free)
    {
        var eligible = EligibleHoldings(snapshot, character).GroupBy(row => row.ItemId);
        List<Holding> held = [];
        foreach (var group in eligible)
        {
            var left = free.GetValueOrDefault(group.Key)?.Units ?? 0;
            foreach (var row in group)
            {
                if (left <= 0) break;
                var units = Math.Min(left, row.Quantity);
                held.Add(row with { Quantity = units });
                left -= units;
            }
        }
        // Free stock already accounts for reserves and other claims. Do not subtract them a second time.
        return snapshot with { Holdings = held, Reserves = [] };
    }

    static IEnumerable<Holding> EligibleHoldings(AccountSnapshot snapshot, CharacterId character) =>
        snapshot.Holdings.Where(row => row.CharacterId == character && row.Knowledge == Knowledge.Known &&
            row.Quantity > 0 && snapshot.IsAvailableStock(row));

    static bool ValidMarket(CraftMarket market) =>
        market.Workspace != WorkspaceId.NotSet && !string.IsNullOrWhiteSpace(market.Key.Value) && !string.IsNullOrWhiteSpace(market.GameBuild);

    static bool ValidRequest(CraftAlternativeRequest request) =>
        request.ItemId > 0 && request.Units is > 0 and <= AcquisitionWalker.MaxRequestedUnits &&
        request.Character != CharacterId.NotSet && ValidTerms(request.Terms);

    static bool ValidTerms(ScenarioTerms terms) => terms.CapCopper >= 0 && terms.Fees.IsValid &&
        terms.BaseSold >= 0 && terms.OptimisticSold >= terms.BaseSold &&
        (terms.Prices is null or { TargetCopper: > 0, FallbackCopper: >= 0 });

    static CraftAlternatives All(CraftOption option) => new(option, option, option);

    static async Task<CraftOption> WithinCopperBounds(Func<Task<CraftOption>> evaluate)
    {
        try { return await evaluate(); }
        catch (OverflowException) { return new(OpportunityStatus.Blocked, Reason: OpportunityReason.OutOfRange); }
    }

    sealed record CraftEvaluation(CraftMarket Market, CraftAlternativeRequest Request, CraftPlayerInputs Inputs, AccountSnapshot Stock, bool Demo);
}
