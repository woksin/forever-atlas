using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Exporting;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Addon.FarmPace;

public record FarmPaceExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/addon/farm-pace/export")]
[ExportAudienceAttribute(ExportAudience.Private)]
public class FarmPaceExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    // One row per distinct authored version or catalog route name.
    const int MaximumRoutes = AuthoredFarmRouteBook.MaximumTotalVersions + 6;
    const int MaximumNameLength = 80;
    const int LifetimeSeconds = 86400;
    const long MaximumUnixSecond = 253402300799;
    const long MaximumExactInteger = 9_007_199_254_740_991;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [Cratis.Arc.AspNetResult]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] FarmPaceExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty || !await OnRoster(request))
            return Refuse("Choose a character on a non-demo workspace roster.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "farm-pace", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections.Count > 0 ? UnprocessableEntity(rejections) : await ExportPace(request, scope, workspace);
    }

    async Task<IActionResult> ExportPace(FarmPaceExportRequest request, RecommendationScope scope, WorkspaceId workspace)
    {
        var cancellationToken = HttpContext.RequestAborted;
        var sessions = await models.Current<FarmSession>(session => session.WorkspaceId == workspace && !session.IsSample).WaitAsync(cancellationToken);
        var book = await models.GetInstanceById<AuthoredFarmRouteBook>(workspace.Value).WaitAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var rows = Calculate(sessions.Select(FarmSessionMath.ToView), book?.Routes ?? [], now);
        if (!await OnRoster(request)) return Refuse("The character is no longer in this workspace roster.");
        if (rows.Length > MaximumRoutes || rows.Any(row => !FitsAddon(row)))
            return Refuse("The farm pace export exceeds the addon's route name, row or number limits.");
        var generatedAt = now.ToUnixTimeSeconds();
        var expiresAt = generatedAt + LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaximumUnixSecond) return Refuse("The export is not current. Check your system clock.");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new FarmPaceDocument(1, generatedAt, expiresAt, scope, rows), _wire);
        return File(bytes, "application/json", "farm-pace.json");
    }

    async Task<bool> OnRoster(FarmPaceExportRequest request) =>
        request.CharacterId != Guid.Empty &&
        await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { IsDeleted: false, IsDemo: false } contents &&
        contents.CharacterIds.Contains(request.CharacterId);

    internal static FarmPaceRow[] Calculate(IEnumerable<FarmSessionView> sessions, IEnumerable<AuthoredFarmRoute> routes, DateTimeOffset now)
    {
        var versions = routes.SelectMany(route => route.Versions).ToDictionary(version => version.Id, version => version.Definition.Name);
        var namedSessions = sessions.Select(session => session.AuthoredRouteVersionId is { } version && versions.TryGetValue(version, out var name)
            ? session with { RouteName = name } : session);
        return [.. PersonalBests.RecordedFarmRates(namedSessions, now)
            .Where(rate => !string.IsNullOrWhiteSpace(rate.RouteName))
            .GroupBy(rate => rate.RouteName!, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() >= 3)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => Summarize(group.Key, group))];
    }

    static FarmPaceRow Summarize(string name, IEnumerable<FarmRateBest> group)
    {
        var rates = group.Select(rate => rate.CopperPerHour).Order().ToArray();
        var median = (long)Math.Round(((decimal)rates[(rates.Length - 1) / 2] + rates[rates.Length / 2]) / 2);
        return new(name, rates[^1], median);
    }

    static bool FitsAddon(FarmPaceRow row) =>
        row.Name.Length <= MaximumNameLength && row.Name == AddonExportScope.Clean(row.Name) &&
        !row.Name.Contains('\u2028') && !row.Name.Contains('\u2029') &&
        row.BestCopperPerHour <= MaximumExactInteger && row.MedianCopperPerHour >= -MaximumExactInteger;

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record FarmPaceDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, FarmPaceRow[] Routes);
}

internal sealed record FarmPaceRow(string Name, long BestCopperPerHour, long MedianCopperPerHour);
