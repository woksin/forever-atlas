using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using ForeverAtlas.Advisor.Mcp.Proposals.Deciding;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Inbox;

internal sealed class ProposalInboxApi(IReadModels models, ICommandPipeline commands, TimeProvider clock)
{
    const int PageSize = 20;

    public static void Map(RouteGroupBuilder advisor)
    {
        var group = advisor.MapGroup("/{workspaceId:guid}/proposals");
        group.MapGet("", (Guid workspaceId, bool decided, int page, ProposalInboxApi api, CancellationToken token) =>
            api.List(new(workspaceId), decided, page, token))
            .WithMetadata(new ExportAudienceAttribute(ExportAudience.Private));
        group.MapPost("/settings", (Guid workspaceId, ChangeSetting request, ProposalInboxApi api, CancellationToken token) =>
            api.Execute(new(workspaceId), new SetMcpWriteProposals(new(workspaceId), request.Enabled), token))
            .WithMetadata(new NotAnExportAttribute("Changes the local proposal setting."));
        group.MapPost("/{proposalId:guid}/approve", (Guid workspaceId, Guid proposalId, Decision request, ProposalInboxApi api, CancellationToken token) =>
            api.Decide(new(workspaceId), new(proposalId), request, true, token))
            .WithMetadata(new NotAnExportAttribute("Applies a proposed write locally."));
        group.MapPost("/{proposalId:guid}/reject", (Guid workspaceId, Guid proposalId, Decision request, ProposalInboxApi api, CancellationToken token) =>
            api.Decide(new(workspaceId), new(proposalId), request, false, token))
            .WithMetadata(new NotAnExportAttribute("Rejects a proposed local write."));
    }

    async Task<IResult> List(WorkspaceId workspace, bool decided, int page, CancellationToken token)
    {
        if (page is < 0 or >= int.MaxValue / PageSize) return Results.BadRequest();
        if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null) return Results.NotFound();

        var settings = await models.GetInstanceById<McpWriteProposalSettings>(workspace.Value);
        var rows = await Page(models, workspace, decided, page, clock.GetUtcNow().ToUnixTimeMilliseconds(), token);
        var proposals = rows.Take(PageSize).Select(proposal => new
        {
            id = proposal.Id.Value,
            proposal.Tool,
            proposal.Arguments,
            ClientGrantId = proposal.ClientGrantId?.Value ?? Guid.Empty,
            proposal.ProposedAt,
            proposal.ExpiresAt,
            proposal.DecidedAt,
            proposal.Approved,
            revision = proposal.Revision()
        });
        return Results.Ok(new { enabled = settings is { Enabled: true } && settings.Id == workspace, proposals, hasMore = rows.Length > PageSize });
    }

    /// <summary>One page of a workspace's proposals plus one look-ahead row.</summary>
    internal static async Task<McpWriteProposal[]> Page(IReadModels models, WorkspaceId workspace, bool decided, int page, long now, CancellationToken token)
    {
        var scoped = await models.Current<McpWriteProposal>(proposal => proposal.WorkspaceId == workspace).WaitAsync(token);
        var filtered = decided
            ? scoped.Where(proposal => proposal.DecidedAt != null || proposal.ExpiresAt <= now)
            : scoped.Where(proposal => proposal.DecidedAt == null && proposal.ExpiresAt > now);
        return filtered.OrderByDescending(proposal => proposal.ProposedAt).ThenBy(proposal => proposal.Id.Value)
            .Skip(page * PageSize).Take(PageSize + 1).ToArray();
    }

    async Task<bool> Exists(WorkspaceId workspace, ProposalId id, CancellationToken token) =>
        (await models.Current<McpWriteProposal>(proposal => proposal.WorkspaceId == workspace && proposal.Id == id).WaitAsync(token)).Count > 0;

    async Task<IResult> Execute(WorkspaceId workspace, object command, CancellationToken token)
    {
        if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null) return Results.NotFound();
        var result = await commands.Execute(command, token);
        return result.IsSuccess ? Results.NoContent() : Results.Conflict();
    }

    async Task<IResult> Decide(WorkspaceId workspace, ProposalId id, Decision request, bool approve, CancellationToken token)
    {
        if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null || !await Exists(workspace, id, token))
            return Results.NotFound();
        if (request.Revision is not { Length: 64 }) return Results.BadRequest();

        var result = await commands.Execute(new DecideMcpWrite(id, workspace, approve, request.Revision), token);
        return result.IsSuccess ? Results.NoContent() : Results.Conflict();
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record Decision(string Revision);
    public sealed record ChangeSetting(bool Enabled);
}
