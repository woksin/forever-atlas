using System.Text.Json;
using ForeverAtlas.Exporting;
using ForeverAtlas.Settings.Blizzard.Probing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Microsoft.AspNetCore.Mvc;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Settings.Blizzard.Profile;

internal sealed class ProfileApi(BlizzardConfiguration configuration, BlizzardProbe probe, BlizzardClient client,
    ProfileFlow flow, ProfileSecrets secrets, IReadModels models, RetiredSources retired, ForeverAtlasDbContext db, TimeProvider clock)
{
    internal static void Map(WebApplication app)
    {
        var owner = app.MapGroup("/api/settings/blizzard")
            .WithMetadata(new OwnerOnly(), new ExportAudienceAttribute(ExportAudience.Private));
        owner.MapGet("/status", (Guid? workspace, HttpContext http, [FromServices] ProfileApi api) => api.Status(workspace, http));
        owner.MapPost("/{workspace:guid}/link", (Guid workspace, HttpContext http, [FromServices] ProfileApi api) => api.Owner(workspace, http, api.Begin));
        owner.MapPost("/{workspace:guid}/suggestions", (Guid workspace, HttpContext http, [FromServices] ProfileApi api) => api.Owner(workspace, http, api.Suggest));
        owner.MapDelete("/{workspace:guid}/link", (Guid workspace, HttpContext http, [FromServices] ProfileApi api) => api.Owner(workspace, http, api.Unlink));
        app.MapGet(BlizzardConfiguration.CallbackPath, (HttpContext http, [FromServices] ProfileApi api) => api.Callback(http));
    }

    async Task<IResult> Owner(Guid workspace, HttpContext http, Func<Guid, HttpContext, Task<IResult>> action)
    {
        // OwnerOnly enforces the same-origin local session. Take the gate before testing the workspace barrier.
        if (!LocalRequest.IsDirectLoopback(http)) return Results.StatusCode(403);
        if (!flow.Gate.Wait(0)) return Results.StatusCode(429);
        try { return await Active(workspace) ? await action(workspace, http) : Results.NotFound(); }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error)) { return Results.StatusCode(503); }
        finally { flow.Gate.Release(); }
    }

    async Task<IResult> Status(Guid? workspace, HttpContext http)
    {
        if (!LocalRequest.IsDirectLoopback(http)) return Results.StatusCode(403);
        if (!flow.Gate.Wait(0)) return Results.StatusCode(429);
        try
        {
            var id = workspace.GetValueOrDefault();
            var active = id != Guid.Empty && await Active(id);
            return Results.Ok(new
            {
                probeEnabled = configuration.Enabled,
                profileEnabled = active && configuration.Enabled && configuration.IsReturnOrigin(http.Request),
                probe = probe.Read(),
                hasLink = active && secrets.Exists(id),
                canReadProfile = active && configuration.Enabled && ActiveToken(id) is not null
            });
        }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error)) { return Results.StatusCode(503); }
        finally { flow.Gate.Release(); }
    }

    async Task<IResult> Begin(Guid workspace, HttpContext http)
    {
        if (!configuration.Enabled || !configuration.IsReturnOrigin(http.Request)) return Results.NotFound();
        var refusal = LocalRequest.LimitJsonBody(http, 256);
        if (refusal != 0) return Results.StatusCode(refusal);
        Consent? request;
        try { request = await http.Request.ReadFromJsonAsync<Consent>(http.RequestAborted); }
        catch (JsonException) { return Results.BadRequest(); }
        catch (BadHttpRequestException error) { return Results.StatusCode(error.StatusCode); }
        if (request?.Accepted != true) return Results.BadRequest();
        return Results.Ok(new { authorizationUrl = flow.Begin(workspace, http, configuration) });
    }

    async Task<IResult> Callback(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers["Referrer-Policy"] = "no-referrer";
        // The same-origin/session cookie cannot be required on the return from Blizzard. Only this exact
        // route accepts the cross-site navigation, with single-use state and a dedicated browser nonce.
        if (!configuration.Enabled || !LocalRequest.IsDirectLoopback(http) || !configuration.IsReturnOrigin(http.Request) ||
            http.Request.PathBase.HasValue || http.Request.Path.Value != BlizzardConfiguration.CallbackPath)
            return Results.NotFound();
        if (!flow.Gate.Wait(0)) return Complete(false);
        try
        {
            var pending = flow.Take(http);
            var code = ProfileFlow.SingleQuery(http.Request, "code");
            if (pending is null || http.Request.Query.ContainsKey("error") || code is not { Length: > 0 and <= 2048 } ||
                code.Any(c => c is < '!' or > '~') || !await Active(pending.Workspace)) return Complete(false);

            var reply = await client.ExchangeCode(code, pending.Verifier, http.RequestAborted);
            if (reply.Value is not { } access || !await Active(pending.Workspace)) return Complete(false);
            secrets.Write(pending.Workspace, access);
            return Complete(true);
        }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error)) { return Complete(false); }
        finally { flow.Gate.Release(); }
    }

    async Task<IResult> Suggest(Guid workspace, HttpContext http)
    {
        if (!configuration.Enabled || ActiveToken(workspace) is not { } access) return Results.Conflict();
        var reply = await client.FetchProfile(access, http.RequestAborted);
        var checkedAt = clock.GetUtcNow();
        var suggestions = reply.Value is { Length: > 0 } characters
            ? await ProfileSuggestions.Match(db, workspace, configuration.Region!, characters, checkedAt, http.RequestAborted)
            : [];
        if (!await Active(workspace)) return Results.NotFound();
        return Results.Ok(new
        {
            @namespace = configuration.ProfileNamespace, scope = BlizzardConfiguration.ProfileScope,
            statusClass = reply.StatusClass, answered = reply.Value is not null, checkedAt, suggestions
        });
    }

    Task<IResult> Unlink(Guid workspace, HttpContext http)
    {
        flow.Unlink(workspace);
        return Task.FromResult(Results.NoContent());
    }

    async Task<bool> Active(Guid workspace)
    {
        var id = new WorkspaceId(workspace);
        return workspace != Guid.Empty && !await retired.IsRetired(id) &&
            await models.GetInstanceById<Workspace>(id.Value) is { IsDemo: false } found && found.Id == id;
    }

    BlizzardAccess? ActiveToken(Guid workspace)
    {
        try { return secrets.Read(workspace) is { } access && access.ExpiresAt > clock.GetUtcNow() ? access : null; }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error)) { return null; }
    }

    static IResult Complete(bool linked) => Results.LocalRedirect(linked ? "/settings?blizzard=linked#blizzard" : "/settings?blizzard=failed#blizzard");

    sealed record Consent(bool Accepted);
}
