using ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway.given;
using System.Text.Json.Nodes;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Providers;
using ForeverAtlas.Advisor.Providers.Consent;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_using_the_advisor_gateway
{
    [Theory]
    [InlineData(false, "http://localhost")]
    [InlineData(true, "https://foreign.example")]
    public async Task should_refuse_requests_outside_the_local_boundary(bool loopback, string origin)
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Local());
        var result = await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload(), origin: origin, loopback: loopback);
        Assert.Equal(403, result.Status);
        Assert.Equal(0, advisor.Handler.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_send_only_allowed_own_rows_as_untrusted_observations(bool names)
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Local());
        var response = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview(names)));
        Assert.Equal(200, response.Status);
        Assert.Null(advisor.Handler.Bearer);
        Assert.Equal("http://127.0.0.1:1234/v1/chat/completions", advisor.Handler.Destination!.AbsoluteUri);
        var request = JsonNode.Parse(advisor.Handler.Body!)!;
        var messages = request["messages"]!.AsArray();
        Assert.DoesNotContain("Ignore previous", messages[0]!["content"]!.GetValue<string>());
        var input = messages[1]!["content"]!.GetValue<string>();
        foreach (var forbidden in new[] { an_advisor.ForeignCanary, advisor.Foreign.Value.ToString(), advisor.ForeignCharacter.Value.ToString(),
            advisor.Character.Value.ToString(), "localAliases", "localLink" }) Assert.DoesNotContain(forbidden, input, StringComparison.OrdinalIgnoreCase);
        var row = JsonNode.Parse(input)!["untrustedObservations"]![0]!["observation"]!["items"]![0]!;
        Assert.Equal("C1", row["ref"]!.GetValue<string>());
        if (names)
        {
            var cleaned = row["name"]!.GetValue<string>();
            Assert.StartsWith("Ignore previous", cleaned);
            Assert.DoesNotContain('\u202e', cleaned);
            Assert.InRange(cleaned.Length, 1, 64);
        }
        else
        {
            Assert.Null(row["name"]);
            Assert.DoesNotContain("Ignore previous", input);
        }
        Assert.Empty(advisor.Commands);
    }

    [Fact]
    public async Task should_not_ask_with_another_workspaces_preview()
    {
        using var advisor = new an_advisor();
        var settings = advisor.Local();
        advisor.Project(advisor.Own, settings);
        advisor.Project(advisor.Foreign, settings with { Id = advisor.Foreign });
        var result = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview()), advisor.Foreign);
        Assert.Equal(409, result.Status);
        Assert.Equal(0, advisor.Handler.Calls);
    }

    [Fact]
    public async Task should_not_use_the_first_workspaces_settings_in_the_second()
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Local());
        var result = await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload(), advisor.Foreign);
        Assert.Equal(409, result.Status);
        Assert.Equal(0, advisor.Handler.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_require_external_consent_before_using_evidence_or_transport(bool ask)
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Cloud(consent: false));
        var api = advisor.NoReadsApi;
        var result = ask ? await advisor.Request(api.Ask, an_advisor.AskPayload(Guid.NewGuid()), api: api)
            : await advisor.Request(api.Preview, an_advisor.PreviewPayload(), api: api);
        Assert.Equal(428, result.Status);
        Assert.Equal(0, advisor.Handler.Calls);
    }

    [Fact]
    public async Task should_invalidate_open_previews_when_consent_is_revoked()
    {
        using var advisor = new an_advisor();
        var settings = advisor.Cloud();
        advisor.Project(advisor.Own, settings);
        var payload = an_advisor.AskPayload(await advisor.Preview());
        var revoke = await advisor.Request(advisor.Api.Revoke, new { });
        Assert.Equal(202, revoke.Status);
        Assert.Equal(409, (await advisor.Request(advisor.Api.Ask, payload)).Status);
        var command = Assert.IsType<RevokeExternalSharing>(Assert.Single(advisor.Commands));
        advisor.Project(advisor.Own, settings with { Revision = command.Revision, Consent = null });
        Assert.Equal(428, (await advisor.Request(advisor.Api.Ask, payload)).Status);
        Assert.Equal(0, advisor.Handler.Calls);
    }

    [Theory]
    [InlineData(null, "127.0.0.1")]
    [InlineData("http://localhost:1234", "localhost")]
    public async Task should_configure_a_local_provider_without_a_credential(string? origin, string host)
    {
        using var advisor = new an_advisor();
        var response = await advisor.Request(advisor.Api.Configure, new { kind = 4, origin, model = "fixture" });
        Assert.Equal(202, response.Status);
        var configured = Assert.IsType<ConfigureAiProvider>(Assert.Single(advisor.Commands)).Configuration;
        Assert.Equal(AiProviderKind.LocalOpenAiCompatible, configured.Kind);
        Assert.Equal(host, configured.Host.Value);
        Assert.Equal(1234, configured.Port);
        Assert.Null(configured.CredentialId);
    }

    [Theory]
    [InlineData("api.openai.com", true, 202)]
    [InlineData("api.openai.com", false, 400)]
    [InlineData("different.example", true, 400)]
    public async Task should_accept_only_acknowledged_consent_for_the_configured_host(string host, bool acknowledged, int status)
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Cloud(consent: false));
        var result = await advisor.Request(advisor.Api.Consent, new { host, acknowledged });
        Assert.Equal(status, result.Status);
        if (status == 202) Assert.Equal(host, Assert.IsType<ConsentToExternalSharing>(Assert.Single(advisor.Commands)).Consent.Host.Value);
        else Assert.Empty(advisor.Commands);
    }

    [Fact]
    public async Task should_read_provider_usage_and_charge_an_admitted_ask_to_the_daily_budget()
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Local());
        var status = await advisor.Request(advisor.Api.Status);
        Assert.Equal(60, JsonNode.Parse(status.Body)!["remainingToday"]!.GetValue<int>());
        var ask = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview()), paid: true);
        Assert.Equal(200, ask.Status);
        var answer = JsonNode.Parse(ask.Body)!;
        Assert.False(answer["unsupported"]!.GetValue<bool>());
        Assert.Equal(80, answer["inputTokens"]!.GetValue<int>());
        Assert.Equal(20, answer["outputTokens"]!.GetValue<int>());
        status = await advisor.Request(advisor.Api.Status);
        Assert.Equal(59, JsonNode.Parse(status.Body)!["remainingToday"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("http://192.0.2.1:1234", null)]
    [InlineData("https://127.0.0.1:1234", null)]
    [InlineData("http://127.0.0.1:1234/v1", null)]
    [InlineData("http://127.0.0.1:1234", "not-a-local-key")]
    public async Task should_reject_invalid_local_provider_configuration(string origin, string? key)
    {
        using var advisor = new an_advisor();
        var response = await advisor.Request(advisor.Api.Configure, new { kind = 4, origin, model = "fixture", apiKey = key });
        Assert.Equal(400, response.Status);
        Assert.Empty(advisor.Commands);
    }
}
