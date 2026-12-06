using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Inventory.Holdings.AlsoOn;

public record AlsoOnExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/inventory/also-on/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class AlsoOnExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const long MaximumUnixSecond = 253402300799;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] AlsoOnExportRequest request)
    {
        if (await RosterFor(request) is not { } roster)
            return Refuse("Choose a character on a non-demo workspace roster.");

        WorkspaceId workspace = request.WorkspaceId;
        CharacterId viewer = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, viewer, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false })
            return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "also-on", build!.Value);
        if (ScopeProblems(scope) is { Count: > 0 } problems) return UnprocessableEntity(problems);

        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        var expiresAt = generatedAt + AlsoOnHoldings.LifetimeSeconds;
        if (generatedAt <= 0 || expiresAt > MaximumUnixSecond) return Refuse("The export is not current. Check your system clock.");

        var characters = await AccountAlts(workspace, viewer, identity.AccountToken, roster);
        var items = AlsoOnHoldings.ItemsFor(characters, now);
        if (!await StillOnRoster(request, characters))
            return Refuse("The workspace roster changed. Export again.");

        var document = new AlsoOnDocument(1, generatedAt, expiresAt, scope, [.. characters.Select(alt => alt.Name.Value)], items);
        return File(JsonSerializer.SerializeToUtf8Bytes(document, _wire), "application/json", "also-on.json");
    }

    async Task<WorkspaceContents?> RosterFor(AlsoOnExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty || request.CharacterId == Guid.Empty) return null;
        var contents = await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId);
        return contents is { IsDeleted: false, IsDemo: false } && contents.CharacterIds.Contains(request.CharacterId) ? contents : null;
    }

    async Task<bool> StillOnRoster(AlsoOnExportRequest request, CharacterDetail[] exported) =>
        await RosterFor(request) is { } roster && exported.All(alt => roster.CharacterIds.Contains(alt.Id.Value));

    async Task<CharacterDetail[]> AccountAlts(WorkspaceId workspace, CharacterId viewer, AccountAlias account, WorkspaceContents roster)
    {
        var characters = await models.Current<CharacterDetail>(character => character.WorkspaceId == workspace && character.RetiredAt == null);
        return AlsoOnHoldings.CharactersFor(characters, viewer, account, roster.CharacterIds);
    }

    static List<string> ScopeProblems(RecommendationScope scope)
    {
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections;
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record AlsoOnDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, string[] Characters, AlsoOnItem[] Items);
}
