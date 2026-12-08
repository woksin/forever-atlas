using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Advisor.Providers.Consent;

[Command]
[ProtocolOnly]
public record ConsentToExternalSharing(WorkspaceId WorkspaceId, AiExternalSharingConsented Consent)
{
    public AiExternalSharingConsented Handle() => Consent;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("ai-external-sharing-consented")]
public record AiExternalSharingConsented(AiProviderKind Kind, ProviderHost Host, Guid Revision);

[Command]
[ProtocolOnly]
public record RevokeExternalSharing(WorkspaceId WorkspaceId, Guid Revision)
{
    public AiExternalSharingRevoked Handle() => new(Revision);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("ai-external-sharing-revoked")]
public record AiExternalSharingRevoked(Guid Revision);

public record ExternalSharingConsent(AiProviderKind Kind, ProviderHost Host, DateTimeOffset ConsentedAt);
