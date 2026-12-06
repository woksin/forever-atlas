using System.Net.Http.Headers;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Status;

namespace ForeverAtlas.Workspaces.Workspace.Erasure;

internal sealed class ConnectorErasure
{
    // Browser session proofs are deliberately not accepted on the Connector routes, even with a bearer.
    internal static bool Allows(HttpContext http) => LocalRequest.IsDirectLoopback(http) &&
        !http.Request.Headers.Keys.Any(header => header.Equals("Cookie", StringComparison.OrdinalIgnoreCase) ||
            header.Equals("Origin", StringComparison.OrdinalIgnoreCase) || header.Equals("Referer", StringComparison.OrdinalIgnoreCase) ||
            header.StartsWith("Sec-Fetch-", StringComparison.OrdinalIgnoreCase));
}

internal sealed class ConnectorErasureApi(ErasureJournal journal, IEventStore store, ConnectorErasureCredentials credentials, ErasureRequestGate gate)
{
    internal static void Map(WebApplication app)
    {
        // Secret exchange is explicit and local, not an Arc command with causation metadata.
        var management = app.MapGroup("/api/workspaces/{workspace:guid}/connector-cleanup-credential").WithMetadata(new OwnerOnly());
        management.MapPost("", (Guid workspace, HttpContext http, ConnectorErasureApi api) => api.Issue(workspace, http));
        management.MapDelete("", (Guid workspace, HttpContext http, ConnectorErasureApi api) => api.Revoke(workspace, http));

        var connector = app.MapGroup("/api/workspaces/erasure").WithMetadata(new ConnectorErasure());
        connector.MapGet("/pending-connector-cleanup", (HttpContext http, ConnectorErasureApi api) => api.Pending(http));
        connector.MapPost("/connector-cleanup-confirmed", (HttpContext http, ConnectorErasureApi api) => api.Confirm(http));
    }

    internal async Task<IResult> Issue(Guid workspace, HttpContext http)
    {
        if (!CanManage(http)) return Results.StatusCode(403);
        if (workspace == Guid.Empty) return Results.BadRequest();
        await gate.Lock.WaitAsync(http.RequestAborted);
        try
        {
            if ((await journal.Status(workspace))?.ConnectorCleanup == ConnectorCleanup.Confirmed) return Results.Conflict();
            var created = store.EventTypes.GetEventTypeFor(typeof(WorkspaceCreated));
            var deleted = store.EventTypes.GetEventTypeFor(typeof(WorkspaceDeleted));
            if ((await store.EventLog.GetForEventSourceIdAndEventTypes(workspace, [created, deleted])).Count == 0) return Results.NotFound();
            return Results.Ok(new { credential = credentials.Issue(workspace) });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Results.StatusCode(503); }
        finally { gate.Lock.Release(); }
    }

    async Task<IResult> Revoke(Guid workspace, HttpContext http)
    {
        if (!CanManage(http)) return Results.StatusCode(403);
        if (workspace == Guid.Empty) return Results.BadRequest();
        await gate.Lock.WaitAsync(http.RequestAborted);
        try { return credentials.Revoke(workspace) ? Results.NoContent() : Results.StatusCode(503); }
        finally { gate.Lock.Release(); }
    }

    internal async Task<IResult> Pending(HttpContext http)
    {
        var refusal = ReadProof(http, out var secret);
        if (refusal != 0) return Results.StatusCode(refusal);
        if (!Guid.TryParseExact(http.Request.Query["workspace"].ToString(), "D", out var workspace) || workspace == Guid.Empty)
            return Results.BadRequest();
        await gate.Lock.WaitAsync(http.RequestAborted);
        try
        {
            if (!credentials.Matches(workspace, secret)) return Results.StatusCode(403);
            var status = await journal.Status(workspace);
            if (status is null) return Results.NoContent();
            return status.ConnectorCleanup == ConnectorCleanup.Pending
                ? Results.Ok(new { workspaceId = workspace, status.ErasureId }) : Results.StatusCode(403);
        }
        finally { gate.Lock.Release(); }
    }

    internal async Task<IResult> Confirm(HttpContext http)
    {
        var refusal = ReadProof(http, out var secret);
        if (refusal != 0) return Results.StatusCode(refusal);
        var (receipt, errorStatus) = await ErasureApi.Read<CleanupReceipt>(http);
        if (receipt is null) return Results.StatusCode(errorStatus);
        if (!receipt.IsValid) return Results.BadRequest();
        await gate.Lock.WaitAsync(http.RequestAborted);
        try
        {
            if (!credentials.Matches(receipt.WorkspaceId, secret)) return Results.StatusCode(403);
            if (!receipt.Matches(await journal.Status(receipt.WorkspaceId))) return Results.StatusCode(403);
            await journal.Append(receipt.WorkspaceId, new ConnectorWorkspaceCleanupConfirmed(receipt.ErasureId, receipt.RemovedFileCount, receipt.SkippedOutOfScopeCount));
            // Confirmation consumes the key even if physical removal fails. The worker verifies removal separately.
            return credentials.Revoke(receipt.WorkspaceId) ? Results.NoContent() : Results.StatusCode(503);
        }
        finally { gate.Lock.Release(); }
    }

    static bool CanManage(HttpContext http) => LocalRequest.IsDirectLoopback(http) && LocalRequest.IsSameOrigin(http.Request);

    static int ReadProof(HttpContext http, out string secret)
    {
        secret = string.Empty;
        if (!ConnectorErasure.Allows(http)) return 403;
        if (!http.Request.Headers.TryGetValue("Authorization", out var values)) return 401;
        if (values.Count != 1 || !AuthenticationHeaderValue.TryParse(values[0], out var header)) return 403;
        if (!header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) ||
            header.Parameter is not { Length: ConnectorErasureCredentials.TokenLength } token) return 403;
        secret = token;
        return 0;
    }

    sealed record CleanupReceipt(Guid WorkspaceId, Guid ErasureId, int RemovedFileCount, int SkippedOutOfScopeCount)
    {
        internal bool IsValid => WorkspaceId != Guid.Empty && ErasureId != Guid.Empty && RemovedFileCount >= 0 && SkippedOutOfScopeCount >= 0;

        internal bool Matches(WorkspaceErasureStatus? status) => status is { ConnectorCleanup: ConnectorCleanup.Pending } && status.ErasureId == ErasureId;
    }
}
