// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using ForeverAtlas.Exporting;
using Microsoft.AspNetCore.Mvc;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

namespace ForeverAtlas.Settings.SetupVault.Listing;

internal static class SetupVaultApi
{
    // JSON may represent every byte as a six-byte escape. Leave room for metadata and the envelope.
    const int MaxBodyBytes = 420 * 1024;

    internal static void Map(WebApplication app)
    {
        var vault = app.MapGroup("/api/settings/setup-vault/{workspace:guid}")
            .WithMetadata(new OwnerOnly(), new ExportAudienceAttribute(ExportAudience.Private))
            .AddEndpointFilter(async (context, next) =>
                LocalRequest.IsDirectLoopback(context.HttpContext) ? await next(context) : Results.StatusCode(StatusCodes.Status403Forbidden));
        vault.MapGet("", List);
        vault.MapPut("/{entry:guid}", Save);
        vault.MapDelete("/{entry:guid}", Remove);
    }

    static async Task<IResult> List(Guid workspace, HttpContext http, [FromServices] IReadModels models, [FromServices] RetiredSources retired)
    {
        var id = new WorkspaceId(workspace);
        if (await retired.IsRetired(id) ||
            await models.GetInstanceById<WorkspaceContents>(workspace).WaitAsync(http.RequestAborted) is not { IsDeleted: false, IsDemo: false })
            return Results.NotFound();
        var vault = await models.GetInstanceById<AddonSetupVault>(workspace).WaitAsync(http.RequestAborted);
        if (await retired.IsRetired(id)) return Results.NotFound();
        return Results.Ok((vault?.Entries ?? []).Select(entry => new
        {
            entry.Id,
            Revision = entry.Revision.ToString(CultureInfo.InvariantCulture),
            entry.Details
        }));
    }

    static async Task<IResult> Save(Guid workspace, Guid entry, HttpContext http, [FromServices] ICommandPipeline commands)
    {
        var refusal = LocalRequest.LimitJsonBody(http, MaxBodyBytes);
        if (refusal != 0) return Results.StatusCode(refusal);
        SaveRequest? request;
        try { request = await http.Request.ReadFromJsonAsync<SaveRequest>(http.RequestAborted); }
        catch (JsonException) { return Results.BadRequest(); }
        catch (BadHttpRequestException error) { return Results.StatusCode(error.StatusCode); }
        if (entry == Guid.Empty || request?.Details?.IsValid() != true) return Results.BadRequest();
        ulong? expected = null;
        if (request.ExpectedRevision is { } supplied)
        {
            if (!ulong.TryParse(supplied, NumberStyles.None, CultureInfo.InvariantCulture, out var revision)) return Results.BadRequest();
            expected = revision;
        }
        var result = await commands.Execute(new SaveAddonSetup(new(workspace), entry, expected, request.Details),
            http.RequestServices, http.RequestAborted);
        return result.IsSuccess ? Results.NoContent() : Results.Conflict();
    }

    static async Task<IResult> Remove(Guid workspace, Guid entry, ulong revision, HttpContext http, [FromServices] ICommandPipeline commands)
    {
        var result = await commands.Execute(new RemoveAddonSetup(new(workspace), entry, revision), http.RequestServices, http.RequestAborted);
        return result.IsSuccess ? Results.NoContent() : Results.Conflict();
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    sealed record SaveRequest(string? ExpectedRevision, AddonSetupDetails? Details);
}
