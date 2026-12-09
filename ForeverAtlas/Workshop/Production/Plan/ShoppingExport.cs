using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Workshop.Production.Plan;

public record ShoppingExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey, int RecipeId, int Quantity, string MarketKey, string PlanScope, Guid? CrafterId = null, bool IncludeRestock = false);

internal sealed record ShoppingDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, ShoppingItem[] Items);

internal sealed record ShoppingItem(int ItemId, string Name, long Quantity, long ObservedQuantity, long? ObservedBagQuantity, long? MaxUnitPriceCopper, string Source);

[ApiController]
[Route("api/workshop/export/shopping")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class ShoppingExportController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups) : ControllerBase
{
    const int MaxItems = 300;
    const int MaxDocumentBytes = 256 * 1024;
    const long LifetimeSeconds = 6 * 60 * 60;
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly JsonSerializerOptions _wireOptions = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] ShoppingExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");
        if (request.PlanScope is not ("character" or "workspace")) return Refuse("Choose a character or workspace plan.");

        var (identity, build, refusal) = await AddonExportScope.Resolve(models, request.WorkspaceId, request.CharacterId, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "shopping", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections.Count > 0 ? UnprocessableEntity(rejections) : await ExportPlan(request, scope);
    }

    async Task<IActionResult> ExportPlan(ShoppingExportRequest request, RecommendationScope scope)
    {
        var snapshot = await AccountSnapshot.Load(request.WorkspaceId, models, clock);
        CharacterId character = request.CharacterId;
        var shopper = snapshot.Characters.FirstOrDefault(entry => entry.Id == character && !entry.IsDemo);
        if (shopper is null) return Refuse("The character is no longer in this workspace roster.");
        if (request.PlanScope == "character")
        {
            snapshot = snapshot with { Characters = [shopper], Holdings = snapshot.Holdings.Where(holding => holding.CharacterId == character).ToArray() };
        }
        if (snapshot.IsDemo) return Refuse("The workspace plan includes demo characters. Choose a character-only plan instead.");

        var crafterId = request.CrafterId is { } selected ? new CharacterId(selected) : null;
        var input = new PlanInput(request.WorkspaceId, request.RecipeId, request.Quantity, request.MarketKey, crafterId);
        var (plan, prices, _) = await ProductionPlan.Calculate(input, models, priceLookups, () => Task.FromResult(snapshot));
        if (plan.Status == ProductionPlan.Blocked) return UnprocessableEntity(plan.Blockers.ToArray());

        var stock = new ExportStock(snapshot.Now, snapshot.AvailableTotals(), ObservedBags(snapshot, shopper));
        var items = ExportItems(plan.Shopping, prices!, stock, $"workshop-{request.PlanScope}");
        if (request.IncludeRestock)
            items = WithRestock(items, await RestockShopping.For(models, shopper, snapshot.Now), prices!, stock, $"workshop-{request.PlanScope}");
        return Download(scope, snapshot.Now.ToUnixTimeSeconds(), items);
    }

    IActionResult Download(RecommendationScope scope, long generatedAt, ShoppingItem[] items)
    {
        if (items.Length > MaxItems) return Refuse("The shopping list exceeds 300 rows; split the plan before exporting.");
        if (items.Any(item => item.Quantity is <= 0 or > MaxSafeInteger || item.ObservedQuantity > MaxSafeInteger))
            return Refuse("The shopping list contains quantities outside the addon limits.");

        var expiresAt = generatedAt + LifetimeSeconds;
        var checkedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        if (generatedAt <= 0 || expiresAt > MaxUnixSecond || checkedAt < generatedAt || checkedAt >= expiresAt)
            return Refuse("The export is not current. Check the system clock and try again.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new ShoppingDocument(1, generatedAt, expiresAt, scope, items), _wireOptions);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The shopping list exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    static IReadOnlyDictionary<int, long>? ObservedBags(AccountSnapshot snapshot, CharacterDetail shopper)
    {
        if (shopper.Bags is not { Completeness: SectionCompleteness.Complete, Items: not null, ObservedAt: { } bagsAt } || bagsAt > snapshot.Now)
            return null;
        return snapshot.Holdings.Where(holding => holding.CharacterId == shopper.Id && holding.Location == InventoryLocation.Bags)
            .ToDictionary(holding => holding.ItemId, holding => holding.Quantity);
    }

    static ShoppingItem[] ExportItems(IEnumerable<ShoppingLine> lines, PriceBook prices, ExportStock stock, string source) =>
        lines.OrderBy(line => line.ItemId).Take(MaxItems + 1).Select(line => new ShoppingItem(
            line.ItemId, line.Name, line.Quantity, stock.Observed.GetValueOrDefault(line.ItemId),
            stock.Bags?.GetValueOrDefault(line.ItemId), FreshMaxPrice(prices.Purchase(line.ItemId), stock.Now), source)).ToArray();

    // The shopper's restock shortfall (ADR 0125) joins the same list: it adds to a plan row of the same item, else it is a row of its own.
    static ShoppingItem[] WithRestock(ShoppingItem[] items, IReadOnlyList<RestockShoppingLine> restock, PriceBook prices, ExportStock stock, string source)
    {
        var rows = items.ToDictionary(item => item.ItemId);
        foreach (var line in restock)
        {
            rows[line.ItemId] = rows.TryGetValue(line.ItemId, out var planned)
                ? planned with { Quantity = planned.Quantity + line.Quantity }
                : new(line.ItemId, line.Name, line.Quantity, stock.Observed.GetValueOrDefault(line.ItemId),
                    stock.Bags?.GetValueOrDefault(line.ItemId), FreshMaxPrice(prices.Purchase(line.ItemId), stock.Now), source);
        }
        return [.. rows.Values.OrderBy(item => item.ItemId).Take(MaxItems + 1)];
    }

    static long? FreshMaxPrice(UnitPrice price, DateTimeOffset now) =>
        price is { Basis: PriceBasis.Auction, IsFixture: false, Copper: >= 0 and <= MaxSafeInteger, ObservedAt: { } at } &&
        at <= now && now - at <= TimeSpan.FromHours(24) ? price.Copper : null;

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record ExportStock(DateTimeOffset Now, IReadOnlyDictionary<int, long> Observed, IReadOnlyDictionary<int, long>? Bags);
}
