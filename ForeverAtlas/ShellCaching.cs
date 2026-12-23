using Microsoft.Extensions.Primitives;

namespace ForeverAtlas;

/// <summary>
/// Without a Cache-Control header a browser may reuse an old page shell on its own, and that shell names the script and
/// style files of the previous version.
/// </summary>
internal static class ShellCaching
{
    internal const string Revalidate = "no-cache";
    internal const string Immutable = "public, max-age=31536000, immutable";

    internal static StaticFileOptions Options => new() { OnPrepareResponse = file => Apply(file.Context) };

    /// <summary>A header that is already set, such as no-store from the loopback boundary, is stricter and stays.</summary>
    internal static void Apply(HttpContext http)
    {
        if (StringValues.IsNullOrEmpty(http.Response.Headers.CacheControl)) http.Response.Headers.CacheControl = For(http.Request.Path);
    }

    /// <summary>Vite puts a content hash in the name of every file under assets, so a changed file has a new name.</summary>
    internal static string For(PathString path) => path.StartsWithSegments("/assets") ? Immutable : Revalidate;
}
