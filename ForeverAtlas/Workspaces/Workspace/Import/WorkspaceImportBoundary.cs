using ForeverAtlas.Security;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>
/// Guards the two workspace import commands before their body is read (ADR 0136): the request must come directly over
/// loopback, from this app's own origin, as JSON no larger than the import allows. The checks are the shared ones in
/// <see cref="LocalRequest"/> that the advisor, diagnostics and crash report endpoints use.
/// </summary>
internal static class WorkspaceImportBoundary
{
    /// <summary>Route prefix of the slice's generated command endpoints. Keep in step with the slice's namespace.</summary>
    internal const string RoutePrefix = "/api/workspaces/workspace/import";

    /// <summary>
    /// Largest request body. The file travels as one JSON string, where a quote, backslash or line break takes two
    /// bytes, so a file at the size cap can need up to twice its size plus the envelope.
    /// </summary>
    internal static readonly long MaxBodyBytes = ImportUploadBoundary.WrappedBodyBytes(WorkspaceImportFile.MaxBytes);

    internal static Task Invoke(HttpContext http, RequestDelegate next)
    {
        if (!http.Request.Path.StartsWithSegments(RoutePrefix, StringComparison.OrdinalIgnoreCase)) return next(http);

        http.Response.Headers.CacheControl = "no-store";
        var refusal = Refusal(http);
        if (refusal == 0) return ImportUploadBoundary.Read(http, next, MaxBodyBytes, wrapsFiles: true);
        http.Response.StatusCode = refusal;
        return Task.CompletedTask;
    }

    static int Refusal(HttpContext http)
    {
        if (!HttpMethods.IsPost(http.Request.Method)) return StatusCodes.Status405MethodNotAllowed;
        if (!LocalRequest.IsDirectLoopback(http) || !LocalRequest.IsSameOrigin(http.Request)) return StatusCodes.Status403Forbidden;
        return 0;
    }
}
