// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces.Workspace.Erasure;

namespace ForeverAtlas.Settings.Storage.Backups;

internal static class BackupApi
{
    internal static void Map(WebApplication app)
    {
        var backups = app.MapGroup("/api/storage/workspace-backups").WithMetadata(new OwnerOnly()).AddEndpointFilter(Boundary);
        backups.MapPut("/preferences", SavePreferences)
            .WithMetadata(new NotAnExportAttribute("Changes local backup preferences."));
        backups.MapGet("/{workspace:guid}/{point:guid}/download", Download)
            .WithMetadata(new ExportAudienceAttribute(ExportAudience.Private));
    }

    static async ValueTask<object?> Boundary(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var http = invocation.HttpContext;
        http.Response.Headers.CacheControl = "no-store";
        if (!LocalRequest.IsSameOrigin(http.Request, requireOrigin: !HttpMethods.IsGet(http.Request.Method)))
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        try { return await next(invocation); }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested) { return Results.Empty; }
        catch { return Results.StatusCode(StatusCodes.Status503ServiceUnavailable); }
    }

    static async Task<IResult> SavePreferences(WorkspaceBackups service, HttpContext http)
    {
        var refusal = LocalRequest.LimitJsonBody(http, 1024);
        if (refusal != 0) return Results.StatusCode(refusal);
        BackupPreferences? preferences;
        try { preferences = await http.Request.ReadFromJsonAsync<BackupPreferences>(http.RequestAborted); }
        catch (JsonException) { return Results.BadRequest(); }
        catch (BadHttpRequestException error) { return Results.StatusCode(error.StatusCode); }
        if (preferences is not { IsValid: true }) return Results.BadRequest();
        await service.SetPreferences(preferences, http.RequestAborted);
        return Results.NoContent();
    }

    static async Task<IResult> Download(Guid workspace, Guid point, HttpContext http, WorkspaceBackups service)
    {
        if (!LocalRequest.IsDirectLoopback(http)) return Results.NotFound();
        var file = await service.Download(workspace, point, http.RequestAborted);
        return file is null ? Results.NotFound() : Results.File(file, "application/json", "forever-atlas-workspace.json");
    }
}
