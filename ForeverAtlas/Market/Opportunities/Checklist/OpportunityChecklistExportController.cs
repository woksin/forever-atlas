// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Market.Opportunities.Checklist;

public record OpportunityChecklistExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/market/opportunities/checklist/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class OpportunityChecklistExportController(IReadModels models, GenericOpportunities opportunities, TimeProvider clock) : ControllerBase
{
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] OpportunityChecklistExportRequest request)
    {
        var cancellationToken = HttpContext.RequestAborted;
        if (!LocalRequest.IsDirectLoopback(HttpContext) || !LocalRequest.IsSameOrigin(Request))
            return StatusCode(StatusCodes.Status403Forbidden);
        if (!await OnRoster(request)) return Refuse("Choose a character on a non-demo workspace roster.");

        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false } || build is null)
            return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "opportunity-checklist", build.Value);
        if (ScopeProblems(scope) is { Count: > 0 } problems) return UnprocessableEntity(problems);

        var generatedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        var expiresAt = generatedAt + OpportunityChecklist.LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > 253402300799) return Refuse("The export is not current. Check your system clock.");

        var items = await ChecklistFor(workspace, character, expiresAt, cancellationToken);
        if (!await OnRoster(request)) return Refuse("The character is no longer in this workspace roster.");
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        if (now < generatedAt || now >= expiresAt) return Refuse("The export is not current. Check your system clock.");
        var document = new ChecklistDocument(1, generatedAt, expiresAt, scope, items.Where(row => row.ExpiresAt > now).ToArray());
        return File(JsonSerializer.SerializeToUtf8Bytes(document, _wire), "application/json", "opportunity-checklist.json");
    }

    async Task<List<OpportunityChecklistLine>> ChecklistFor(WorkspaceId workspace, CharacterId character, long expiresAt,
        CancellationToken cancellationToken)
    {
        var items = new List<OpportunityChecklistLine>();
        if (await models.GetInstanceById<CharacterDetail>(character.Value) is not { IsDemo: false } detail ||
            detail.WorkspaceId != workspace || OwnAuction.MarketOf(detail) is not { } market) return items;

        var now = clock.GetUtcNow();
        var plans = (await OpportunityPlans.Read(workspace, models))
            .Where(plan => OpportunityChecklist.CanResolve(plan, market, now))
            .OrderByDescending(plan => plan.AdoptedAt).ThenBy(plan => plan.Id.Value).Take(PlanInputs.MaxPlans);
        foreach (var plan in plans)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await opportunities.Find(workspace, market, 0, null, null, plan.CandidateKey, plan.Evidence!.Version,
                HttpContext, cancellationToken);
            if (page.Rows.SingleOrDefault() is not { } candidate) continue;
            if (OpportunityChecklist.LineFor(plan, candidate, market, clock.GetUtcNow(), expiresAt) is not { } line) continue;
            items.Add(line);
            if (items.Count == OpportunityChecklist.MaximumItems) break;
        }
        return items;
    }

    static List<string> ScopeProblems(RecommendationScope scope)
    {
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections;
    }

    async Task<bool> OnRoster(OpportunityChecklistExportRequest request) => request.WorkspaceId != Guid.Empty &&
        request.CharacterId != Guid.Empty && await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { } contents &&
        PlanInputs.IsOwned(contents, request.WorkspaceId) && contents.CharacterIds.Contains(request.CharacterId);

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record ChecklistDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, OpportunityChecklistLine[] Items);
}
