using System.Text.Json;
using System.Text.Json.Nodes;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportFile;

public class when_a_section_holds_more_than_can_be_imported
{
    static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web);

    // The rows are not valid entries: the count alone must refuse the file, before any row is read.
    [Theory]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"mailRoutingRules":[ROWS]}""", 501)]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"dropTargets":[ROWS]}""", 501)]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"dropTargets":[{"manualAttempts":[ROWS]}]}""", 5001)]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"dropTargets":[{"manualAttempts":[],"ManualAttempts":[ROWS]}]}""", 5001)]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"restockProfiles":[{"items":[ROWS]}]}""", 101)]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"dealPreferences":{"excludedItemIds":[ROWS]}}""", 501)]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[{"characters":[ROWS]}]}""", 201)]
    public void should_refuse_the_file_on_the_count_alone(string template, int rows)
    {
        var content = template.Replace("ROWS", string.Join(',', Enumerable.Repeat("0", rows)));

        var refused = WorkspaceImportLimits.Exceeded(JsonNode.Parse(content)!.Deserialize<JsonElement>()) is not null &&
            WorkspaceImportFile.Read(content, _options, out var refusal, BackupOwnerCatalog.Owners()) is null && !string.IsNullOrEmpty(refusal);

        refused.ShouldBeTrue();
    }
}
