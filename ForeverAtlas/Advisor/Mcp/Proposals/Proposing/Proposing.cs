using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Advisor.Mcp.Proposals.Setting;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Proposing;

[Command]
[ProtocolOnly]
public record ProposeMcpWrite(ProposalId ProposalId, WorkspaceId WorkspaceId, string Tool, [property: NotAudited] string Arguments, McpClientGrantId ClientGrantId, DateTimeOffset GrantExpiresAt)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => ProposalId;

    public Result<EventForEventSourceId, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] Workspace workspace,
        [LookUpBy(nameof(WorkspaceId))] McpWriteProposalSettings? settings,
        McpWriteProposal? existing,
        TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        if (workspace.Id != WorkspaceId || settings is not { Enabled: true } || settings.Id != WorkspaceId ||
            existing is not null || GrantExpiresAt <= now)
            return ValidationResult.Error("The proposal cannot be queued.");

        return new EventForEventSourceId(ProposalId, new McpWriteProposed(WorkspaceId, Tool, Arguments, ClientGrantId?.Value ?? Guid.Empty,
            now.ToUnixTimeMilliseconds(), now.AddHours(24).ToUnixTimeMilliseconds()));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("mcp-write-proposed")]
public record McpWriteProposed(WorkspaceId WorkspaceId, string Tool, string Arguments, Guid ClientGrantId, long ProposedAt, long ExpiresAt);
