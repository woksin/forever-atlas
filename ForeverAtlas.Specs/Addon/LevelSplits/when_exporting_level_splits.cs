using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.LevelSplits;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Today.Export.Recommendations;

namespace ForeverAtlas.Specs.Addon.LevelSplits;

public class when_exporting_level_splits : Specification
{
    [Fact]
    public void should_export_the_same_completed_bests_as_the_splits_panel()
    {
        var first = Character(new(33, null, 300, false, false), new(34, null, 480, true, false),
            new(35, null, 20, false, true));
        var second = Character(new(33, null, 360, false, false), new(34, null, 500, false, false),
            new(36, null, null, false, false));
        var estimatedOnly = Character(new(33, null, 60, true, false), new(35, null, 60, true, false),
            new(36, null, 20, false, true));

        LevelSplitsExportController.Calculate([first, second, estimatedOnly]).ShouldEqual([
            new LevelSplitRow(33, 300), new LevelSplitRow(34, 480)]);
    }

    [Fact]
    public void should_export_only_levels_and_seconds_outside_the_private_scope_envelope()
    {
        var scope = new RecommendationScope(Guid.NewGuid(), "test-account", "test-character", "level-splits", "12345");
        using var document = JsonDocument.Parse(LevelSplitsExportController.Serialize(scope, 1_700_000_000, [new(33, 300)]));
        var payload = document.RootElement;
        payload.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal).ShouldEqual([
            "expiresAt", "generatedAt", "schema", "scope", "splits"]);
        payload.GetProperty("scope").EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal).ShouldEqual([
            "accountAlias", "build", "characterKey", "market", "workspaceId"]);
        var row = payload.GetProperty("splits")[0];
        row.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal).ShouldEqual(["bestSeconds", "level"]);
        row.GetProperty("level").GetInt32().ShouldEqual(33);
        row.GetProperty("bestSeconds").GetInt64().ShouldEqual(300L);
    }

    static CharacterPlayedTimeRow Character(params LevelTimelineEntry[] timeline) =>
        new(CharacterId.New(), "Test character", null, false, null, null, null, null, null, null, null, null, false, null, null, timeline, []);
}
