using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Advisor.Providers;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Providers.Consent;
using ForeverAtlas.Advisor.Providers.Privacy;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_replaying_external_sharing
{
    static readonly DateTimeOffset Now = new(2026, 1, 11, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("api.openai.com", AiProviderKind.OpenAiCompatible, true)]
    [InlineData("new-provider.example", AiProviderKind.OpenAiCompatible, false)]
    [InlineData("api.openai.com", AiProviderKind.Anthropic, false)]
    public async Task should_keep_consent_only_for_the_same_kind_and_host(string host, AiProviderKind kind, bool keepsConsent)
    {
        using var scenario = new ReadModelScenario<AiProviderSettings>();
        var workspace = WorkspaceId.New();
        var revision = Guid.NewGuid();
        await scenario.ProcessAppendedEvents([
            Event(workspace, new AiProviderConfigured(AiProviderKind.OpenAiCompatible, new("api.openai.com"), 443, new("old"), null, Guid.NewGuid()), 0),
            Event(workspace, new AiExternalSharingConsented(AiProviderKind.OpenAiCompatible, new("api.openai.com"), Guid.NewGuid()), 1),
            Event(workspace, new AiProviderConfigured(kind, new(host), 443, new("new"), null, revision), 2)
        ]);
        var settings = scenario.InstanceForEventSourceId(workspace)!;
        Assert.Equal(revision, settings.Revision);
        Assert.Equal(keepsConsent ? Now : (DateTimeOffset?)null, settings.Consent?.ConsentedAt);
    }

    [Fact]
    public async Task should_keep_consent_when_categories_change_but_clear_it_on_revocation()
    {
        using var scenario = new ReadModelScenario<AiProviderSettings>();
        var workspace = WorkspaceId.New();
        var revoked = Guid.NewGuid();
        await scenario.ProcessAppendedEvents([
            Event(workspace, new AiProviderConfigured(AiProviderKind.OpenAiCompatible, new("api.openai.com"), 443, new("fixture"), null, Guid.NewGuid()), 0),
            Event(workspace, new AiExternalSharingConsented(AiProviderKind.OpenAiCompatible, new("api.openai.com"), Guid.NewGuid()), 1),
            Event(workspace, new AiPrivacySettingsChanged(AdvisorDataClasses.Characters, Guid.NewGuid()), 2)
        ]);
        Assert.NotNull(scenario.InstanceForEventSourceId(workspace)?.Consent);
        await scenario.ProcessAppendedEvents([Event(workspace, new AiExternalSharingRevoked(revoked), 3)]);
        var settings = scenario.InstanceForEventSourceId(workspace)!;
        Assert.Null(settings.Consent);
        Assert.Equal(revoked, settings.Revision);
        Assert.Equal(AdvisorDataClasses.Characters, settings.DataClasses);
    }

    static AppendedEvent Event(WorkspaceId workspace, object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(workspace) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()), SequenceNumber = sequence, Occurred = Now
    }, fact);
}
