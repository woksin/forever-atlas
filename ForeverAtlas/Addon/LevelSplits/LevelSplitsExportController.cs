using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Mvc;

namespace ForeverAtlas.Addon.LevelSplits;

public record LevelSplitsExportRequest(Guid WorkspaceId, Guid CharacterId, string CharacterKey);

[ApiController]
[Route("api/addon/level-splits/export")]
[ExportAudienceAttribute(ExportAudience.Private)]
public class LevelSplitsExportController(IReadModels models, TimeProvider clock) : ControllerBase
{
    const int MaximumLevel = 1000;
    const int LifetimeSeconds = 86400;
    const long MaximumUnixSecond = 253402300799;
    const long MaximumExactInteger = 9_007_199_254_740_991;
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [HttpPost]
    [Cratis.Arc.AspNetResult]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Export([FromBody] LevelSplitsExportRequest request)
    {
        if (request.WorkspaceId == Guid.Empty || !await OnRoster(request))
            return Refuse("Choose a character on a non-demo workspace roster.");
        WorkspaceId workspace = request.WorkspaceId;
        CharacterId character = request.CharacterId;
        var (identity, build, refusal) = await AddonExportScope.Resolve(models, workspace, character, request.CharacterKey);
        if (refusal is not null) return Refuse(refusal);
        if (identity is not { IsDemo: false }) return Refuse("Choose a character imported from your Forever Atlas SavedVariables.");

        var scope = new RecommendationScope(request.WorkspaceId, identity.AccountToken.Value, request.CharacterKey, "level-splits", build!.Value);
        var rejections = new List<string>();
        AddonExportScope.Require(rejections, "scope.accountAlias", scope.AccountAlias, 120);
        AddonExportScope.Require(rejections, "scope.characterKey", scope.CharacterKey, 120);
        AddonExportScope.Require(rejections, "scope.build", scope.Build, 40);
        return rejections.Count > 0 ? UnprocessableEntity(rejections) : await ExportSplits(request, scope, workspace);
    }

    async Task<IActionResult> ExportSplits(LevelSplitsExportRequest request, RecommendationScope scope, WorkspaceId workspace)
    {
        var token = HttpContext.RequestAborted;
        var directory = await models.Current<CharacterDirectoryEntry>(row => row.WorkspaceId == workspace && row.RetiredAt == null).WaitAsync(token);
        var roster = await models.Current<CharacterDetail>(row => row.WorkspaceId == workspace).WaitAsync(token);
        var played = await models.Current<CharacterPlayedTime>(row => row.WorkspaceId == workspace).WaitAsync(token);
        // Use the same read-time roster, alias merge and retained timelines as PlayedTimeInWorkspace.
        var overview = PlayedTimeRules.Evaluate(PinnedSections.Apply(directory, roster),
            LinkedObservations.ForActive(roster, played, row => row.Id, CharacterPlayedTime.Combine));
        var rows = Calculate(overview.Characters);
        if (!await OnRoster(request)) return Refuse("The character is no longer in this workspace roster.");
        if (rows.Any(row => row.Level is < 1 or > MaximumLevel || row.BestSeconds is < 0 or > MaximumExactInteger))
            return Refuse("The level splits export exceeds the addon's level or number limits.");
        var generatedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        if (generatedAt <= 0 || generatedAt + LifetimeSeconds > MaximumUnixSecond)
            return Refuse("The export is not current. Check your system clock.");
        return File(Serialize(scope, generatedAt, rows), "application/json", "level-splits.json");
    }

    async Task<bool> OnRoster(LevelSplitsExportRequest request) =>
        request.CharacterId != Guid.Empty &&
        await models.GetInstanceById<WorkspaceContents>(request.WorkspaceId) is { IsDeleted: false, IsDemo: false } contents &&
        contents.CharacterIds.Contains(request.CharacterId);

    internal static LevelSplitRow[] Calculate(IEnumerable<CharacterPlayedTimeRow> characters) =>
        [.. characters.SelectMany(character => ComparableSplits(character.Timeline))
            .GroupBy(split => split.Level).OrderBy(level => level.Key)
            .Select(level => new LevelSplitRow(level.Key, level.Min(split => split.PlayedSeconds!.Value)))];

    // Mirror compareLevelSplits in Progression/Leveling/Splits/levelSplits.ts. Exclude estimate-only
    // characters, not estimates within a comparable timeline. The UI's exact-on-tie choice does not change seconds.
    static IEnumerable<LevelTimelineEntry> ComparableSplits(IEnumerable<LevelTimelineEntry> timeline)
    {
        var completed = timeline.Where(split => !split.IsCurrent && split.PlayedSeconds is not null).ToArray();
        return completed.Any(split => !split.IsEstimate) ? completed : [];
    }

    internal static byte[] Serialize(RecommendationScope scope, long generatedAt, LevelSplitRow[] rows) =>
        JsonSerializer.SerializeToUtf8Bytes(new LevelSplitsDocument(1, generatedAt, generatedAt + LifetimeSeconds, scope, rows), _wire);

    IActionResult Refuse(string reason) => UnprocessableEntity(new[] { reason });

    sealed record LevelSplitsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, LevelSplitRow[] Splits);
}

internal sealed record LevelSplitRow(int Level, long BestSeconds);
