using ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway.given;
using System.Text.Json.Nodes;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Providers;
using ForeverAtlas.Advisor.Providers.Consent;
using ForeverAtlas.Advisor.Providers.Removal;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using Grpc.Core;
using Microsoft.AspNetCore.Http;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_using_the_advisor_gateway
{
    [Theory]
    [InlineData("GET", "2")]
    [InlineData("POST", "")]
    public async Task should_offer_a_retry_hint_only_on_reads_when_workspace_storage_is_provisioning(string method, string retryAfter)
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Local());
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        var exception = new RpcException(new Status(StatusCode.Unknown,
            "Exception was thrown by handler. InvalidOperationException: Read-model storage is not available."));

        var result = await advisor.Api.Run(advisor.Own, context, (_, _, _) => Task.FromException<IResult>(exception));

        (((IStatusCodeHttpResult)result).StatusCode, context.Response.Headers.RetryAfter.ToString())
            .ShouldEqual(((int?)StatusCodes.Status503ServiceUnavailable, retryAfter));
    }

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
        var preview = await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload(names));
        Assert.Equal(200, preview.Status);
        var reviewed = JsonNode.Parse(preview.Body)!;
        var response = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(reviewed["id"]!.GetValue<Guid>()));
        Assert.Equal(200, response.Status);
        Assert.Null(advisor.Handler.Bearer);
        Assert.Equal("http://127.0.0.1:1234/v1/chat/completions", advisor.Handler.Destination!.AbsoluteUri);
        var request = JsonNode.Parse(advisor.Handler.Body!)!;
        var messages = request["messages"]!.AsArray();
        Assert.DoesNotContain("Ignore previous", messages[0]!["content"]!.GetValue<string>());
        var input = messages[1]!["content"]!.GetValue<string>();
        Assert.Equal(reviewed["providerInput"]!.GetValue<string>(), input);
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

    [Theory]
    [InlineData(false, 12)]
    [InlineData(true, 6)]
    public async Task should_rate_limit_one_workspace_without_exhausting_the_other(bool paid, int burst)
    {
        using var advisor = new an_advisor();
        var settings = advisor.Local();
        advisor.Project(advisor.Own, settings);
        advisor.Project(advisor.Foreign, settings with { Id = advisor.Foreign });
        async Task<int> Request(ForeverAtlas.Workspaces.WorkspaceId workspace)
        {
            var preview = await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload(), workspace);
            if (!paid) return preview.Status;
            Assert.Equal(200, preview.Status);
            var id = JsonNode.Parse(preview.Body)!["id"]!.GetValue<Guid>();
            return (await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(id), workspace)).Status;
        }

        for (var call = 0; call < burst; call++) Assert.Equal(200, await Request(advisor.Own));
        Assert.Equal(429, await Request(advisor.Own));
        Assert.Equal(200, await Request(advisor.Foreign));
        Assert.Equal(paid ? burst + 1 : 0, advisor.Handler.Calls);
    }

    [Fact]
    public async Task should_not_evict_another_workspaces_preview_at_capacity()
    {
        using var advisor = new an_advisor();
        var settings = advisor.Local();
        advisor.Project(advisor.Own, settings);
        advisor.Project(advisor.Foreign, settings with { Id = advisor.Foreign });
        var reviewed = await advisor.Preview();
        for (var call = 1; call < 12; call++) await advisor.Preview();
        for (var call = 0; call < 5; call++)
            Assert.Equal(200, (await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload(), advisor.Foreign)).Status);

        Assert.Equal(200, (await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(reviewed))).Status);
    }

    [Fact]
    public async Task should_not_use_another_workspaces_provider_configuration()
    {
        using var advisor = new an_advisor();
        var foreignSettings = advisor.Local() with { Id = advisor.Foreign };
        advisor.Project(advisor.Own, foreignSettings);
        advisor.Project(advisor.Foreign, foreignSettings);

        Assert.Equal(404, (await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload())).Status);
        Assert.Equal(200, (await advisor.Request(advisor.Api.Preview, an_advisor.PreviewPayload(), advisor.Foreign)).Status);
        Assert.Equal(0, advisor.Handler.Calls);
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
    [InlineData("matches", 202)]
    [InlineData("unacknowledged", 400)]
    [InlineData("host", 409)]
    [InlineData("kind", 409)]
    [InlineData("revision", 409)]
    [InlineData("missing-revision", 409)]
    public async Task should_accept_consent_only_for_the_acknowledged_configuration(string change, int expectedStatus)
    {
        using var advisor = new an_advisor();
        var settings = advisor.Cloud(consent: false);
        advisor.Project(advisor.Own, settings);
        var status = await advisor.Request(advisor.Api.Status);
        var displayed = JsonNode.Parse(status.Body)!;
        var provider = displayed["provider"]!;
        var request = new
        {
            kind = change == "kind" ? (int)AiProviderKind.Anthropic : provider["kind"]!.GetValue<int>(),
            host = change == "host" ? "different.example" : provider["host"]!.GetValue<string>(),
            configurationRevision = change == "missing-revision" ? (Guid?)null : displayed["configurationRevision"]!.GetValue<Guid>(),
            acknowledged = change != "unacknowledged"
        };
        if (change == "revision") advisor.Project(advisor.Own, settings with { Revision = Guid.NewGuid(), Model = new("updated-model") });
        var result = await advisor.Request(advisor.Api.Consent, request);
        Assert.Equal(expectedStatus, result.Status);
        if (expectedStatus == 202)
        {
            var consent = Assert.IsType<ConsentToExternalSharing>(Assert.Single(advisor.Commands)).Consent;
            Assert.Equal(settings.Kind!.Value, consent.Kind);
            Assert.Equal(settings.Host, consent.Host);
        }
        else Assert.Empty(advisor.Commands);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_stop_an_in_flight_send_and_invalidate_previews_even_if_the_stop_request_disconnects(bool disable)
    {
        using var advisor = new an_advisor();
        var settings = advisor.Cloud(advisor.Credentials.Store(an_advisor.KeyCanary));
        advisor.Project(advisor.Own, settings);
        var activePreview = await advisor.Preview();
        var pendingPreview = await advisor.Preview();
        advisor.Handler.Pause = true;
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var ask = advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(activePreview), requestAborted: cleanup.Token);
        await advisor.Handler.Started.Task.WaitAsync(cleanup.Token);

        Func<WorkspaceToolScope, AiProviderSettings?, HttpContext, Task<IResult>> stop = disable ? advisor.Api.Disable : advisor.Api.Revoke;
        var refused = await advisor.Request(stop, new { }, origin: "https://foreign.example");
        Assert.Equal(403, refused.Status);
        Assert.False(advisor.Handler.Cancelled.Task.IsCompleted);

        var response = await advisor.Request(stop, new { }, requestAborted: new CancellationToken(canceled: true));
        Assert.Equal(202, response.Status);
        await advisor.Handler.Cancelled.Task.WaitAsync(cleanup.Token);
        Assert.Equal(409, (await ask.WaitAsync(cleanup.Token)).Status);
        Assert.Equal(409, (await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(pendingPreview))).Status);
        Assert.Equal(1, advisor.Handler.Calls);
        var command = Assert.Single(advisor.Commands);
        if (disable) Assert.IsType<RemoveAiProvider>(command);
        else Assert.IsType<RevokeExternalSharing>(command);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_charge_the_daily_budget_even_if_an_admitted_ask_fails(bool transportFails)
    {
        using var advisor = new an_advisor();
        advisor.Project(advisor.Own, advisor.Local());
        var status = await advisor.Request(advisor.Api.Status);
        Assert.Equal(60, JsonNode.Parse(status.Body)!["remainingToday"]!.GetValue<int>());
        advisor.Handler.Fail = transportFails;
        var ask = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview()));
        Assert.Equal(transportFails ? 503 : 200, ask.Status);
        if (!transportFails)
        {
            var answer = JsonNode.Parse(ask.Body)!;
            Assert.False(answer["unsupported"]!.GetValue<bool>());
            Assert.Equal(80, answer["inputTokens"]!.GetValue<int>());
            Assert.Equal(20, answer["outputTokens"]!.GetValue<int>());
        }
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
