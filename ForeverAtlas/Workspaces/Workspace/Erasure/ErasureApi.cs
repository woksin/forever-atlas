using System.Text.Json;
using Cratis.Chronicle;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Workspaces.Workspace.Erasure;

internal sealed class OwnerOnly { }
internal sealed class ConnectorErasure { }

internal sealed class ErasureApi(ErasureJournal journal, IEventStore store, OwnerCode codes, TimeProvider clock, ErasureRequestGate gate)
{
    internal static void Map(WebApplication app)
    {
        var owner = app.MapGroup("/api/workspaces/{workspace:guid}/erasure").WithMetadata(new OwnerOnly());
        owner.MapGet("/", (Guid workspace, HttpContext http, ErasureApi api) => api.Status(workspace, http));
        owner.MapPost("/owner-code", (Guid workspace, HttpContext http, ErasureApi api) => api.Issue(workspace, http));
        owner.MapPost("/", (Guid workspace, HttpContext http, ErasureApi api) => api.Change(workspace, http, false));
        owner.MapPost("/retry", (Guid workspace, HttpContext http, ErasureApi api) => api.Change(workspace, http, true));

        var connector = app.MapGroup("/api/workspaces/erasure").WithMetadata(new ConnectorErasure());
        // Neither a loopback session nor a host-wide LAN device cookie proves Connector ownership
        // of a workspace. Leave cleanup pending until workspace-bound Connector pairing is available.
        connector.MapGet("/pending-connector-cleanup", () => Results.StatusCode(StatusCodes.Status403Forbidden));
        connector.MapPost("/connector-cleanup-confirmed", () => Results.StatusCode(StatusCodes.Status403Forbidden));
    }

    async Task<IResult> Status(Guid workspace, HttpContext http)
    {
        if (!Direct(http) && !codes.HasStatusGrant(workspace, http.Request)) return Results.StatusCode(403);
        return Results.Ok(await journal.Status(workspace));
    }

    IResult Issue(Guid workspace, HttpContext http)
    {
        if (workspace == Guid.Empty) return Results.BadRequest();
        if (Direct(http)) return Results.NoContent();
        try { return codes.Issue(workspace) ? Results.NoContent() : Results.StatusCode(429); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Results.StatusCode(503); }
    }

    async Task<IResult> Change(Guid workspace, HttpContext http, bool retry)
    {
        if (workspace == Guid.Empty) return Results.BadRequest();
        var (request, errorStatus) = await Read<OwnerRequest>(http);
        if (request is null) return Results.StatusCode(errorStatus);
        var direct = Direct(http);
        try
        {
            if (!direct && !codes.Consume(workspace, request.OwnerCode, http)) return Results.StatusCode(403);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Results.StatusCode(503); }
        if (!EraseWorkspace.IsConfirmed(request.Confirmation)) return Result(EraseOutcome.InvalidConfirmation);
        await gate.Lock.WaitAsync(http.RequestAborted);
        try
        {
            if (!retry)
                return Result(await new EraseWorkspace(workspace, request.Confirmation!).Handle(direct ? OwnerProof.DirectLoopback : OwnerProof.HostCode, journal, store, clock));
            if (await journal.Status(workspace) is not { IsTerminal: true } status) return Result(EraseOutcome.NothingToRetry);
            await journal.Append(workspace, new WorkspaceErasureRetryRequested(status.ErasureId));
            return Result(EraseOutcome.Accepted);
        }
        finally { gate.Lock.Release(); }
    }

    static async Task<(T? Request, int ErrorStatus)> Read<T>(HttpContext http) where T : class
    {
        var refusal = LocalRequest.LimitJsonBody(http, 4096);
        if (refusal != 0) return (null, refusal);
        try { return (await http.Request.ReadFromJsonAsync<T>(http.RequestAborted), 400); }
        catch (JsonException) { return (null, 400); }
    }

    static IResult Result(EraseOutcome outcome) => Results.Json(new { outcome = outcome.ToString() }, statusCode: outcome switch
    {
        EraseOutcome.Accepted => StatusCodes.Status202Accepted,
        EraseOutcome.InvalidConfirmation => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status409Conflict
    });

    static bool Direct(HttpContext http) => LocalRequest.IsDirectLoopback(http);

    sealed record OwnerRequest(string? Confirmation, string? OwnerCode);
}

internal sealed class ErasureRequestGate : IDisposable
{
    internal SemaphoreSlim Lock { get; } = new(1, 1);

    public void Dispose() => Lock.Dispose();
}
