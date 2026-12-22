extern alias connector;

using System.Text.Json;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using LevelSplits = connector::ForeverAtlas.Connector.LevelSplits;
using RecommendationScope = connector::ForeverAtlas.Connector.RecommendationScope;
using WorkspaceErasureCleanup = connector::ForeverAtlas.Connector.WorkspaceErasureCleanup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_identifying_connector_erasure_files
{
    [Theory]
    [InlineData("ForeverAtlasAgenda = {{ scope = {{ workspaceId = '{0}' }} }}", 1)]
    [InlineData("ForeverAtlasAgenda = {{ scope = {{ workspaceId = '{1}' }} }}", 2)]
    [InlineData("ForeverAtlasAgenda = {{ scope = {{ workspaceId = '{1}', workspaceId = '{0}' }} }}", 0)]
    [InlineData("ForeverAtlasAgenda = {{ note = '{0}' }}", 0)]
    public void should_distinguish_verified_workspace_scope_from_unverifiable_content(string currentFile, int owner)
    {
        // Given a configured workspace and possible current generated content.
        var workspace = Guid.NewGuid();
        var foreign = Guid.NewGuid();
        var lua = string.Format(System.Globalization.CultureInfo.InvariantCulture, currentFile, workspace, foreign);

        // Unverifiable content must block a receipt, unlike an explicitly foreign file.
        if (owner == 0)
            Assert.Throws<InvalidDataException>(() => WorkspaceErasureCleanup.ReadScope(lua, "ForeverAtlasAgenda"));
        else
            Assert.Equal<Guid?>(owner == 1 ? workspace : foreign, WorkspaceErasureCleanup.ReadScope(lua, "ForeverAtlasAgenda"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_erase_an_installed_level_splits_cache_only_for_its_workspace(bool sameWorkspace)
    {
        var token = TestContext.Current.CancellationToken;
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        var root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        try
        {
            const string input = "level-splits.json";
            var addon = Path.Combine(root.FullName, "_classic_", "Interface", "AddOns", "ForeverAtlas");
            Directory.CreateDirectory(Path.Combine(addon, "Generated"));
            await File.WriteAllTextAsync(Path.Combine(addon, "ForeverAtlas.toc"), "Generated/LevelSplits.lua\n", token);
            var workspace = Guid.NewGuid();
            var scope = new RecommendationScope(workspace, "test-account", "test-character", "level-splits", "12345");
            var settings = new ConnectorSettings
            {
                WorkspaceId = workspace, WowRoots = [root.FullName], AddonDirectory = addon,
                LevelSplitsInputRoot = root.FullName, LevelSplitsScope = scope
            };
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var export = new { schema = 1, generatedAt = now, expiresAt = now + 3600, scope, splits = new[] { new { level = 33, bestSeconds = 300 } } };
            await File.WriteAllTextAsync(Path.Combine(root.FullName, input), JsonSerializer.Serialize(export, ConnectorSettings.Json), token);
            (await LevelSplits.Write(settings, input, token)).ShouldBeTrue();

            var output = Path.Combine(addon, "Generated", "LevelSplits.lua");
            File.Exists(output).ShouldBeTrue();
            var removed = new HashSet<string>(StringComparer.Ordinal);
            var skipped = await WorkspaceErasureCleanup.CleanGeneratedFiles(settings, sameWorkspace ? workspace : Guid.NewGuid(), removed, token);

            File.Exists(output).ShouldEqual(!sameWorkspace);
            removed.Count.ShouldEqual(sameWorkspace ? 1 : 0);
            skipped.ShouldEqual(sameWorkspace ? 0 : 1);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
