using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using ForeverAtlas.Advisor.Mcp.Proposals.Deciding;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Inbox;

internal sealed class ProposalInboxApi(IReadModels models, ForeverAtlasDbContext db, ICommandPipeline commands, TimeProvider clock)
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
        var now = clock.GetUtcNow().ToUnixTimeMilliseconds();
        var scoped = db.McpWriteProposals.Where(proposal => proposal.WorkspaceId == workspace);
        var filtered = decided
            ? scoped.Where(proposal => proposal.DecidedAt != null || proposal.ExpiresAt <= now)
            : scoped.Where(proposal => proposal.DecidedAt == null && proposal.ExpiresAt > now);
        var rows = await filtered.OrderByDescending(proposal => proposal.ProposedAt).ThenBy(proposal => proposal.Id)
            .Skip(page * PageSize).Take(PageSize + 1).ToArrayAsync(token);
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

    async Task<IResult> Execute(WorkspaceId workspace, object command, CancellationToken token)
    {
        if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null) return Results.NotFound();
        var result = await commands.Execute(command, token);
        return result.IsSuccess ? Results.NoContent() : Results.Conflict();
    }

    async Task<IResult> Decide(WorkspaceId workspace, ProposalId id, Decision request, bool approve, CancellationToken token)
    {
        if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(workspace, models) is null ||
            !await db.McpWriteProposals.AnyAsync(proposal => proposal.WorkspaceId == workspace && proposal.Id == id, token))
            return Results.NotFound();
        if (request.Revision is not { Length: 64 }) return Results.BadRequest();

        var result = await commands.Execute(new DecideMcpWrite(id, workspace, approve, request.Revision), token);
        return result.IsSuccess ? Results.NoContent() : Results.Conflict();
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record Decision(string Revision);
    public sealed record ChangeSetting(bool Enabled);
}
