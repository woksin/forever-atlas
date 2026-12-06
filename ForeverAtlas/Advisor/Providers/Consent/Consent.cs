using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Providers.Consent;

[Command]
[ProtocolOnly]
public record ConsentToExternalSharing(WorkspaceId WorkspaceId, AiExternalSharingConsented Consent)
{
    public AiExternalSharingConsented Handle() => Consent;
}

[EventType("ai-external-sharing-consented")]
public record AiExternalSharingConsented(AiProviderKind Kind, ProviderHost Host, Guid Revision);

[Command]
[ProtocolOnly]
public record RevokeExternalSharing(WorkspaceId WorkspaceId, Guid Revision)
{
    public AiExternalSharingRevoked Handle() => new(Revision);
}

[EventType("ai-external-sharing-revoked")]
public record AiExternalSharingRevoked(Guid Revision);

public record ExternalSharingConsent(AiProviderKind Kind, ProviderHost Host, DateTimeOffset ConsentedAt);
