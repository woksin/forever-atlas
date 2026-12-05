using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Proposing;

[Command]
[ProtocolOnly]
public record ProposeMcpWrite(ProposalId ProposalId, WorkspaceId WorkspaceId, string Tool, [property: NotAudited] string Arguments, Guid ClientGrantId)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ProposalId;

    public Result<EventForEventSourceId, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] Workspace workspace,
        [LookUpBy(nameof(WorkspaceId))] McpWriteProposalSettings? settings,
        McpWriteProposal? existing,
        TimeProvider clock)
    {
        if (settings is not { Enabled: true } || existing is not null)
            return ValidationResult.Error("The proposal cannot be queued.");

        var now = clock.GetUtcNow();
        return new EventForEventSourceId(ProposalId, new McpWriteProposed(WorkspaceId, Tool, Arguments, ClientGrantId,
            now.ToUnixTimeMilliseconds(), now.AddHours(24).ToUnixTimeMilliseconds()));
    }
}

[EventType("mcp-write-proposed")]
public record McpWriteProposed(WorkspaceId WorkspaceId, string Tool, string Arguments, Guid ClientGrantId, long ProposedAt, long ExpiresAt);
