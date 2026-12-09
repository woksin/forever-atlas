using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Workshop.Production.Plan;

internal sealed record PlanInput(WorkspaceId WorkspaceId, int RecipeId, int Quantity, string MarketKey, CharacterId? CrafterId = null);

/// <summary>
/// A production plan for a quantity of one recipe: who crafts, what to craft first, what to move between
/// characters and what to buy. It is a plan to follow by hand; nothing is mailed or bought automatically.
/// </summary>
[ReadModel]
public record ProductionPlan(
    string Status,
    int RecipeId,
    string RecipeName,
    int Quantity,
    CharacterId? ProducerId,
    string ProducerName,
    string ProducerReason,
    long? NewSpendCopper,
    long KnownSpendCopper,
    long? EconomicCostCopper,
    IEnumerable<CraftStep> CraftSteps,
    IEnumerable<TransferLine> Transfers,
    IEnumerable<ShoppingLine> Shopping,
    IEnumerable<string> Assumptions,
    IEnumerable<string> Blockers)
{
    public const string Ready = "ready";
    public const string NeedsAction = "needs-action";
    public const string Blocked = "blocked";

    const int MaxDepth = 8;
    internal const int MaxQuantity = 10_000;

    public static async Task<ProductionPlan> PlanProduction(
        WorkspaceId workspaceId,
        int recipeId,
        int quantity,
        string marketKey,
        IReadModels rm,
        AccountSnapshots snapshots,
        IEnumerable<IItemPriceLookup> priceLookups) =>
        (await Calculate(new(workspaceId, recipeId, quantity, marketKey), rm, priceLookups,
            () => snapshots.Read(workspaceId, rm))).Plan;

    internal static async Task<(ProductionPlan Plan, PlanStepInput[] StepInputs)> Compute(
        WorkspaceId workspaceId,
        int recipeId,
        int quantity,
        string marketKey,
        CharacterId? crafterId,
        IReadModels rm,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups)
    {
        var (plan, _, stepInputs) = await Calculate(new(workspaceId, recipeId, quantity, marketKey, crafterId), rm, priceLookups,
            () => AccountSnapshot.Load(workspaceId, rm, clock));
        return (plan, stepInputs);
    }

    internal static async Task<(ProductionPlan Plan, PriceBook? Prices, PlanStepInput[] StepInputs)> Calculate(
        PlanInput input,
        IReadModels rm,
        IEnumerable<IItemPriceLookup> priceLookups,
        Func<Task<AccountSnapshot>> loadSnapshot,
        Action<IReadOnlyDictionary<int, long>>? onOwnedInputs = null)
    {
        var (workspaceId, recipeId, quantity, marketKey, crafterId) = input;
        var snapshot = await loadSnapshot();
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        IRecipeLookup catalog = state.Catalog;
        if (catalog.Find(recipeId) is not { } recipe)
        {
            return (Refused(recipeId, string.Empty, quantity, "The recipe is not in the catalog."), null, []);
        }

        if (quantity is < 1 or > MaxQuantity)
        {
            return (Refused(recipeId, recipe.Name, quantity, $"The quantity must be between 1 and {MaxQuantity}."), null, []);
        }

        if (!recipe.HasKnownReagents || recipe.Output is not { ItemId: > 0, Quantity: > 0 })
        {
            return (Refused(recipeId, recipe.Name, quantity, "The observed recipe is missing its output or reagent details."), null, []);
        }

        var prices = await PriceBook.Load(priceLookups, marketKey, snapshot.AvailableTotals(), state.Catalog.ObservedItems, workspaceId);
        var blockers = new List<string>();
        var producer = ChooseProducer(recipe, snapshot, state, crafterId, blockers, out var reason);
        if (producer is null)
        {
            return (Refused(recipeId, recipe.Name, quantity, [.. blockers]), null, []);
        }

        var work = new Workings(snapshot, state, new(prices, catalog), catalog, producer);
        if (recipe.CooldownGroup is not null && quantity > 1)
        {
            var group = recipe.IsObserved ? "a per-recipe" : $"the {recipe.CooldownGroup}";
            blockers.Add($"{recipe.Name} uses {group} cooldown: only one can be made per cooldown, so the plan covers one.");
            quantity = 1;
        }

        work.Craft(recipe, quantity, 0);
        onOwnedInputs?.Invoke(work.OwnedInputs);
        blockers.AddRange(work.Blockers);
        var shopping = work.ShoppingLines().ToArray();
        var transfers = work.TransferLines().ToArray();
        // Ticks use zero-based indices across purchases, transfers, then crafts.
        var (craftSteps, stepInputs) = work.CraftSteps(shopping.Length + transfers.Length);
        var known = shopping.Sum(line => line.TotalCopper ?? 0);
        var hasUnknownSpend = shopping.Any(line => line.TotalCopper is null || line.UnknownRemainder > 0);
        return (new ProductionPlan(
            blockers.Count > 0 ? Blocked : shopping.Length > 0 || transfers.Length > 0 ? NeedsAction : Ready,
            recipe.RecipeId, recipe.Name, quantity, producer.CharacterId, producer.CharacterName, reason,
            hasUnknownSpend ? null : known, known, work.EconomicCost(),
            craftSteps, transfers, shopping, [.. AssumptionsOf(prices, snapshot, recipe), .. work.ReserveNotes, .. prices.SourceEvidence()], blockers), prices, stepInputs);
    }

    static ProductionPlan Refused(int recipeId, string recipeName, int quantity, params string[] blockers) => new(
        Blocked, recipeId, recipeName, quantity, null, string.Empty, string.Empty, null, 0, null, [], [], [], [], blockers);

    static EffectiveProfession? ChooseProducer(
        CatalogRecipe recipe,
        AccountSnapshot snapshot,
        ProfessionState state,
        CharacterId? crafterId,
        List<string> blockers,
        out string reason)
    {
        reason = string.Empty;
        var withProfession = state.Professions.Where(profession => profession.ProfessionKey == recipe.ProfessionKey).ToArray();
        var eligible = withProfession.Where(profession => profession.Knows(recipe.RecipeId) && (recipe.IsObserved || (profession.SkillKnown && profession.Skill >= recipe.RequiredSkill)) &&
            (crafterId is null || profession.CharacterId == crafterId)).ToArray();
        if (eligible.Length == 0)
        {
            blockers.Add(recipe.IsObserved
                ? "No eligible crafter in this workspace has been observed knowing the recipe."
                : crafterId is not null
                ? $"The selected crafter is not known to have the recipe at skill {recipe.RequiredSkill} in this workspace."
                : withProfession.Length == 0
                ? $"No character is known to have {recipe.ProfessionKey}."
                : $"No character is known to have the recipe at skill {recipe.RequiredSkill}. Known {recipe.ProfessionKey}: " +
                  string.Join(", ", withProfession.Select(profession => $"{profession.CharacterName} ({profession.Skill})")) + ".");
            return null;
        }

        var ranked = eligible
            .Select(profession => (
                Profession: profession,
                Cooldown: state.CooldownStatus(profession.CharacterId, recipe.CooldownGroup, snapshot.Now),
                Held: recipe.Reagents.Sum(reagent => (long)Math.Min(reagent.Quantity, snapshot.AvailableTo(profession.CharacterId, reagent.ItemId)))))
            .OrderBy(entry => entry.Cooldown is ProfessionState.CooldownNone or ProfessionState.CooldownReady ? 0 :
                entry.Cooldown == ProfessionState.CooldownUnknown ? 1 : 2)
            .ThenByDescending(entry => entry.Held)
            .ThenBy(entry => entry.Profession.CharacterName, StringComparer.Ordinal)
            .ToArray();
        var chosen = ranked[0];
        reason = crafterId is not null
            ? "Selected crafter."
            : eligible.Length == 1
            ? "The only character known to have the recipe."
            : $"Chosen from {eligible.Length} characters with the recipe: cooldown readiness first, then reagents already held.";
        if (CooldownBlocker(recipe, state, chosen.Profession, chosen.Cooldown) is { } blocker)
        {
            blockers.Add(blocker);
        }

        if (chosen.Profession.Knowledge == Knowledge.Stale)
        {
            reason += " The profession data is stale.";
        }

        return chosen.Profession;
    }

    static string? CooldownBlocker(CatalogRecipe recipe, ProfessionState state, EffectiveProfession profession, string status)
    {
        var name = recipe.IsObserved ? recipe.Name : recipe.CooldownGroup;
        return status switch
        {
            ProfessionState.CooldownWaiting => $"The {name} cooldown of {profession.CharacterName} is not ready until {state.CooldownOf(profession.CharacterId, recipe.CooldownGroup!)!.ReadyAt:u}.",
            ProfessionState.CooldownUnknown => $"The {name} cooldown of {profession.CharacterName} was never recorded, so readiness is unknown. Record it under Professions.",
            _ => null
        };
    }

    static IEnumerable<string> AssumptionsOf(PriceBook prices, AccountSnapshot snapshot, CatalogRecipe recipe)
    {
        if (recipe.IsObserved)
        {
            yield return "Observed recipe from the addon. If the output varies, the plan uses the observed minimum. An unreported cooldown is unverified; duration and sharing are not inferred.";
        }

        yield return SyntheticCatalog.Notice;
        yield return "Estimate. Owned stock is used first, after keeping back reserves; then the cheapest known route: vendor, auction ask or crafting the intermediate.";
        yield return "New spend is cash still to pay. Economic cost also values owned stock at what it could be bought or sold for; owned materials are not free.";
        yield return prices.HasMarketPrices
            ? "Auction lines use the lowest ask and the listed quantity. Beyond the listed quantity the price is unknown."
            : "No market source is registered, so anything without a vendor price has an unknown cost.";
        if (snapshot.Holdings.Any(holding => holding.Location == InventoryLocation.Mail && snapshot.IsAvailableStock(holding)))
        {
            yield return "Mail attachments count as available to the character that holds them when the mail snapshot is fresh and not cash on delivery (in mailbox (snapshot)). Collect them first; they are not offered to other characters.";
        }

        if (snapshot.EffectivePolicy.CountUnsoldListings)
        {
            yield return "Unsold own auction listings may be recoverable but are never used by this plan; they may sell.";
        }

        yield return "Transfers are suggestions to mail or trade by hand. Mail time, postage and faction rules are not verified for this game build.";
        if (snapshot.Holdings.Any(holding => holding.Knowledge == Knowledge.Stale))
        {
            yield return "Some holdings are stale; check them in game before relying on a transfer.";
        }
    }

    /// <summary>
    /// The mutable working state of one plan: remaining stock, crafts, purchases and transfers.
    /// </summary>
    sealed class Workings(AccountSnapshot snapshot, ProfessionState state, CraftCosting costing, IRecipeLookup catalog, EffectiveProfession producer)
    {
        // The producer can use their own stock, including fresh non-COD mail by policy (ADR 0027).
        // Other characters can supply only bag or bank copies not marked bound; mail and auctions are never donors.
        readonly Dictionary<(CharacterId Character, int ItemId), long> _stock = snapshot.Holdings
            .Where(holding => snapshot.IsAvailableTo(holding, producer.CharacterId))
            .GroupBy(holding => (holding.CharacterId, holding.ItemId))
            .ToDictionary(group => group.Key, group => group.Sum(holding =>
                holding.CharacterId == producer.CharacterId ? holding.Quantity : holding.TransferCandidateQuantity));

        readonly Dictionary<int, long> _reserveLeft = snapshot.Reserves.ToDictionary(reserve => reserve.ItemId, reserve => (long)reserve.Quantity);
        readonly List<(CatalogRecipe Recipe, long Crafts, int Depth, EffectiveProfession? Crafter)> _crafts = [];
        readonly SortedDictionary<int, long> _purchases = [];
        readonly Dictionary<(CharacterId From, int ItemId), long> _transfers = [];
        readonly Dictionary<int, long> _consumed = [];
        readonly Dictionary<int, string?> _observedNames = [];
        const int MaxCraftSteps = 128;
        const long MaxMaterialUnits = 50_000_000;

        bool _expansionLimited;
        long _materialUnits;

        public List<string> Blockers { get; } = [];
        internal IReadOnlyDictionary<int, long> OwnedInputs => _consumed;

        /// <summary>
        /// Notes about owned stock the plan left alone because it is reserved. They are assumptions, not blockers.
        /// </summary>
        public List<string> ReserveNotes { get; } = [];

        public void Craft(CatalogRecipe recipe, long crafts, int depth)
        {
            if (_crafts.Count >= MaxCraftSteps || crafts > MaxMaterialUnits)
            {
                LimitExpansion();
                return;
            }

            var crafter = depth == 0 ? producer : CrafterOf(recipe);
            if (crafter is null)
            {
                Blockers.Add($"{recipe.Name} is needed as an intermediate, but no character is known to have that recipe.");
            }

            _crafts.Add((recipe, crafts, depth, crafter));
            foreach (var reagent in recipe.Reagents)
            {
                var quantity = crafts * reagent.Quantity;
                if (_expansionLimited || quantity > MaxMaterialUnits - _materialUnits)
                {
                    LimitExpansion();
                    break;
                }

                _materialUnits += quantity;
                if (recipe.IsObserved && _observedNames.GetValueOrDefault(reagent.ItemId) is null)
                {
                    _observedNames[reagent.ItemId] = reagent.Name;
                }

                Need(reagent.ItemId, quantity, depth);
            }
        }

        void LimitExpansion()
        {
            if (!_expansionLimited)
            {
                Blockers.Add("The recipe tree exceeds the production planning limit.");
                _expansionLimited = true;
            }
        }

        public (CraftStep[] Steps, PlanStepInput[] Inputs) CraftSteps(int firstCraftIndex)
        {
            var ordered = _crafts.OrderByDescending(craft => craft.Depth).ToArray();
            var steps = ordered.Select((craft, index) => new CraftStep(
                index + 1, craft.Recipe.RecipeId, craft.Recipe.Name, craft.Crafts, craft.Crafter?.CharacterName ?? string.Empty,
                craft.Depth > 0, craft.Crafter is not null && craft.Crafter.CharacterId != producer.CharacterId
                    ? $"Crafted by {craft.Crafter.CharacterName}; send the result to {producer.CharacterName}."
                    : string.Empty)
            {
                CrafterId = craft.Crafter?.CharacterId,
                CatalogSource = craft.Recipe.IsObserved ? "observed" : "synthetic",
                ObservedOutput = craft.Recipe.IsObserved && craft.Recipe.Output is { ItemId: > 0, Quantity: > 0 } output
                    ? new(output.ItemId, craft.Crafts * output.Quantity)
                    : null
            }).ToArray();
            var inputs = ordered.SelectMany((craft, index) => craft.Recipe.Reagents.OrderBy(reagent => reagent.ItemId)
                .Select(reagent => new PlanStepInput(firstCraftIndex + index, reagent.ItemId, craft.Crafts * reagent.Quantity))).ToArray();
            return (steps, inputs);
        }

        public IEnumerable<TransferLine> TransferLines() => _transfers
            .OrderBy(transfer => transfer.Key.ItemId)
            .Select(transfer =>
            {
                var holding = snapshot.Holdings.First(candidate =>
                    candidate.CharacterId == transfer.Key.From && candidate.ItemId == transfer.Key.ItemId && candidate.TransferCandidateQuantity > 0);
                var factionBlocker = TransferScope.FactionBlocker(holding.Faction, producer.Faction);
                var sameFaction = factionBlocker is null;
                var note = factionBlocker ?? string.Empty;
                if (holding.Knowledge == Knowledge.Stale)
                {
                    note = $"{note} The quantity is stale; verify it in game.".Trim();
                }

                return new TransferLine(
                    transfer.Key.ItemId, MaterialLabel(transfer.Key.ItemId), transfer.Value, transfer.Key.From,
                    holding.CharacterName, producer.CharacterName, holding.Knowledge, sameFaction, note);
            });

        public IEnumerable<ShoppingLine> ShoppingLines()
        {
            foreach (var (itemId, quantity) in _purchases)
            {
                var price = costing.Prices.Purchase(itemId);
                var name = MaterialLabel(itemId);
                if (price.Copper is not { } unit)
                {
                    yield return new(itemId, name, quantity, PriceBasis.Unknown, null, null, null, quantity, null,
                        "No vendor or auction price is known. The cost of this line is unknown.");
                    continue;
                }

                var priced = price.AvailableQuantity is { } available ? Math.Min(available, quantity) : quantity;
                var remainder = quantity - priced;
                yield return new(itemId, name, quantity, price.Basis, unit, checked(priced * unit), price.AvailableQuantity, remainder, price.ObservedAt,
                    remainder > 0
                        ? $"Only {priced} are listed at this price; the price of the remaining {remainder} is unknown."
                        : price.Basis == PriceBasis.Auction ? "Lowest ask; an ask is not a guaranteed price." : "Vendor price from the fixture catalog.");
            }
        }

        public long? EconomicCost()
        {
            var total = 0m;
            foreach (var (itemId, quantity) in _consumed)
            {
                if (costing.Prices.Acquisition(itemId).Copper is not { } unit)
                {
                    return null;
                }

                total += (decimal)unit * quantity;
            }

            foreach (var (itemId, quantity) in _purchases)
            {
                if (costing.Prices.Purchase(itemId).Copper is not { } unit)
                {
                    return null;
                }

                total += (decimal)unit * quantity;
            }

            return (long)Math.Ceiling(total);
        }

        void Need(int itemId, long quantity, int depth)
        {
            if (_expansionLimited)
            {
                return;
            }

            var remaining = quantity - TakeFromStock(itemId, quantity);
            if (remaining <= 0)
            {
                return;
            }

            var route = costing.Cheapest(itemId);
            if (depth < MaxDepth && route.ViaRecipeId is { } recipeId && catalog.Find(recipeId) is { } recipe)
            {
                Craft(recipe, (long)Math.Ceiling(remaining / (decimal)recipe.Output.Quantity), depth + 1);
                return;
            }

            _purchases[itemId] = _purchases.GetValueOrDefault(itemId) + remaining;
        }

        long TakeFromStock(int itemId, long quantity)
        {
            var holders = _stock.Where(entry => entry.Key.ItemId == itemId && entry.Value > 0)
                .OrderBy(entry => entry.Key.Character == producer.CharacterId ? 0 : 1)
                .ThenByDescending(entry => entry.Value)
                .ThenBy(entry => entry.Key.Character.Value)
                .Select(entry => entry.Key)
                .ToArray();
            var total = holders.Sum(holder => _stock[holder]);
            var reserved = Math.Min(_reserveLeft.GetValueOrDefault(itemId), total);
            var usable = Math.Min(quantity, total - reserved);
            if (reserved > 0 && usable < quantity && !ReserveNotes.Contains(ReserveNote(itemId, reserved)))
            {
                // Not a blocker: the plan buys or crafts instead of touching the reserve.
                ReserveNotes.Add(ReserveNote(itemId, reserved));
            }

            var left = usable;
            foreach (var holder in holders)
            {
                if (left <= 0)
                {
                    break;
                }

                var taken = Math.Min(left, _stock[holder]);
                _stock[holder] -= taken;
                left -= taken;
                if (holder.Character != producer.CharacterId)
                {
                    var key = (holder.Character, itemId);
                    _transfers[key] = _transfers.GetValueOrDefault(key) + taken;
                }
            }

            if (usable > 0)
            {
                _consumed[itemId] = _consumed.GetValueOrDefault(itemId) + usable;
            }

            return usable;
        }

        string MaterialLabel(int itemId) => _observedNames.TryGetValue(itemId, out var name)
            ? name ?? $"Item #{itemId}"
            : SyntheticCatalog.ItemLabel(itemId);

        string ReserveNote(int itemId, long reserved) =>
            $"{reserved} {MaterialLabel(itemId)} stay in reserve and are not used; the plan buys or crafts the rest instead.";

        EffectiveProfession? CrafterOf(CatalogRecipe recipe)
        {
            bool CanCraft(EffectiveProfession profession) =>
                profession.ProfessionKey == recipe.ProfessionKey && profession.Knows(recipe.RecipeId) && (recipe.IsObserved || (profession.SkillKnown && profession.Skill >= recipe.RequiredSkill));

            return state.Professions.FirstOrDefault(profession => profession.CharacterId == producer.CharacterId && CanCraft(profession))
                ?? state.Professions.Where(CanCraft).OrderBy(profession => profession.CharacterName, StringComparer.Ordinal).FirstOrDefault();
        }
    }
}

/// <summary>Server-side view of the existing planner's requirements, before any external repricing.</summary>
public static class ProductionRequirements
{
    public static async Task<(ProductionPlan Plan, IReadOnlyDictionary<int, long> OwnedInputs)> Read(
        WorkspaceId workspaceId, int recipeId, int crafts, string marketKey, CharacterId crafterId, AccountSnapshot available,
        IReadModels models, IEnumerable<IItemPriceLookup> priceLookups)
    {
        IReadOnlyDictionary<int, long> ownedInputs = new Dictionary<int, long>();
        var result = await ProductionPlan.Calculate(new(workspaceId, recipeId, crafts, marketKey, crafterId), models, priceLookups,
            () => Task.FromResult(available), consumed => ownedInputs = consumed);
        return (result.Plan, ownedInputs);
    }
}

public record CraftStep(int Order, int RecipeId, string RecipeName, long Crafts, string CrafterName, bool IsIntermediate, string Note)
{
    public CharacterId? CrafterId { get; init; }
    public string CatalogSource { get; init; } = "synthetic";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CraftOutput? ObservedOutput { get; init; }
}

/// <summary>The minimum observed output for this saved craft batch; absent for old snapshots and fixtures.</summary>
public record CraftOutput(int ItemId, long Units);

/// <summary>
/// A suggested move of owned stock to the crafter. <paramref name="IsSameFaction"/> false means the move needs checking.
/// </summary>
public record TransferLine(
    int ItemId,
    string Name,
    long Quantity,
    CharacterId FromCharacterId,
    string FromName,
    string ToName,
    string Knowledge,
    bool IsSameFaction,
    string Note);

/// <summary>
/// Something to buy. When the listed quantity is lower than needed, the total covers only the listed part
/// and <paramref name="UnknownRemainder"/> has no price.
/// </summary>
public record ShoppingLine(
    int ItemId,
    string Name,
    long Quantity,
    string Source,
    long? UnitCopper,
    long? TotalCopper,
    long? AvailableQuantity,
    long UnknownRemainder,
    DateTimeOffset? ObservedAt,
    string Note);
