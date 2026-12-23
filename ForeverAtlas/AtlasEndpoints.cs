using ForeverAtlas.Advisor;
using ForeverAtlas.Security.Pairing;
using ForeverAtlas.Settings.Blizzard.Profile;
using ForeverAtlas.Settings.Storage.Backups;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure;

namespace ForeverAtlas;

internal static class AtlasEndpoints
{
    public static void MapAtlasEndpoints(this WebApplication app)
    {
        app.MapAdvisor();
        ProfileApi.Map(app);
        SetupVaultApi.Map(app);
        ErasureApi.Map(app);
        ConnectorErasureApi.Map(app);
        BackupApi.Map(app);
        app.MapControllers();
        app.MapDefaultEndpoints();
        app.MapPairing();
        app.MapFallbackToFile("/index.html", ShellCaching.Options).WithMetadata(new PairingShell());
    }
}
