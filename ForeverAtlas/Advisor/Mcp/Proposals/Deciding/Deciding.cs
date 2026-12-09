using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Deciding;

[Command]
[ProtocolOnly]
public record DecideMcpWrite(ProposalId ProposalId, WorkspaceId WorkspaceId, bool Approve, string Revision) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ProposalId;

    public async Task<Result<EventForEventSourceId, ValidationResult>> Handle(
        McpWriteProposal proposal,
        [LookUpBy(nameof(WorkspaceId))] Workspace workspace,
        [LookUpBy(nameof(WorkspaceId))] McpWriteProposalSettings? settings,
        ICommandPipeline pipeline,
        TimeProvider clock,
        CancellationToken token)
    {
        var now = clock.GetUtcNow().ToUnixTimeMilliseconds();
        if (workspace.Id != WorkspaceId || proposal.Id != ProposalId || !proposal.IsPendingIn(WorkspaceId, now) ||
            !string.Equals(proposal.Revision(), Revision, StringComparison.Ordinal))
            return ValidationResult.Error("The proposal is not pending in this workspace.");
        if (!Approve) return new EventForEventSourceId(ProposalId, new McpWriteRejected(now));
        if (settings is not { Enabled: true } || settings.Id != WorkspaceId) return ValidationResult.Error("Approval is not enabled in this workspace.");
        return await ApproveAction(proposal, pipeline, clock, token);
    }

    async Task<Result<EventForEventSourceId, ValidationResult>> ApproveAction(
        McpWriteProposal proposal, ICommandPipeline pipeline, TimeProvider clock, CancellationToken token)
    {
        if (WriteToolArguments.ToCommand(proposal.Tool, proposal.Arguments, proposal.WorkspaceId) is not { } command)
            return ValidationResult.Error("This proposal action is not supported.");

        // Both events commit together: the nested execution joins this command's transaction.
        var result = await pipeline.Execute(command, token);
        if (!result.IsSuccess) return ValidationResult.Error("The action is no longer valid.");
        var now = clock.GetUtcNow().ToUnixTimeMilliseconds();
        if (now >= proposal.ExpiresAt) return ValidationResult.Error("The proposal has expired.");
        return new EventForEventSourceId(ProposalId, new McpWriteApproved(now));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("mcp-write-approved")]
public record McpWriteApproved(long DecidedAt);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("mcp-write-rejected")]
public record McpWriteRejected(long DecidedAt);
