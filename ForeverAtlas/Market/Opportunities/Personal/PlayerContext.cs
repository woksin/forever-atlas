using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Gold.Committed;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Personal;

/// <summary>Whole copper. A missing component cannot be treated as zero.</summary>
public sealed record PlayerGold(decimal? LiquidCopper, decimal? ProtectedCopper, decimal? CommittedCopper)
{
    public decimal? SpendableCopper => LiquidCopper is { } liquid && ProtectedCopper is { } reserve && CommittedCopper is { } committed
        ? Math.Max(0, liquid - reserve - committed) : null;
}

/// <summary>Observed stock and counted workspace claims, not a reservation of any stack.</summary>
public sealed record PlayerStock(OpportunityStatus Status, long? FreeUnits, long? CountedClaims);

/// <summary>One read-only evaluation snapshot for an already authorized workspace and market.</summary>
public sealed class PlayerContext
{
    readonly Dictionary<CharacterId, CharacterDetail> _characters;
    readonly StockBalances _stock;
    readonly ProfessionState _professions;
    readonly GoldClaim[] _goldClaims;
    readonly ILookup<CharacterId, GoldClaim> _claimsByOwner;
    readonly HashSet<CharacterId> _unmappedOwners;

    PlayerContext(WorkspaceContents workspace, MarketKey market, ContextReads reads)
    {
        Workspace = workspace.Id;
        Market = market;
        IsDemo = workspace.IsDemo;
        AsOf = reads.Snapshot.Now;
        _stock = reads.Stock;
        _professions = reads.Professions;
        _characters = reads.MarketCharacters.ToDictionary(character => character.Id);
        _unmappedOwners = reads.Snapshot.Characters.Where(character => OwnAuction.MarketOf(character) is null).Select(character => character.Id).ToHashSet();
        _goldClaims = reads.Gold.Claims.Where(RelevantClaim).ToArray();
        _claimsByOwner = _goldClaims.Where(claim => claim.CharacterId is not null).ToLookup(claim => claim.CharacterId!);
        MarketGold = Funds(_characters.Values, _goldClaims, AsOf);
        Characters = Array.AsReadOnly(_characters.Keys.OrderBy(id => id.Value).ToArray());
    }

    public WorkspaceId Workspace { get; }
    public MarketKey Market { get; }
    public bool IsDemo { get; }
    public DateTimeOffset AsOf { get; }
    public IReadOnlyList<CharacterId> Characters { get; }
    public PlayerGold MarketGold { get; }

    public static async Task<Option<PlayerContext>> Load(WorkspaceId workspaceId, MarketKey market, IReadModels models,
        IItemPriceLookup prices, TimeProvider clock) => await LoadContext(workspaceId, market, models, prices, clock) is { } context
        ? Option<PlayerContext>.Some(context) : Option<PlayerContext>.None();

    internal static async Task<PlayerContext?> LoadContext(WorkspaceId workspaceId, MarketKey market, IReadModels models,
        IItemPriceLookup prices, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || !IsCanonical(market)) return null;
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace)
            return null;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        snapshot = snapshot with { Characters = snapshot.Characters.Where(character => character.IsDemo == workspace.IsDemo).ToArray() };
        var stock = await StockBalances.Load(workspace, snapshot, models);
        var marketSnapshot = snapshot with { Characters = snapshot.Characters.Where(character => OwnAuction.MarketOf(character) == market).ToArray() };
        var professions = await ProfessionState.Load(workspaceId, marketSnapshot, models);
        var gold = await GoldCommitment.CommittedGoldInWorkspace(workspaceId, models, prices, clock);
        if (gold is null || gold.IsDemo != workspace.IsDemo) return null;

        return new(workspace, market, new(snapshot, marketSnapshot.Characters, stock, professions, gold));
    }

    public PlayerGold GoldFor(CharacterId character) => _characters.TryGetValue(character, out var owner)
        ? Funds([owner], _claimsByOwner[character].Concat(_goldClaims.Where(IsUnassigned)), AsOf)
        : new(null, null, null);

    /// <summary>Only the selected character's fresh, verified unbound, suffix-free bags and bank are eligible.</summary>
    public PlayerStock StockFor(CharacterId character, int itemId)
    {
        if (itemId <= 0 || !_characters.TryGetValue(character, out var owner)) return new(OpportunityStatus.Unknown, null, null);

        var stock = _stock.ForItem(Workspace, itemId, IsDemo);
        var claimed = stock.Position.CountedClaims;
        if (stock.Position.IsKeepListed) return new(OpportunityStatus.Blocked, 0, claimed);
        // A wanted entry names an item to acquire, not units of owned stock to set aside.
        if (stock.Claims.Any(claim => claim.Quantity is null && claim.Source != "wanted"))
            return new(OpportunityStatus.Unknown, null, claimed);

        var bags = TradableIn(owner.Bags, itemId, AsOf);
        var bank = TradableIn(owner.Bank, itemId, AsOf);
        return bags is { } inBags && bank is { } inBank
            ? new(OpportunityStatus.Available, Math.Max(0, inBags + inBank - claimed), claimed)
            : new(OpportunityStatus.Unknown, null, claimed);
    }

    public IReadOnlyList<int> KnownRecipeIdsFor(CharacterId character) => Array.AsReadOnly(_professions.Professions
        .Where(profession => profession.CharacterId == character && profession.RecordedAt <= AsOf)
        .SelectMany(profession => profession.KnownRecipeIds).Distinct().Where(id => HasRecipeEvidence(character, id)).Order().ToArray());

    public OpportunityStatus RecipeStatus(CharacterId character, int recipeId) => KnownRecipeIdsFor(character).Contains(recipeId)
        ? OpportunityStatus.Available : OpportunityStatus.Unknown;

    /// <summary>A null group is not evidence that a cooldown does not apply.</summary>
    public OpportunityStatus CooldownStatus(CharacterId character, string? group)
    {
        if (string.IsNullOrWhiteSpace(group) || _professions.CooldownOf(character, group) is not { } timer) return OpportunityStatus.Unknown;
        if (!FreshTimer(timer) || timer is { Source: RecordedCooldown.Addon, DemonstratedCooldown: false }) return OpportunityStatus.Unknown;

        return timer.ReadyAt <= AsOf ? OpportunityStatus.Available : OpportunityStatus.Blocked;
    }

    internal string? NameOf(CharacterId character) => _characters.GetValueOrDefault(character)?.Name.Value;

    internal CatalogRecipe? KnownRecipeForOutput(IReadOnlyList<int> knownRecipes, int itemId) => knownRecipes
        .Select(id => _professions.Catalog.Find(id)).FirstOrDefault(recipe => recipe?.Output.ItemId == itemId);

    internal string? KnownCooldownGroup(int recipeId) => _professions.Catalog.Find(recipeId)?.CooldownGroup;

    bool HasRecipeEvidence(CharacterId character, int id) => _professions.Catalog.Find(id) is { } recipe && recipe.RecipeId == id &&
        (recipe.Observations.Any(row => row.CharacterId == character && row.ObservedAt <= AsOf) || (IsDemo && !recipe.IsObserved));

    bool IsUnassigned(GoldClaim claim) => claim.CharacterId is not { } owner || _unmappedOwners.Contains(owner);

    bool RelevantClaim(GoldClaim claim) => (claim.FundingMarket is null || claim.FundingMarket == Market) &&
        (IsUnassigned(claim) || _characters.ContainsKey(claim.CharacterId!));

    bool FreshTimer(EffectiveCooldown timer) => timer.RecordedAt <= AsOf && AsOf - timer.RecordedAt <= StalenessLimits.RecordedTimer;

    internal static bool IsCanonical(MarketKey market)
    {
        var parts = market?.Value?.Split('/');
        return parts is { Length: 3 } && parts.All(part => !string.IsNullOrWhiteSpace(part) && !part.Any(char.IsControl)) &&
            market == MarketKey.For(parts[0], parts[1], parts[2]);
    }

    static PlayerGold Funds(IReadOnlyCollection<CharacterDetail> characters, IEnumerable<GoldClaim> claims, DateTimeOffset now)
    {
        var balances = characters.Select(character => LiquidOf(character, now)).ToArray();
        decimal? liquid = balances.Length > 0 && balances.All(balance => balance.HasValue) ? balances.Sum() : null;
        var grouped = claims.ToLookup(claim => claim.Source is "reserve" or "goal");
        return new(liquid, UpperTotal(grouped[true], now), UpperTotal(grouped[false], now));
    }

    static decimal? LiquidOf(CharacterDetail character, DateTimeOffset now) => character.Currency is
        { Completeness: SectionCompleteness.Complete, Copper.Value: >= 0 and var copper, ObservedAt: { } at } && Fresh(at, now) ? copper : null;

    static decimal? UpperTotal(IEnumerable<GoldClaim> claims, DateTimeOffset now)
    {
        decimal sum = 0;
        foreach (var claim in claims)
        {
            if (claim.Counted?.High is not (>= 0 and var high) || claim.Evidence.Any(evidence => evidence.At > now)) return null;
            sum += decimal.Ceiling(high);
        }
        return sum;
    }

    static long? TradableIn(InventorySection? section, int itemId, DateTimeOffset now)
    {
        if (section is not { Completeness: SectionCompleteness.Complete, Items: { } items, ObservedAt: { } at } || !Fresh(at, now)) return null;

        long quantity = 0;
        foreach (var row in items.Where(row => row.ItemId == itemId))
        {
            if (row.Quantity < 0) return null;
            if (row is { Quantity: 0 } or { Bound: true } or { SuffixFree: false }) continue;
            if (row is not { Bound: false, SuffixFree: true }) return null;
            quantity += row.Quantity;
        }
        return quantity;
    }

    static bool Fresh(DateTimeOffset at, DateTimeOffset now) => at <= now && now - at <= TimeSpan.FromDays(StalenessLimits.CharacterSectionDays);

    sealed record ContextReads(AccountSnapshot Snapshot, IReadOnlyList<CharacterDetail> MarketCharacters,
        StockBalances Stock, ProfessionState Professions, GoldCommitment Gold);
}
