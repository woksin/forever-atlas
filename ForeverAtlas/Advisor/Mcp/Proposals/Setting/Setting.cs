using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Advisor.Mcp.Proposals.Setting;

[Command]
[ProtocolOnly]
public record SetMcpWriteProposals(WorkspaceId WorkspaceId, bool Enabled)
{
    public McpWriteProposalsSet Handle(Workspace workspace) => new(Enabled);
}

[EventType("mcp-write-proposals-set")]
public record McpWriteProposalsSet(bool Enabled);

[ReadModel]
[FromEvent<McpWriteProposalsSet>]
[RemovedWith<WorkspaceDeleted>]
public record McpWriteProposalSettings(WorkspaceId Id, bool Enabled);
