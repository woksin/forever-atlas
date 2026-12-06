using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Exporting;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Workshop.Production.Queue;

public record CraftQueueExportRequest(Guid WorkspaceId, Guid PlanId, Guid Revision, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/workshop/production/craft-queue/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class CraftQueueExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaxSteps = 128;
    const long MaxUnits = 1_000_000_000_000;
    const int MaxNameLength = 120;
    const int LifetimeSeconds = 6 * 3600;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] CraftQueueExportRequest request)
    {
        if (!LocalRequest.IsDirectLoopback(HttpContext) || !LocalRequest.IsSameOrigin(Request)) return StatusCode(StatusCodes.Status403Forbidden);
        if (request.PlanId == Guid.Empty || request.CharacterKey is not { Length: > 0 and <= 120 } || !await OnRoster(request))
            return UnprocessableEntity();

        WorkspaceId workspaceId = request.WorkspaceId;
        CharacterId characterId = request.CharacterId;
        var (identity, build, _) = await AddonExportScope.Resolve(models, workspaceId, characterId, request.CharacterKey);
        if (identity is not { IsDemo: false } || build is null ||
            !Plain(identity.AccountToken.Value, 120) || !Plain(request.CharacterKey, 120) || !Plain(build.Value, 40)) return UnprocessableEntity();

        var plan = await SavedPlan.FindInWorkspace(workspaceId, new(request.PlanId), models);
        if (plan is not { IsArchived: false } || plan.Revision != request.Revision || !await OnRoster(request)) return UnprocessableEntity();
        var assigned = CraftQueueStep.Ordered(plan.Snapshot.Plan).Where(row => row.Craft.CrafterId == characterId).ToArray();
        if (assigned.Length == 0) return UnprocessableEntity();
        var complete = plan.CompletedSteps.ToHashSet();
        var pending = assigned.Where(row => !complete.Contains(row.StepIndex)).Take(MaxSteps + 1).ToArray();
        if (pending.Length > MaxSteps || pending.Any(row => row.Craft.RecipeId <= 0 || row.Craft.Crafts is < 1 or > MaxUnits)) return UnprocessableEntity();

        var generatedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > 253402300799) return UnprocessableEntity();
        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "craft-queue", build.Value);
        var document = new CraftQueueDocument(1, generatedAt, expiresAt, scope, [.. pending.Select(row => Line(row.Craft))]);
        return File(JsonSerializer.SerializeToUtf8Bytes(document, _wire), "application/json", "craft-queue.json");
    }

    async Task<bool> OnRoster(CraftQueueExportRequest request) => request.WorkspaceId != Guid.Empty && request.CharacterId != Guid.Empty &&
        await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { IsDeleted: false, IsDemo: false } workspace &&
        workspace.CharacterIds.Contains(request.CharacterId);

    static CraftQueueLine Line(CraftStep step)
    {
        var name = AddonExportScope.Clean(step.RecipeName).Replace('\u2028', ' ').Replace('\u2029', ' ').Trim();
        if (name.Length > MaxNameLength) name = name[..MaxNameLength].TrimEnd();
        var output = step.CatalogSource == "observed" && step.ObservedOutput is { ItemId: > 0, Units: > 0 and <= MaxUnits } known ? known : null;
        return new(step.RecipeId, name, step.Crafts, step.IsIntermediate, output?.ItemId, output?.Units);
    }

    static bool Plain(string text, int limit) => AddonExportScope.Fits(text, limit) && text == AddonExportScope.Clean(text) &&
        !text.Contains('\u2028') && !text.Contains('\u2029');

    sealed record CraftQueueDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, CraftQueueLine[] Items);
    sealed record CraftQueueLine(int RecipeId, string Name, long Crafts, bool Intermediate, int? ItemId, long? Units);
}
