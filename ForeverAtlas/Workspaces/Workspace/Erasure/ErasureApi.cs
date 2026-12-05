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
        owner.MapPost("/owner-code", (HttpContext http, ErasureApi api) => api.Issue(http));
        owner.MapPost("/", (Guid workspace, HttpContext http, ErasureApi api) => api.Change(workspace, http, false));
        owner.MapPost("/retry", (Guid workspace, HttpContext http, ErasureApi api) => api.Change(workspace, http, true));

        var connector = app.MapGroup("/api/workspaces/erasure").WithMetadata(new ConnectorErasure());
        connector.MapGet("/pending-connector-cleanup", (Guid workspace, ErasureApi api) => api.Pending(workspace));
        connector.MapPost("/connector-cleanup-confirmed", (HttpContext http, ErasureApi api) => api.Confirm(http));
    }

    async Task<IResult> Status(Guid workspace, HttpContext http)
    {
        if (!Direct(http) && !codes.HasStatusGrant(http.Request)) return Results.StatusCode(403);
        return Results.Ok(await journal.Status(workspace));
    }

    IResult Issue(HttpContext http)
    {
        if (Direct(http)) return Results.NoContent();
        try { codes.Issue(); return Results.NoContent(); }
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
            if (!direct && !codes.Consume(request.OwnerCode, http)) return Results.StatusCode(403);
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

    async Task<IResult> Pending(Guid workspace)
    {
        var status = await journal.Status(workspace);
        return status is { Stage: ErasureStage.CompletedWithResiduals, ConnectorCleanup: ConnectorCleanup.Pending }
            ? Results.Ok(new ConnectorPending(workspace, status.ErasureId)) : Results.NoContent();
    }

    async Task<IResult> Confirm(HttpContext http)
    {
        var (request, errorStatus) = await Read<ConnectorConfirmation>(http);
        if (request is null) return Results.StatusCode(errorStatus);
        if (request.RemovedFileCount < 0 || request.SkippedOutOfScopeCount < 0) return Results.BadRequest();
        await gate.Lock.WaitAsync(http.RequestAborted);
        try
        {
            if (await journal.Status(request.WorkspaceId) is not { } status || status.ErasureId != request.ErasureId)
                return Results.Conflict();
            if (status.ConnectorCleanup == ConnectorCleanup.Pending)
                await journal.Append(request.WorkspaceId, new ConnectorWorkspaceCleanupConfirmed(status.ErasureId, request.RemovedFileCount, request.SkippedOutOfScopeCount));
            return Results.NoContent();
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
    sealed record ConnectorPending(Guid WorkspaceId, Guid ErasureId);
    sealed record ConnectorConfirmation(Guid WorkspaceId, Guid ErasureId, int RemovedFileCount, int SkippedOutOfScopeCount);
}

internal sealed class ErasureRequestGate : IDisposable
{
    internal SemaphoreSlim Lock { get; } = new(1, 1);

    public void Dispose() => Lock.Dispose();
}
