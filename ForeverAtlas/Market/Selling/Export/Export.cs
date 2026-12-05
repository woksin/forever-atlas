using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Market.Selling.Export;

public record SellExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/market/sell/export")]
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

        var advice = await SellAdvice.Calculate(workspace, character, models, clock, allowFixture: false);
        if (await models.GetInstanceById<WorkspaceContents>(workspace.Value) is not { IsDeleted: false, IsDemo: false } contents ||
            !contents.CharacterIds.Contains(request.CharacterId)) return Refuse("The character is no longer in this workspace roster.");
        return Download(scope, advice);
    }

    IActionResult Download(RecommendationScope scope, IEnumerable<SellAdvice> advice)
    {
        var now = clock.GetUtcNow();
        var candidates = advice.Where(row => (row.Decision is SellDecision.Post or SellDecision.Vendor) &&
            row.EvidenceExpiresAt?.ToUnixTimeSeconds() > now.ToUnixTimeSeconds()).ToArray();
        var items = candidates.GroupBy(row => (row.ItemId, row.Decision)).Select(group => Row(group.Key.ItemId, group.Key.Decision, group)).ToArray();
        if (items.Length > MaxRows || items.Any(row => row.Quantity > SellValuation.MaxSafeCopper))
            return Refuse("The sell export exceeds the addon row or quantity limit.");
        var generatedAt = now.ToUnixTimeSeconds();
        var expiresAt = candidates.Select(row => row.EvidenceExpiresAt!.Value.ToUnixTimeSeconds())
            .Append(generatedAt + 6 * 3600).Min();
        if (generatedAt <= 0 || expiresAt > MaxUnixSecond || expiresAt <= generatedAt)
            return Refuse("The export is not current. Check your observations and system clock.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new SellDocument(1, generatedAt, expiresAt, scope, items), _wire);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The sell export exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    static SellItem Row(int itemId, SellDecision decision, IEnumerable<SellAdvice> group)
    {
        var first = group.First();
        var name = AddonExportScope.Clean(first.ItemName);
        var post = decision == SellDecision.Post;
        return new(itemId, AddonExportScope.Fits(name, 180) ? name : $"Item {itemId}", group.Sum(row => (long)row.Quantity),
            post ? "post" : "vendor", (post ? first.AuctionUnitCopper : first.Vendor?.UnitCopper)!.Value);
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });
    sealed record SellDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SellItem[] Items);
    sealed record SellItem(int ItemId, string Name, long Quantity, string Action, long UnitCopper);
}
