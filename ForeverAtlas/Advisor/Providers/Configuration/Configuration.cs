using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Advisor.Providers.Consent;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Advisor.Providers.Removal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Advisor.Providers.Configuration;

// Only the guarded loopback HTTP adapter can create this command. It never carries a key.
[Command]
[ProtocolOnly]
public record ConfigureAiProvider(WorkspaceId WorkspaceId, AiProviderConfigured Configuration)
{
    public AiProviderConfigured Handle() => Configuration;
}

[OwnedBy(EventOwnership.Global)]
[EventType("ai-provider-configured")]
public record AiProviderConfigured(AiProviderKind Kind, ProviderHost Host, int Port, ProviderModel Model, ProviderCredentialId? CredentialId, Guid Revision);

[ReadModel]
public record AiProviderSettings(
    WorkspaceId Id,
    Guid Revision,
    AiProviderKind? Kind,
    ProviderHost? Host,
    int? Port,
    ProviderModel? Model,
    ProviderCredentialId? CredentialId,
    AdvisorDataClasses DataClasses,
    ExternalSharingConsent? Consent = null)
{
    public static AiProviderSettings? Reduce(WorkspaceDeleted removed, AiProviderSettings? current) => null;

    public static AiProviderSettings Reduce(AiProviderConfigured configured, AiProviderSettings? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), configured.Revision, configured.Kind, configured.Host,
            configured.Port, configured.Model, configured.CredentialId, current?.DataClasses ?? AdvisorDataClasses.None,
            current?.Consent is { } consent && consent.Kind == configured.Kind && consent.Host == configured.Host ? consent : null);

    public static AiProviderSettings? Reduce(AiProviderRemoved removed, AiProviderSettings? current) => current is null ? null : current with
    {
        Kind = null, Host = null, Port = null, Model = null, CredentialId = null, Consent = null, Revision = removed.Revision
    };

    public static AiProviderSettings Reduce(AiPrivacySettingsChanged updated, AiProviderSettings? current, EventContext context) =>
        (current ?? new(new(Guid.Parse(context.EventSourceId.Value)), updated.Revision, null, null, null, null, null, AdvisorDataClasses.None, null))
            with { DataClasses = updated.DataClasses, Revision = updated.Revision };

    public static AiProviderSettings? Reduce(AiExternalSharingConsented consented, AiProviderSettings? current, EventContext context) =>
        current is null ? null : current with { Consent = new(consented.Kind, consented.Host, context.Occurred), Revision = consented.Revision };

    public static AiProviderSettings? Reduce(AiExternalSharingRevoked revoked, AiProviderSettings? current) =>
        current is null ? null : current with { Consent = null, Revision = revoked.Revision };
}
