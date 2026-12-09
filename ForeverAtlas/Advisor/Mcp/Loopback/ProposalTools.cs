using System.ComponentModel;
using System.Text.Json;
using Cratis.Arc.Commands;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ForeverAtlas.Advisor.Mcp.Loopback;

[McpServerToolType]
internal sealed class ProposalTools(IHttpContextAccessor accessor)
{
    [McpServerTool(Name = WriteToolArguments.Reminder, ReadOnly = false, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Queue one workspace-level Agenda reminder for the user's approval; does not create a reminder.")]
    public Task<ProposalReceipt> Reminder(
        [Description("Reminder text, at most 300 characters.")] string text,
        [Description("ISO 8601 date/time with seconds and an explicit UTC or numeric offset.")] string dueAt,
        CancellationToken token) => Propose(WriteToolArguments.Reminder, WriteToolArguments.ForReminder(text, dueAt), token);

    [McpServerTool(Name = WriteToolArguments.Goal, ReadOnly = false, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Queue one manual collection goal for the user's approval; does not add the goal.")]
    public Task<ProposalReceipt> Goal(
        [Description("0=mount, 1=pet, 2=appearance, 3=achievement, 4=exploration, 5=other.")] int kind,
        [Description("Positive in-game collectible ID.")] int collectibleId,
        [Description("Estimated play block in minutes, 1–480.")] int blockMinutes,
        CancellationToken token) => Propose(WriteToolArguments.Goal, WriteToolArguments.ForGoal(kind, collectibleId, blockMinutes), token);

    public static async Task<bool> Available(HttpContext? http)
    {
        if (http is null || AuthorizedGrant(http) is not { } grant) return false;
        var models = http.RequestServices.GetRequiredService<IReadModels>();
        return await WorkspaceToolAccess.AuthorizeLocalWorkspace(grant.WorkspaceId, models) is not null &&
            await models.GetInstanceById<McpWriteProposalSettings>(grant.WorkspaceId.Value) is { Enabled: true } settings && settings.Id == grant.WorkspaceId;
    }

    public static McpRequestHandler<ListToolsRequestParams, ListToolsResult> FilterList(McpRequestHandler<ListToolsRequestParams, ListToolsResult> next) =>
        async (context, token) =>
        {
            var result = await next(context, token);
            if (!await Available(context.Services?.GetService<IHttpContextAccessor>()?.HttpContext))
                result.Tools = result.Tools.Where(tool => !WriteToolArguments.Contains(tool.Name)).ToList();
            return result;
        };

    public static McpRequestHandler<CallToolRequestParams, CallToolResult> FilterCall(McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        (context, token) => context.Params is { } call && WriteToolArguments.Contains(call.Name)
            ? CallProposal(context, call, next, token) : next(context, token);

    static async ValueTask<CallToolResult> CallProposal(RequestContext<CallToolRequestParams> context, CallToolRequestParams call,
        McpRequestHandler<CallToolRequestParams, CallToolResult> next, CancellationToken token)
    {
        var http = context.Services?.GetService<IHttpContextAccessor>()?.HttpContext;
        if (http is null) throw new McpProtocolException($"Unknown tool: '{call.Name}'", McpErrorCode.InvalidParams);
        var clock = http.RequestServices.GetRequiredService<TimeProvider>();
        var started = clock.GetTimestamp();
        var outcome = "Denied";
        try
        {
            if (!await Available(http)) throw new McpProtocolException($"Unknown tool: '{call.Name}'", McpErrorCode.InvalidParams);
            outcome = "Invalid";
            if (!HasExpectedArguments(call)) throw new McpException("Invalid proposal arguments.");
            var result = await next(context, token);
            outcome = result.IsError == true ? "Rejected" : "Queued";
            return result;
        }
        finally
        {
            ReviewedDiagnostic.Log(http.RequestServices.GetRequiredService<ILogger<ProposalTools>>(), LogLevel.Information,
                $"Local MCP {call.Name} catalog {ToolCatalog.Version}: {outcome} in {clock.GetElapsedTime(started).TotalMilliseconds} ms.");
        }
    }

    static bool HasExpectedArguments(CallToolRequestParams call) => call.Name switch
    {
        WriteToolArguments.Reminder => call.Arguments is { Count: 2 } && HasString(call, "text") &&
            HasString(call, "dueAt"),
        WriteToolArguments.Goal => call.Arguments is { Count: 3 } && HasInt(call, "kind") &&
            HasInt(call, "collectibleId") && HasInt(call, "blockMinutes"),
        _ => false
    };

    static bool HasString(CallToolRequestParams call, string key) =>
        call.Arguments!.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String;

    static bool HasInt(CallToolRequestParams call, string key) =>
        call.Arguments!.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _);

    async Task<ProposalReceipt> Propose(string tool, string? arguments, CancellationToken token)
    {
        var http = accessor.HttpContext ?? throw new McpException("Not authorized.");
        var grant = AuthorizedGrant(http) ?? throw new McpException("Not authorized.");
        if (arguments is null || WriteToolArguments.ToCommand(tool, arguments, grant.WorkspaceId) is not { } action)
            throw new McpException("Invalid proposal arguments.");

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token, http.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        var pipeline = http.RequestServices.GetRequiredService<ICommandPipeline>();
        if (!(await pipeline.Validate(action, deadline.Token)).IsSuccess)
            throw new McpException("Invalid proposal arguments.");
        if (AuthorizedGrant(http) is null) throw new McpException("Not authorized.");

        var id = ProposalId.New();
        var result = await pipeline.Execute(new ProposeMcpWrite(id, grant.WorkspaceId, tool, arguments, new(grant.PublicId), grant.ExpiresAt), deadline.Token);
        if (!result.IsSuccess) throw new McpException("The proposal could not be queued. It may be disabled in this workspace.");
        return new(id.Value, "pending");
    }

    static McpGrant? AuthorizedGrant(HttpContext http) =>
        http.Features.Get<McpGrant>() is { } grant && grant.Allows(http.Request, http.RequestServices.GetRequiredService<TimeProvider>())
            ? grant : null;
}

public sealed record ProposalReceipt(Guid ProposalId, string Status);
