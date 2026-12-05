using ForeverAtlas.Advisor.Mcp.Proposals.Deciding;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Advisor.Mcp.Proposals;

[ReadModel]
public record McpWriteProposal(ProposalId Id, WorkspaceId WorkspaceId, string Tool, string Arguments, Guid ClientGrantId,
    long ProposedAt, long ExpiresAt, long? DecidedAt = null, bool? Approved = null)
{
    public static McpWriteProposal? Reduce(WorkspaceItemRemoved removed, McpWriteProposal? current) => null;

    internal bool IsPendingIn(WorkspaceId workspace, long now) => WorkspaceId == workspace && DecidedAt is null && ExpiresAt > now;

    public static McpWriteProposal Reduce(McpWriteProposed proposed, McpWriteProposal? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), proposed.WorkspaceId, proposed.Tool, proposed.Arguments,
            proposed.ClientGrantId, proposed.ProposedAt, proposed.ExpiresAt);

    public static McpWriteProposal? Reduce(McpWriteApproved approved, McpWriteProposal? current) =>
        current is { DecidedAt: null } ? current with { DecidedAt = approved.DecidedAt, Approved = true } : current;

    public static McpWriteProposal? Reduce(McpWriteRejected rejected, McpWriteProposal? current) =>
        current is { DecidedAt: null } ? current with { DecidedAt = rejected.DecidedAt, Approved = false } : current;
}
