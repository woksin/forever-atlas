using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Today.Export.Recommendations;

/// <summary>
/// The addon's account token and the digest of its character key, from the last import.
/// </summary>
[ReadModel]
public record CharacterAddonIdentity(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    AccountAlias AccountToken,
    SourceCharacterKey CharacterKey,
    ImportBatchId LatestBatchId,
    bool IsDemo)
{
    public static CharacterAddonIdentity? Reduce(WorkspaceItemRemoved removed, CharacterAddonIdentity? current) => null;
    public static CharacterAddonIdentity? Reduce(CharacterRemovedWithWorkspace removed, CharacterAddonIdentity? current) => null;

    public static CharacterAddonIdentity Reduce(CharacterObserved observed, CharacterAddonIdentity? current, EventContext context) => new(
        current?.Id ?? new CharacterId(Guid.Parse(context.EventSourceId.Value)),
        observed.WorkspaceId,
        observed.AccountAlias,
        observed.SourceCharacterKey,
        observed.ImportBatchId,
        observed.IsDemo);
}

/// <summary>
/// The game build an import batch was exported from.
/// </summary>
[ReadModel]
public record ImportedGameBuild(ImportBatchId Id, WorkspaceId WorkspaceId, GameBuild GameBuild, SourceName Source)
{
    public static ImportedGameBuild? Reduce(WorkspaceItemRemoved removed, ImportedGameBuild? current) => null;
    public static ImportedGameBuild? Reduce(ImportBatchRemovedWithWorkspace removed, ImportedGameBuild? current) => null;

    public static ImportedGameBuild Reduce(AccountExportImported imported, ImportedGameBuild? current, EventContext context) => new(
        current?.Id ?? new ImportBatchId(Guid.Parse(context.EventSourceId.Value)),
        imported.WorkspaceId,
        imported.GameBuild, imported.SourceName);
}

internal sealed record RecommendationDocument(
    int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, RecommendationItem[] Items);

internal sealed record RecommendationScope(Guid WorkspaceId, string AccountAlias, string CharacterKey, string Market, string Build);

internal sealed record RecommendationItem(int ItemId, string Title, string? Note, string? ReasonCode);

public record ExportRequest(Guid WorkspaceId, Guid CharacterId, string MarketKey, string CharacterKey);

// The exact local key is supplied in a POST body, never in a URL. Only a digest was imported.
[ApiController]
[Route("api/today/export/recommendations")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class RecommendationsController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices,
    IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog) : ControllerBase
{
    const int SchemaVersion = 1;
    const int MaxItems = 200;
    const int MaxDocumentBytes = 256 * 1024;
    const long LifetimeSeconds = 6 * 60 * 60;

    static readonly JsonSerializerOptions _wireOptions = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] ExportRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.MarketKey)) return Refuse("Choose a market explicitly.");
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");

        WorkspaceId workspaceId = request.WorkspaceId;
        CharacterId characterId = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspaceId, characterId, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);

        var advice = await TodayAdvice.AdviceForWorkspace(workspaceId, request.MarketKey, models, clock, prices, vendorPrices, catalog);
        var scope = new RecommendationScope(request.WorkspaceId, identity!.AccountToken.Value, request.CharacterKey, advice.Strip.MarketKey, build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.market", scope.Market, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        if (rejections.Count > 0) return UnprocessableEntity(rejections);

        // Keep the existing ranking and character boundary. The Connector can only carry item-linked advice.
        var items = advice.Activities
            .Where(activity => activity.Eligibility != Eligibilities.Blocked && activity.SupersededByKey is null)
            .Where(activity => activity.CharacterId == characterId || (activity.CharacterId is null && activity.Kind == ActivityKinds.WatchAlert))
            .Select(ToItem)
            .OfType<RecommendationItem>()
            .Take(MaxItems)
            .ToArray();
        if (items.Length == 0) return Refuse("There is no item recommendation for this character in the selected market.");

        var generatedAt = advice.EvaluatedAt.ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        if (generatedAt <= 0 || generatedAt > now || expiresAt <= now) return Refuse("The export is not current. Check the system clock and try again.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new RecommendationDocument(SchemaVersion, generatedAt, expiresAt, scope, items), _wireOptions);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The recommendations exceed the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    static RecommendationItem? ToItem(RankedActivity activity)
    {
        if (activity.ItemId is not int itemId || itemId <= 0 || activity.HasPlayerText) return null;

        var title = AddonExportScope.Clean(activity.Title.Text);
        var caution = activity.Eligibility == Eligibilities.VerifyFirst || activity.HasStaleInputs ? "Verify current inputs first. " : string.Empty;
        var fixture = activity.Evidence.Any(evidence => evidence.IsFixture) ? " Includes fixture data." : string.Empty;
        var note = AddonExportScope.Clean(caution + activity.Why.Text + fixture);
        if (!AddonExportScope.Fits(title, 180) || note.Length > 600) return null;

        var reason = activity.ReasonCode;
        var reasonCode = reason.Length is > 0 and <= 32 && reason.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-') ? reason : null;
        return new(itemId, title, note.Length == 0 ? null : note, reasonCode);
    }
}
