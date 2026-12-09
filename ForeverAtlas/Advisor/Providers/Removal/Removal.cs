using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Advisor.Providers.Removal;

[Command]
[ProtocolOnly]
public record RemoveAiProvider(WorkspaceId WorkspaceId, Guid Revision)
{
    public AiProviderRemoved Handle() => new(Revision);
}

[OwnedBy(EventOwnership.Global)]
[EventType("ai-provider-removed")]
public record AiProviderRemoved(Guid Revision);
