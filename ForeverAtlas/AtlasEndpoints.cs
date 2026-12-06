using ForeverAtlas.Advisor;
using ForeverAtlas.Security.Pairing;

namespace ForeverAtlas;

internal static class AtlasEndpoints
{
    public static void MapAtlasEndpoints(this WebApplication app)
    {
        app.MapAdvisor();
        app.MapControllers();
        app.MapDefaultEndpoints();
        app.MapPairing();
        app.MapFallbackToFile("/index.html").WithMetadata(new PairingShell());
    }
}
