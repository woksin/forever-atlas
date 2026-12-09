extern alias connector;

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
}
