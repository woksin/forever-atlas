using System.Text;
using System.Text.Json;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ForeverAtlas.Advisor.Mcp.Loopback;

internal sealed record McpRelease(DateTimeOffset At, Guid ClientGrantId, string Operation, string Result);

// This is a short-lived local disclosure view, not a diagnostic log or a record of client receipt.
internal sealed class McpDisclosure : IDisposable
{
    const int Capacity = 20;
    readonly Lock _gate = new();
    readonly TimeProvider _clock;
    readonly ITimer _purge;
    readonly Queue<(WorkspaceId Workspace, McpRelease Release)> _recent = new();

    public McpDisclosure(TimeProvider clock)
    {
        _clock = clock;
        var cadence = TimeSpan.FromSeconds(15);
        _purge = clock.CreateTimer(_ => { lock (_gate) Prune(); }, null, cadence, cadence);
    }

    public void Dispose() => _purge.Dispose();

    public void Record(McpGrant grant, string operation, string result)
    {
        lock (_gate)
        {
            Prune();
            if (_recent.Count == Capacity) _recent.Dequeue();
            _recent.Enqueue((grant.WorkspaceId, new(_clock.GetUtcNow(), grant.PublicId, operation, result)));
        }
    }

    public McpRelease[] ForWorkspace(WorkspaceId workspace)
    {
        lock (_gate)
        {
            Prune();
            return [.. _recent.Where(entry => entry.Workspace == workspace).Reverse().Select(entry => entry.Release)];
        }
    }

    void Prune()
    {
        var since = _clock.GetUtcNow().AddMinutes(-15);
        while (_recent.TryPeek(out var entry) && entry.Release.At <= since) _recent.Dequeue();
    }

    public static void Map(RouteGroupBuilder group) => group.MapGet("/{workspaceId:guid}/mcp-disclosure",
        async (Guid workspaceId, IReadModels models, McpDisclosure disclosure) =>
        {
            WorkspaceId workspace = new(workspaceId);
            if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null) return Results.NotFound();
            return Results.Ok(disclosure.ForWorkspace(workspace));
        }).WithMetadata(new ExportAudienceAttribute(ExportAudience.Private));
}

internal static class McpReleaseBoundary
{
    const int MaximumResultBytes = 512 * 1024;

    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Tool(McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        (context, token) => Invoke(context.Services, $"tools/call: {context.Params?.Name}", deadline => next(context, deadline), token);

    public static McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> Resource(McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> next) =>
        (context, token) => Invoke(context.Services, $"resources/read: {context.Params?.Uri}", deadline => next(context, deadline), token);

    public static McpRequestHandler<GetPromptRequestParams, GetPromptResult> Prompt(McpRequestHandler<GetPromptRequestParams, GetPromptResult> next) =>
        (context, token) => Invoke(context.Services, $"prompts/get: {context.Params?.Name}", deadline => next(context, deadline), token);

    static async ValueTask<TResult> Invoke<TResult>(IServiceProvider? requestServices, string operation,
        Func<CancellationToken, ValueTask<TResult>> next, CancellationToken token)
    {
        var http = requestServices?.GetService<IHttpContextAccessor>()?.HttpContext;
        if (http?.Features.Get<McpGrant>() is not { } grant) throw new McpException("Not authorized.");
        var services = http.RequestServices;
        var clock = services.GetRequiredService<TimeProvider>();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token, http.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        if (!grant.Allows(http.Request, clock) ||
            await WorkspaceToolAccess.AuthorizeLocalWorkspace(grant.WorkspaceId, services.GetRequiredService<IReadModels>()).WaitAsync(deadline.Token) is null)
            throw new McpException("Not authorized.");
        if (!services.GetRequiredService<AdvisorBudget>().TryAcquireMcp(grant.WorkspaceId))
            throw new McpException("The workspace MCP daily budget is exhausted.");

        deadline.Token.ThrowIfCancellationRequested();
        if (!grant.Allows(http.Request, clock)) throw new McpException("Not authorized.");
        var result = await next(deadline.Token);
        var json = JsonSerializer.SerializeToUtf8Bytes(result, McpJsonUtilities.ProtocolOptions);
        deadline.Token.ThrowIfCancellationRequested();
        if (!grant.Allows(http.Request, clock)) throw new McpException("Not authorized.");
        if (json.Length > MaximumResultBytes) throw new McpException("The MCP result is too large.");
        using var released = JsonDocument.Parse(json);
        if (AddonSetupDetails.ContainsPrivateField(released.RootElement)) throw new McpException("The MCP result cannot be shared.");
        if (result is not CallToolResult { IsError: true })
            services.GetRequiredService<McpDisclosure>().Record(grant, operation, Encoding.UTF8.GetString(json));
        return result;
    }
}
