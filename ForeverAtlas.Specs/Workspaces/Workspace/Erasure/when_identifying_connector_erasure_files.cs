using ForeverAtlas.Connector;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_identifying_connector_erasure_files
{
    [Theory]
    [InlineData("ForeverAtlasAgenda = {{ scope = {{ workspaceId = '{0}' }} }}", true)]
    [InlineData("ForeverAtlasAgenda = {{ scope = {{ workspaceId = '{1}' }} }}", false)]
    [InlineData("ForeverAtlasAgenda = {{ scope = {{ workspaceId = '{1}', workspaceId = '{0}' }} }}", false)]
    [InlineData("ForeverAtlasAgenda = {{ note = '{0}' }}", false)]
    public void should_only_remove_generated_files_with_a_single_matching_workspace_scope(string currentFile, bool owned)
    {
        // Given a configured workspace and possible current generated content.
        var workspace = Guid.NewGuid();
        var lua = string.Format(System.Globalization.CultureInfo.InvariantCulture, currentFile, workspace, Guid.NewGuid());

        // When the Connector checks whether its cleanup may remove the file.
        var remove = WorkspaceErasureCleanup.MatchesScope(lua, "ForeverAtlasAgenda", workspace);

        // Then only a parsed, unambiguous match is in scope.
        Assert.Equal(owned, remove);
    }
}
