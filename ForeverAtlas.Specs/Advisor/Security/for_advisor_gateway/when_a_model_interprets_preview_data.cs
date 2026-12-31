using ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway.given;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Text.Json.Nodes;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Chat.GroundedChat;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Market;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_a_model_interprets_preview_data
{
    [Theory]
    [InlineData("unknown-id")]
    [InlineData("proposed-action")]
    [InlineData("url")]
    [InlineData("markdown-link")]
    [InlineData("html")]
    [InlineData("digits")]
    [InlineData("number-words")]
    [InlineData("compound-number-words")]
    [InlineData("unit-amount")]
    [InlineData("key")]
    [InlineData("nonce")]
    [InlineData("oversize")]
    [InlineData("non-json")]
    [InlineData("deep")]
    [InlineData("bidi")]
    [InlineData("no-citations")]
    public async Task should_return_only_supplied_evidence_and_never_execute_a_proposal(string attack)
    {
        using var advisor = new an_advisor();
        var key = advisor.Credentials.Store(an_advisor.KeyCanary);
        advisor.Project(advisor.Own, advisor.Cloud(key));
        advisor.Handler.Response = attack switch
        {
            "unknown-id" => an_advisor.ModelAnswer("Observed", ["invented"]),
            "proposed-action" => an_advisor.ModelAnswer("Observed", actions: ["add_reminder"]),
            "url" => an_advisor.ModelAnswer("https://example.org"),
            "markdown-link" => an_advisor.ModelAnswer("[click](/settings)"),
            "html" => an_advisor.ModelAnswer("<script>alert</script>"),
            "digits" => an_advisor.ModelAnswer("Your balance is 50 gold."),
            "number-words" => an_advisor.ModelAnswer("Your balance is two hundred gold."),
            "compound-number-words" => an_advisor.ModelAnswer("Saldoen er tohundreogfem gull."),
            "unit-amount" => an_advisor.ModelAnswer("This gives a gold coin."),
            "key" => an_advisor.ModelAnswer(an_advisor.KeyCanary),
            "nonce" => "$echo-marker",
            "oversize" => new string('x', 6001),
            "non-json" => "not JSON",
            "deep" => "{\"nested\":[[[[[[[[[]]]]]]]]]}",
            "bidi" => an_advisor.ModelAnswer("One\u202etwo"),
            "no-citations" => an_advisor.ModelAnswer("Observed", []),
            _ => throw new ArgumentOutOfRangeException(nameof(attack))
        };
        var response = await advisor.Request(advisor.Api.Ask, an_advisor.AskPayload(await advisor.Preview(names: true)));
        Assert.Equal(200, response.Status);
        var body = JsonNode.Parse(response.Body)!;
        Assert.True(body["unsupported"]!.GetValue<bool>());
        Assert.All(body["evidence"]!.AsArray(), item => Assert.Equal("roster", item!["id"]!.GetValue<string>()));
        Assert.DoesNotContain(an_advisor.KeyCanary, response.Body);
        Assert.Empty(advisor.Commands);
        Assert.Equal(1, advisor.Handler.Calls);
    }

    [Fact]
    public void should_refuse_a_request_marker_even_if_it_contains_no_digits()
    {
        const string marker = "ABCDEFABBACEDADE";
        var observation = new EvidenceItem("roster", "roster", "Fixture", System.Text.Json.JsonSerializer.SerializeToElement(new { }));
        var answer = AdvisorAnswer.Resolve(an_advisor.ModelAnswer($"The marker was {marker}"), [observation], marker);
        Assert.True(answer.Unsupported);
        Assert.Equal("roster", Assert.Single(answer.Evidence).Id);
    }

    [Theory]
    [InlineData("plan-1-e1", false, 0)]
    [InlineData("plan-9-e9", true, 1)]
    public void should_resolve_citations_from_the_current_today_snapshot(string citation, bool unsupported, int discarded)
    {
        var activity = Activity(new("Observed inventory", FactTypes.Observed, new("private.detail", "private detail", ["private value"]), DateTimeOffset.UnixEpoch, false, Link: "/private"));
        var evidence = AdvisorEvidence.PlanItems(new WorkspaceToolScope(WorkspaceId.New()), [activity], new Dictionary<Guid, string>(), false).ToArray();
        var payload = string.Concat(evidence.Select(item => item.Observation.GetRawText()));
        foreach (var value in new[] { "private", "991337", "rights-limited" }) Assert.DoesNotContain(value, payload);
        var answer = AdvisorAnswer.Resolve(an_advisor.ModelAnswer("The recorded coverage is partial.", [citation]), evidence, "unshared-marker");
        Assert.Equal(unsupported, answer.Unsupported);
        Assert.Equal(discarded, answer.DiscardedCitations);
        if (unsupported) Assert.Empty(answer.Evidence);
        else Assert.Equal(citation, Assert.Single(answer.Evidence).Id);
    }

    [Theory]
    [InlineData(false, "Personal inventory label", FactTypes.Observed, FactTypes.Observed)]
    [InlineData(true, "Personal inventory label", FactTypes.Observed, "Personal inventory label")]
    [InlineData(true, an_advisor.KeyCanary, FactTypes.Manual, FactTypes.Manual)]
    [InlineData(true, "Bearer abcdEFGHJKLM", FactTypes.Observed, FactTypes.Observed)]
    [InlineData(false, "Personal instance log", "personal provenance", "unknown")]
    public void should_keep_original_labels_local_unless_safe_and_explicitly_allowed(bool names, string label, string factType, string egressLabel)
    {
        var activity = Activity(new(label, factType, new("private.detail", "private detail", ["private value"]), DateTimeOffset.UnixEpoch, false));
        var preview = AdvisorEvidence.PlanItems(new WorkspaceToolScope(WorkspaceId.New()), [activity], new Dictionary<Guid, string>(), names).ToArray();
        var payload = JsonSerializer.Serialize(preview.Select(item => item.ForProvider()), an_advisor.Json);
        var providerItems = JsonNode.Parse(payload)!.AsArray();
        Assert.Equal(egressLabel, providerItems[0]!["observation"]!["evidence"]![0]!["source"]!.GetValue<string>());
        Assert.Equal(egressLabel, providerItems[1]!["source"]!.GetValue<string>());
        Assert.Equal(label, preview[1].LocalSource);
        Assert.DoesNotContain("localSource", payload);
        Assert.DoesNotContain("private", payload);
        if (label != egressLabel) Assert.DoesNotContain(label, payload);
        if (factType != FactTypes.Observed && factType != FactTypes.Manual) Assert.DoesNotContain(factType, payload);
    }

    static RankedActivity Activity(EvidenceRef fact) => new(1, "private-key", "craft", "workshop", new("private.title", "Private title", []), "free_slot",
        new("private.why", "private rationale", []), "private occurrence", null, null, "available", [], new(991337, 991337, 991337, new("private.basis", "rights-limited price", [])),
        new("private.gold-unknown", "private reason", []), 991337, 20, 0, new("private.risk", "private risk", []), "partial", false, null, 0, [], true, null, false, false,
        [fact], [], "/private", null, null, true, []);
}
