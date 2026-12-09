// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Checklist;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Opportunities;

public class when_exporting_an_opportunity_checklist_line : Specification
{
    static readonly DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly MarketKey _market = MarketKey.For("eu", "classic", "example");
    static readonly JsonSerializerOptions _wire = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("forever-atlas-addon", true)]
    [InlineData("external-feed", false)]
    public void should_keep_the_units_but_only_disclose_the_exact_price_for_exportable_evidence(string additionalSource, bool includePrice)
    {
        var candidate = Candidate(AuctionatorScanProvider.Id, additionalSource);
        var plan = Plan(candidate);
        var line = OpportunityChecklist.LineFor(plan, candidate, _market, _now, _now.AddHours(6).ToUnixTimeSeconds())!;
        var exported = JsonSerializer.SerializeToElement(line, _wire);

        line.PlanId.ShouldEqual(plan.Id.Value);
        line.ItemId.ShouldEqual(123);
        line.Units.ShouldEqual(3L);
        line.ExpiresAt.ShouldEqual(plan.ValidUntil.ToUnixTimeSeconds());
        line.EvidenceAgeBand.ShouldEqual("under-day");
        exported.TryGetProperty("maxUnitPrice", out var price).ShouldEqual(includePrice);
        if (includePrice)
        {
            price.GetProperty("totalCopper").GetInt64().ShouldEqual(200L);
            price.GetProperty("units").GetInt64().ShouldEqual(3L);
        }
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("expired")]
    [InlineData("missing-evidence")]
    [InlineData("different-version")]
    [InlineData("different-snapshot")]
    [InlineData("fixture")]
    [InlineData("fixture-evidence")]
    public void should_omit_a_plan_without_a_current_verified_acquisition(string problem)
    {
        var candidate = problem == "fixture-evidence" ? Candidate(AuctionatorScanProvider.Id, "market-reset-fixture") : Candidate(AuctionatorScanProvider.Id);
        var plan = Plan(candidate);
        var (verified, row, now) = problem switch
        {
            "closed" => (plan with { State = OpportunityPlanState.Completed }, candidate, _now),
            "expired" => (plan, candidate, plan.ValidUntil),
            "missing-evidence" => (plan with { Evidence = null }, candidate, _now),
            "different-version" => (plan, candidate with { Version = Guid.NewGuid().ToString("D") }, _now),
            "different-snapshot" => (plan, candidate with { Evidence = candidate.Evidence with { SnapshotIds = ["later"] } }, _now),
            "fixture" => (plan, candidate with { IsFixture = true }, _now),
            _ => (plan, candidate, _now),
        };

        OpportunityChecklist.LineFor(verified, row, _market, now, now.AddHours(6).ToUnixTimeSeconds()).ShouldBeNull();
    }

    static OpportunityCandidate Candidate(params string[] sources)
    {
        WorkspaceId workspace = new(Guid.NewGuid());
        var item = MarketItemId.For(_market, 123);
        var ask = new CandidateAsk("200", 3, null);
        var evidence = new CandidateEvidence(sources[0], "latest", "build", "Complete", _now.AddMinutes(-30), _now.AddMinutes(-29),
            _now.AddHours(1), sources, ["earlier", "latest"], _now.AddHours(-2), false);
        return new($"{item.Value:D}~PriceGapScenario", Guid.NewGuid().ToString("D"), workspace, _market, item, "PriceGapScenario",
            "Available", "StaticBook", _now.AddMinutes(-15), "generic-v1", false, evidence, ask, null, null, null, null, 2, false,
            new("200", 3, 1, ask, ask, null, null, null)) { ItemNumber = 123 };
    }

    static OpportunityPlans Plan(OpportunityCandidate candidate) => new(OpportunityPlanId.For(candidate.WorkspaceId, candidate.Id),
        candidate.WorkspaceId, candidate.Id, new(candidate.MarketKey, candidate.Strategy, candidate.ItemNumber, candidate.ModelVersion, candidate.EvaluatedAt),
        OpportunityPlanEvidence.From(candidate), candidate.Evidence.ValidUntil, [new(123, 7)], 1000L, _now.AddMinutes(-14),
        OpportunityPlanState.Saved, false);
}
