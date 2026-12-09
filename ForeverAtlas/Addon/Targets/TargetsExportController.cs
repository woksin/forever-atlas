using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Addon.Targets;

public record TargetsExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/addon/targets/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class TargetsExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaxRestockRows = 100;
    const int MaxDropRows = 300;
    const int MaxDocumentBytes = 256 * 1024;
    const int LifetimeSeconds = 86400;
    const long MaxUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] TargetsExportRequest request)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");
        if (!await OnRoster(request)) return Refuse("Choose a character on this workspace roster.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "targets", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        if (rejections.Count > 0) return UnprocessableEntity(rejections);

        var restock = await RestockRows(workspace, character);
        var drops = await DropRows(workspace, character, cancellationToken);
        var wanted = await WantedRows(workspace, character, cancellationToken);
        if (!await OnRoster(request)) return Refuse("The character is no longer in this workspace roster.");
        return Download(scope, restock, drops, wanted: wanted);
    }

    async Task<bool> OnRoster(TargetsExportRequest request) =>
        await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { IsDeleted: false, IsDemo: false } contents &&
        contents.CharacterIds.Contains(request.CharacterId);

    async Task<RestockRow[]> RestockRows(WorkspaceId workspace, CharacterId character)
    {
        var profile = await models.GetInstanceById<RestockProfile>(RestockProfileId.For(workspace, character).Value);
        if (profile is not null && (profile.WorkspaceId != workspace || profile.CharacterId != character)) profile = null;
        var templates = await RestockTemplateBook.Load(workspace, models);
        if (templates.Length > 0 && await models.GetInstanceById<CharacterDetail>(character.Value) is { } rosterEntry && rosterEntry.WorkspaceId == workspace)
            profile = EffectiveRestock.ForCharacter(templates, rosterEntry, profile);
        if (profile is not { Items.Length: > 0 }) return [];

        var names = (await models.Current<ItemInfo>(item => item.WorkspaceId == workspace))
            .GroupBy(item => item.Observation.ItemId).ToDictionary(group => group.Key, group => group.First().Observation.Name);
        return [.. profile.Items.OrderBy(item => item.ItemId).Select(item => new RestockRow(item.ItemId,
            PlainName(item.ItemId, names.GetValueOrDefault(item.ItemId) ?? item.ItemName), item.TargetQuantity))];
    }

    async Task<DropRow[]> DropRows(WorkspaceId workspace, CharacterId character, CancellationToken cancellationToken)
    {
        var boards = await DropAttemptBoard.DropAttemptsInWorkspace(workspace, models)
            .FirstAsync().Timeout(TimeSpan.FromSeconds(15)).ToTask(cancellationToken);
        return [.. boards.Single().Targets.Where(target => target.Obtained is null).Take(MaxDropRows + 1)
            .Select(target => new DropRow(target.ItemId, PlainName(target.ItemId, target.Name),
                target.ByCharacter.FirstOrDefault(row => row.CharacterId == character)?.Attempts ?? 0, target.EstimatedChance))];
    }

    async Task<int[]> WantedRows(WorkspaceId workspace, CharacterId character, CancellationToken cancellationToken)
    {
        var list = await models.GetInstanceById<WantedList>(workspace.Value).WaitAsync(cancellationToken);
        return [.. (list?.Items ?? []).Where(item => item.OwnerId == character).Select(item => item.ItemId).Order()];
    }

    IActionResult Download(RecommendationScope scope, RestockRow[] restock, DropRow[] drops, int[] wanted)
    {
        if (restock.Length > MaxRestockRows || drops.Length > MaxDropRows)
            return Refuse("The targets export exceeds the addon limit of 100 restock rows or 300 drop targets.");

        if (!ValidWanted(wanted))
            return Refuse("The wanted items exceed the targets export limits.");

        var generatedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaxUnixSecond) return Refuse("The export is not current. Check your system clock.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new TargetsDocument(1, generatedAt, expiresAt, scope, restock, drops, Wanted: wanted), _wire);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The targets export exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    static bool ValidWanted(int[] wanted) => wanted.Length <= WantedList.MaximumItems &&
        wanted.All(id => id > 0) && wanted.Distinct().Count() == wanted.Length;

    static string PlainName(int itemId, string name)
    {
        var plain = AddonExportScope.Clean(name.Replace('\u2028', ' ').Replace('\u2029', ' '));
        return AddonExportScope.Fits(plain, 180) ? plain : $"Item {itemId}";
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record TargetsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, RestockRow[] Restock, DropRow[] Drops, int[]? Wanted = null);
    sealed record RestockRow(int ItemId, string Name, int TargetQuantity);
    sealed record DropRow(int ItemId, string Name, int Attempts, double? UserEstimatedChance);
}
