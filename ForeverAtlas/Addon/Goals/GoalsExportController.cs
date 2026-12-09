using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Exporting;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Goals.Tree.Overview;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Addon.Goals;

public record GoalsExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/addon/goals/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class GoalsExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaximumDocumentBytes = 256 * 1024;
    const int LifetimeSeconds = 86400;
    const long MaximumUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] GoalsExportRequest request)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");
        if (!await OnRoster(request.WorkspaceId, request.CharacterId)) return Refuse("Choose a character on a non-demo workspace roster.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "goals", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections.Count > 0 ? UnprocessableEntity(rejections) : await ExportGoals(scope, character, cancellationToken);
    }

    async Task<IActionResult> ExportGoals(RecommendationScope scope, CharacterId character, CancellationToken cancellationToken)
    {
        WorkspaceId workspace = scope.WorkspaceId;
        var overviews = await GoalTreeOverview.GoalTreeInWorkspace(workspace, models, clock)
            .FirstAsync().Timeout(TimeSpan.FromSeconds(15)).ToTask(cancellationToken);
        var overview = overviews.Single();
        if (overview.ContainsDemoData) return Refuse("Demo goals cannot be exported to the addon.");
        var directory = await models.Current<CharacterDirectoryEntry>(entry => entry.WorkspaceId == workspace && !entry.IsDemo && entry.RetiredAt == null);
        var names = directory.ToDictionary(entry => entry.Id, entry => entry.Name.Value);
        var goals = AddonGoalRows.From(overview, character, names);
        var needs = await ItemNeeds(workspace);
        if (!await OnRoster(scope.WorkspaceId, character.Value)) return Refuse("The character is no longer in this workspace roster.");
        return Download(scope, character.Value, overview.EvaluatedAt, goals, needs);
    }

    async Task<AddonItemNeed[]> ItemNeeds(WorkspaceId workspace)
    {
        const int maximumNeeds = 500;
        var preferences = await SellPreferences.Load(workspace, models);
        var plans = await models.Current<SavedPlan>(plan => plan.WorkspaceId == workspace && !plan.IsArchived);
        var keep = preferences.KeepItemIds.Where(id => id > 0).Order().Select(id => new AddonItemNeed(id, "keep", null));
        var reagents = plans.OrderBy(plan => plan.Name?.Value, StringComparer.Ordinal).ThenBy(plan => plan.Id.Value)
            .SelectMany(plan => PlanNeeds.ReagentsNeeded(plan).Reagents.Keys.Where(id => id > 0).Order()
                .Select(id => new AddonItemNeed(id, "production", AddonGoalRows.Plain(plan.Name?.Value, 80))));
        return [.. keep.Concat(reagents).Distinct().Take(maximumNeeds)];
    }

    async Task<bool> OnRoster(Guid workspaceId, Guid characterId) =>
        characterId != Guid.Empty &&
        await models.GetInstanceById<WorkspaceContents>(workspaceId) is { IsDeleted: false, IsDemo: false } contents &&
        contents.CharacterIds.Contains(characterId);

    IActionResult Download(RecommendationScope scope, Guid characterId, DateTimeOffset evaluatedAt, AddonGoalRow[] goals, AddonItemNeed[] needs)
    {
        if (!AddonGoalRows.WithinLimits(goals)) return Refuse("The goals export exceeds the addon's row or number limits.");
        var generatedAt = evaluatedAt.ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaximumUnixSecond) return Refuse("The export is not current. Check your system clock.");
        var schema = needs.Length > 0 || goals.Any(goal => goal.ItemId.HasValue) ? 2 : 1;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new GoalsDocument(schema, generatedAt, expiresAt, scope, characterId, goals,
            needs.Length > 0 ? needs : null), _wire);
        if (bytes.Length > MaximumDocumentBytes) return Refuse("The goals export exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json", "goals.json");
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record GoalsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, Guid CharacterId, AddonGoalRow[] Goals, AddonItemNeed[]? ItemNeeds);
    sealed record AddonItemNeed(int ItemId, string Kind, string? Name);
}
