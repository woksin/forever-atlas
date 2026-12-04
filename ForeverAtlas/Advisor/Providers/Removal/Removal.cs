using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Providers.Removal;

[Command]
[ProtocolOnly]
public record RemoveAiProvider(WorkspaceId WorkspaceId, Guid Revision)
{
    public AiProviderRemoved Handle() => new(Revision);
}

[EventType("ai-provider-removed")]
public record AiProviderRemoved(Guid Revision);
