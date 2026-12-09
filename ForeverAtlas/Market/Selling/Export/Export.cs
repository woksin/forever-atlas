using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Market.Selling.Export;

public record SellExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/market/sell/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class SellExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaxRows = 300;
    const int MaxDocumentBytes = 256 * 1024;
    const long MaxUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] SellExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "sell", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        if (rejections.Count > 0) return UnprocessableEntity(rejections);

        var advice = await SellAdvice.ForSellExport(workspace, character, models, clock);
        if (await models.GetInstanceById<WorkspaceContents>(workspace.Value) is not { IsDeleted: false, IsDemo: false } contents ||
            !contents.CharacterIds.Contains(request.CharacterId)) return Refuse("The character is no longer in this workspace roster.");
        return Download(scope, advice);
    }

    IActionResult Download(RecommendationScope scope, IEnumerable<SellAdvice> advice)
    {
        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        var candidates = ApplyPostingRules(advice).Select(row => (Advice: row, ExpiresAt: CacheExpiry(row, now)?.ToUnixTimeSeconds()))
            .Where(row => row.ExpiresAt > generatedAt).ToArray();
        var items = candidates.Select(row => row.Advice).GroupBy(row => (row.ItemId, row.Decision))
            .Select(group => Row(group.Key.ItemId, group.Key.Decision, group.ToArray())).OfType<SellItem>().ToArray();
        if (items.Length > MaxRows || items.Any(row => row.Quantity > SellValuation.MaxSafeCopper))
            return Refuse("The sell export exceeds the addon row or quantity limit.");
        var expiresAt = candidates.Select(row => row.ExpiresAt!.Value)
            .Append(generatedAt + 6 * 3600).Min();
        if (generatedAt <= 0 || expiresAt > MaxUnixSecond || expiresAt <= generatedAt)
            return Refuse("The export is not current. Check your observations and system clock.");

        var schema = items.Any(item => item is not { StackSize: null, DurationHours: null }) ? 3 : 2;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new SellDocument(schema, generatedAt, expiresAt, scope, items), _wire);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The sell export exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    static IEnumerable<SellAdvice> ApplyPostingRules(IEnumerable<SellAdvice> advice)
    {
        foreach (var row in advice)
        {
            if (row.Posting is null)
            {
                yield return row;
                continue;
            }

            if (row.Posting is { UnitCopper: { } target, SuggestedQuantity: > 0 } suggestion && row.Location == InventoryLocation.Bags)
                yield return row with { Decision = SellDecision.Post, AuctionUnitCopper = target, Quantity = suggestion.SuggestedQuantity,
                    CacheReasonCode = suggestion.Reason, EvidenceExpiresAt = suggestion.ExpiresAt };
            else if (row.Decision != SellDecision.Post) yield return row;
        }
    }

    static DateTimeOffset? CacheExpiry(SellAdvice row, DateTimeOffset now) => row.Decision switch
    {
        SellDecision.Keep when row.StockKnowledge == Knowledge.Known && row.StockObservedAt is { } observedAt && observedAt <= now =>
            observedAt.AddDays(Knowledge.StaleAfterDays),
        SellDecision.Post or SellDecision.Vendor => row.EvidenceExpiresAt,
        _ => null
    };

    static SellItem? Row(int itemId, SellDecision decision, SellAdvice[] group)
    {
        var first = group[0];
        var name = first.Auction is { IsFixture: true } ? "" : AddonExportScope.Clean(first.ItemName);
        if (!AddonExportScope.Fits(name, 180)) name = $"Item {itemId}";
        var quantity = group.Sum(row => (long)row.Quantity);
        if (decision == SellDecision.Post && first.Posting is { } rule)
        {
            // Only export full proposed stacks already in bags, never an estimate that depends on stock in the bank.
            quantity = quantity / rule.StackSize * rule.StackSize;
            return quantity > 0 ? new(itemId, name, quantity, "post", first.AuctionUnitCopper, null, first.CacheReasonCode,
                rule.StackSize, rule.DurationHours) : null;
        }
        return decision switch
        {
            SellDecision.Keep => new(itemId, name, quantity, "keep", null, KeepReason(group), null),
            SellDecision.Post => new(itemId, name, quantity, "post", first.AuctionUnitCopper, null, first.CacheReasonCode),
            SellDecision.Vendor => new(itemId, name, quantity, "vendor", first.Vendor?.UnitCopper, null, first.CacheReasonCode),
            _ => throw new InvalidOperationException("Only Keep, Post and Vendor decisions are exported.")
        };
    }

    static string KeepReason(SellAdvice[] group)
    {
        const string separator = "; ";
        var reasons = new List<string>();
        if (group.Any(row => row.Protection.RaidPrep)) reasons.Add("Raid prep");
        if (group.Any(row => row.Protection.Reserve)) reasons.Add("Reserve");
        if (group.Any(row => row.Protection.KeepList)) reasons.Add("Keep-list");
        if (group.Any(row => row.Protection.GearSet is not null)) reasons.Add("Gear set");
        if (group.Any(row => row.Protection.Restock)) reasons.Add("Restock target");
        if (group.Any(row => row.Protection.QuestNeed)) reasons.Add("Quest need");
        var plan = group.Select(row => row.Protection.PlanName).FirstOrDefault(name => name is not null);
        if (plan is not null) reasons.Insert(0, PlanReason(plan, 120 - reasons.Sum(reason => reason.Length + separator.Length)));
        return string.Join(separator, reasons);
    }

    static string PlanReason(string plan, int maximumLength)
    {
        const string prefix = "Needed by plan ";
        var name = AddonExportScope.Clean(plan.Replace('\u2028', ' ').Replace('\u2029', ' '));
        var maximumNameLength = Math.Min(64, maximumLength - prefix.Length);
        if (name.Length > maximumNameLength) name = name[..(maximumNameLength - 1)].TrimEnd() + "…";
        return name.Length == 0 ? "Needed by a plan" : prefix + name;
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });
    sealed record SellDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SellItem[] Items);
    sealed record SellItem(int ItemId, string Name, long Quantity, string Action, long? UnitCopper, string? Reason, string? ReasonCode,
        int? StackSize = null, int? DurationHours = null);
}
