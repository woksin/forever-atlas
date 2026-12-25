// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Settings.Evidence.Preferences;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Addon.TooltipPrices;

public record TooltipPricesExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/addon/tooltip-prices/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class TooltipPricesExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int LifetimeSeconds = 7 * 86400;
    const long MaximumUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] TooltipPricesExportRequest request)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (!LocalRequest.IsDirectLoopback(HttpContext) || !LocalRequest.IsSameOrigin(Request)) return StatusCode(StatusCodes.Status403Forbidden);
        if (await RosterFor(request) is not { } roster) return UnprocessableEntity();
        WorkspaceId workspace = request.WorkspaceId;
        var (identity, build, _) = await AddonExportScope.Resolve(models, workspace, request.CharacterId, request.CharacterKey);
        if (identity is not { IsDemo: false } || build is null) return UnprocessableEntity();

        var snapshot = await AccountSnapshot.Load(workspace, models, clock);
        var character = snapshot.Characters.FirstOrDefault(row => row.Id.Value == request.CharacterId);
        if (character is null || snapshot.IsDemo) return UnprocessableEntity();
        if (OwnAuction.MarketOf(character) is not { } market)
            return UnprocessableEntity(new[] { "The character's region, ruleset or faction is not known, so no auction house can be chosen." });

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, market.Value, build.Value);
        if (!ValidScope(scope)) return UnprocessableEntity();

        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        if (generatedAt <= 0 || generatedAt > MaximumUnixSecond - LifetimeSeconds) return UnprocessableEntity();
        var prices = await new TooltipPriceRows(models, workspace, market).Load(snapshot, now, cancellationToken);
        var limits = await models.GetInstanceById<EvidenceAgeLimits>(workspace.Value);
        var freshForSeconds = (limits?.Limits.Clamped() ?? EvidenceAgeLimitsSet.Defaults).MarketFresh * 3600;
        var ownCharacters = LastTradeRows.OwnCharacters(snapshot.Characters, workspace, identity.AccountToken, roster.CharacterIds);
        var lastTrades = await new LastTradeRows(workspace, ownCharacters, now).Load(models, cancellationToken);
        if (await RosterFor(request) is not { } current || ownCharacters.Any(alt => !current.CharacterIds.Contains(alt.Value)))
            return UnprocessableEntity();

        var document = new TooltipPricesDocument(3, generatedAt, generatedAt + LifetimeSeconds, scope, freshForSeconds, prices, lastTrades);
        return File(JsonSerializer.SerializeToUtf8Bytes(document, _wire), "application/json", "tooltip-prices.json");
    }

    async Task<WorkspaceContents?> RosterFor(TooltipPricesExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty || request.CharacterId == Guid.Empty) return null;
        var contents = await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId);
        return contents is { IsDeleted: false, IsDemo: false } && contents.CharacterIds.Contains(request.CharacterId) ? contents : null;
    }

    static bool ValidScope(RecommendationScope scope)
    {
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.market", scope.Market, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections.Count == 0;
    }

    sealed record TooltipPricesDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope,
        int FreshForSeconds, TooltipPriceRow[] Items, LastTradeRow[] LastTrades);
}
