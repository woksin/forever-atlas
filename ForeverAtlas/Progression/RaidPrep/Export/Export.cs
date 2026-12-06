using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Progression.RaidPrep.Export;

public record RaidPrepExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/progression/raid-prep/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class RaidPrepExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaxRows = 300;
    const int MaxDocumentBytes = 256 * 1024;
    const long LifetimeSeconds = 6 * 60 * 60;
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly JsonSerializerOptions _wireOptions = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] RaidPrepExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty) return Refuse("Choose a workspace explicitly.");

        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "raidprep", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        if (rejections.Count > 0) return UnprocessableEntity(rejections);

        var detail = await ActiveCharacter(workspace, character);
        if (detail is null) return Refuse("The character is no longer in this workspace roster.");

        return await ExportAssignments(workspace, character, detail, scope);
    }

    async Task<CharacterDetail?> ActiveCharacter(WorkspaceId workspace, CharacterId character)
    {
        var contents = await models.GetInstanceById<WorkspaceContents>(workspace.Value);
        if (contents is not { IsDeleted: false, IsDemo: false }) return null;
        var detail = await CharacterDetail.CharacterById(workspace, character, models);
        return detail is { IsDemo: false } ? detail : null;
    }

    async Task<IActionResult> ExportAssignments(WorkspaceId workspace, CharacterId character, CharacterDetail detail, RecommendationScope scope)
    {
        var book = await models.GetInstanceById<RaidPrepBook>(workspace.Value);
        RaidPrepAssignment[] assignments = book is { IsDeleted: false }
            ? [.. book.Assignments.Where(assignment => assignment.CharacterId == character).Take(MaxRows + 1)]
            : [];
        if (assignments.Sum(assignment => 1 + assignment.Items.Length + assignment.ManualItems.Length) > MaxRows)
            return Refuse("The raid prep export exceeds 300 rows, including assignment headings.");

        var linked = assignments.Select(assignment => assignment.RaidPlanId).OfType<RaidPlanId>().ToHashSet();
        IReadOnlyList<RaidPlan> plans = linked.Count == 0 ? [] : await models.Current<RaidPlan>(plan => plan.WorkspaceId == workspace);
        var raids = plans.Where(plan => linked.Contains(plan.Id)).ToDictionary(plan => plan.Id);
        var now = clock.GetUtcNow();
        var generatedAt = now.ToUnixTimeSeconds();
        if (generatedAt <= 0 || generatedAt + LifetimeSeconds > MaxUnixSecond)
            return Refuse("The export is not current. Check the system clock and try again.");

        var items = RaidPrepExportRows.Create(assignments, raids, detail, now);
        return Download(scope, generatedAt, items);
    }

    IActionResult Download(RecommendationScope scope, long generatedAt, ExportedAssignment[] items)
    {
        if (items.Any(assignment => assignment.Raid is { PlannedAt: < 1 or > MaxUnixSecond }))
            return Refuse("A linked raid plan is outside the addon date limits.");
        if (items.SelectMany(assignment => assignment.Items).Any(item => item.ObservedQuantity > MaxSafeInteger))
            return Refuse("The raid prep export contains quantities outside the addon limits.");

        var expiresAt = generatedAt + LifetimeSeconds;
        var checkedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        if (checkedAt < generatedAt || checkedAt >= expiresAt)
            return Refuse("The export is not current. Check the system clock and try again.");

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new RaidPrepDocument(1, generatedAt, expiresAt, scope, items), _wireOptions);
        if (bytes.Length > MaxDocumentBytes) return Refuse("The raid prep export exceeds the Connector's 256 KiB file limit.");
        return File(bytes, "application/json");
    }

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });
}
