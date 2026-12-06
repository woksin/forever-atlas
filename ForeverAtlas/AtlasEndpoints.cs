using ForeverAtlas.Advisor;
using ForeverAtlas.Security.Pairing;
using ForeverAtlas.Settings.Storage.Backups;
using ForeverAtlas.Workspaces.Workspace.Erasure;

namespace ForeverAtlas;

internal static class AtlasEndpoints
{
    public static void MapAtlasEndpoints(this WebApplication app)
    {
        app.MapAdvisor();
        ErasureApi.Map(app);
        ConnectorErasureApi.Map(app);
        BackupApi.Map(app);
        app.MapControllers();
        app.MapDefaultEndpoints();
        app.MapPairing();
        app.MapFallbackToFile("/index.html").WithMetadata(new PairingShell());
    }
}
