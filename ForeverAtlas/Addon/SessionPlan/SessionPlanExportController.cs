using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Addon.SessionPlan;

public record SessionPlanExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey, string MarketKey);

[ApiController]
[Route("api/addon/session-plan/export")]
[ExportAudienceAttribute(ExportAudience.Private)]
public class SessionPlanExportController(IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> prices,
    IVendorPriceLookup vendorPrices, IContentImpactCatalog catalog) : ControllerBase
{
    const int MaximumTitleLength = 80;
    const int MaximumSteps = 8;
    const int MaximumMinutes = 1440;
    const int LifetimeSeconds = 21600;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [Cratis.Arc.AspNetResult]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] SessionPlanExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty || !await OnRoster(request))
            return Refuse("Choose a character on a non-demo workspace roster.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, request.MarketKey, build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.market", scope.Market, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections.Count > 0 ? UnprocessableEntity(rejections) : await ExportPlan(request, scope, workspace);
    }

    async Task<IActionResult> ExportPlan(SessionPlanExportRequest request, RecommendationScope scope, WorkspaceId workspace)
    {
        var cancellationToken = HttpContext.RequestAborted;
        MarketKey market = scope.Market;
        var plans = (await models.Current<SavedSessionPlan>(plan => plan.WorkspaceId == workspace && plan.MarketKey == market)
            .WaitAsync(cancellationToken)).ToArray();
        if (plans.Length == 0) return Refuse("Generate a session plan for the selected market first.");

        var advice = await TodayAdvice.AdviceForWorkspace(workspace, scope.Market, models, clock, prices, vendorPrices, catalog)
            .WaitAsync(cancellationToken);
        var titles = advice.Activities.Where(activity => !activity.HasPlayerText)
            .ToLookup(activity => activity.Key, activity => activity.Title.Text, StringComparer.Ordinal);
        var plan = Calculate(plans, titles, clock.GetUtcNow());
        if (!await OnRoster(request)) return Refuse("The character is no longer in this workspace roster.");
        if (plan is null) return Refuse("Generate a current session plan with steps that fit the addon's limits.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new SessionPlanDocument(1, plan.GeneratedAt, plan.ExpiresAt, scope, plan.Steps), _wire);
        return File(bytes, "application/json", "session-plan.json");
    }

    async Task<bool> OnRoster(SessionPlanExportRequest request) =>
        request.CharacterId != Guid.Empty &&
        await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { IsDeleted: false, IsDemo: false } contents &&
        contents.CharacterIds.Contains(request.CharacterId);

    internal static SessionPlanRows? Calculate(IEnumerable<SavedSessionPlan> plans, ILookup<string, string> titles, DateTimeOffset now)
    {
        var plan = plans.OrderByDescending(candidate => candidate.EvaluatedAt).ThenBy(candidate => candidate.Id.Value).FirstOrDefault();
        if (plan is null) return null;
        var generated = plan.EvaluatedAt.ToUnixTimeSeconds();
        var expires = plan.ValidUntil.ToUnixTimeSeconds();
        var current = now.ToUnixTimeSeconds();
        if (generated <= 0 || generated > current || expires <= current || expires - generated > LifetimeSeconds) return null;

        var steps = plan.Steps.OrderBy(step => step.StartMinute).Take(MaximumSteps)
            .Select(step => new SessionPlanRow(Title(titles[step.ActivityKey].FirstOrDefault()), step.StartMinute, step.Minutes)).ToArray();
        return steps.Length > 0 && steps.All(step => step.StartMinute is >= 0 and < MaximumMinutes &&
            step.Minutes > 0 && step.Minutes <= MaximumMinutes - step.StartMinute) ? new(generated, expires, steps) : null;
    }

    static string Title(string? title)
    {
        var plain = AddonExportScope.Clean(title ?? string.Empty).Replace('\u2028', ' ').Replace('\u2029', ' ');
        return string.IsNullOrWhiteSpace(plain) ? "Planned activity" : plain[..Math.Min(plain.Length, MaximumTitleLength)].TrimEnd();
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record SessionPlanDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SessionPlanRow[] Steps);
}

internal sealed record SessionPlanRows(long GeneratedAt, long ExpiresAt, SessionPlanRow[] Steps);

internal sealed record SessionPlanRow(string Title, int StartMinute, int Minutes);
