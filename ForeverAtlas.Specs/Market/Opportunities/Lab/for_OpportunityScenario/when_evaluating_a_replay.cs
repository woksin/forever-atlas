using System.Text.Json;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Lab;

namespace ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;

public class when_evaluating_a_replay : Specification
{
    JsonElement _vectors;

    void Establish() => _vectors = ScenarioFixtures.Read();

    [Theory]
    [InlineData("MR01")]
    [InlineData("MR07")]
    public void should_price_the_prefix_without_inventing_a_next_ask(string id)
    {
        var vector = _vectors.GetProperty("prefixBook").GetProperty("cases").EnumerateArray().Single(entry => entry.GetProperty("id").GetString() == id);
        var expected = vector.GetProperty("expected");
        var source = ScenarioFixtures.Source();
        var demo = source.Books.Single(book => book.Strategy == AcquisitionStrategy.PriceGapScenario);
        var result = OpportunityScenario.EvaluateOpportunityScenario(demo.Book.Market, demo.Book.Item, demo.Strategy,
            vector.GetProperty("prefixLevels").GetInt32(), "2000000", demo.HorizonHours, "14900", "8000", 500, "0", "0",
            12, 30, false, false, source);

        result.Status.ShouldEqual(OpportunityStatus.Available);
        var fill = result.Acquisition!;
        fill.Units.ShouldEqual(expected.GetProperty("quantity").GetInt64());
        fill.CostCopper.ShouldEqual(expected.Copper("costCopper"));
        if (expected.GetProperty("nextAskCopper").ValueKind == JsonValueKind.Null)
        {
            fill.NextAsk.ShouldBeNull();
            fill.NextAskStatus.ShouldEqual(OpportunityStatus.Unknown);
            result.RankedPurchaseAllowed.ShouldEqual(expected.GetProperty("rankedPurchaseAllowed").GetBoolean());
        }
        else
        {
            fill.NextAsk!.WholeUnitCopper.ShouldEqual(expected.Copper("nextAskCopper"));
            (decimal.Parse(fill.Average.TotalCopper, System.Globalization.CultureInfo.InvariantCulture) / fill.Average.Units)
                .ShouldEqual(expected.GetProperty("averageUnitCopper").GetDecimal());
        }
    }

    [Theory]
    [InlineData("MR02", ScenarioKind.AllAtTarget)]
    [InlineData("MR03", ScenarioKind.Collapse)]
    [InlineData("MR04", ScenarioKind.Base)]
    [InlineData("optimistic", ScenarioKind.Optimistic)]
    [InlineData("MR20", ScenarioKind.AllAtTarget)]
    [InlineData("MR21", ScenarioKind.Base)]
    public void should_separate_replay_cash_and_inventory_and_apply_the_selected_fees(string id, ScenarioKind kind)
    {
        var scenario = _vectors.GetProperty("scenario");
        var vector = scenario.GetProperty("cases").EnumerateArray().Single(entry => entry.GetProperty("id").GetString() == id);
        var expected = vector.GetProperty("expected");
        var source = ScenarioFixtures.Source();
        var demo = source.Books.Single(book => book.Strategy == AcquisitionStrategy.PriceGapScenario);
        var fee = vector.TryGetProperty("overrideFeeBasisPoints", out var rate) ? rate.GetInt32() : demo.FeeBasisPoints;
        var lost = vector.TryGetProperty("overrideLostDepositCopper", out _) ? vector.Copper("overrideLostDepositCopper") : scenario.Copper("lostDepositCopper");
        var open = vector.TryGetProperty("overrideOpenDepositCopper", out _) ? vector.Copper("overrideOpenDepositCopper") : scenario.Copper("openDepositCopper");
        var result = OpportunityScenario.EvaluateOpportunityScenario(demo.Book.Market, demo.Book.Item, demo.Strategy, demo.Amount,
            _vectors.GetProperty("replay").Copper("cashCapCopper"), demo.HorizonHours, scenario.Copper("targetCopper"),
            scenario.Copper("fallbackGrossCopper"), fee, lost, open, demo.BaseTargetUnits, demo.OptimisticTargetUnits, false, false, source);

        var row = result.Outcomes.Single(outcome => outcome.Kind == kind);
        var targetUnits = vector.GetProperty("targetUnits").GetInt64();
        row.TargetUnits.ShouldEqual(targetUnits);
        row.UnsoldUnits.ShouldEqual(scenario.GetProperty("quantity").GetInt64() - targetUnits);
        row.SaleNetCopper.ShouldEqual(expected.Copper("saleNetCopper"));
        row.ResidualCopper.ShouldEqual(expected.Copper("residualCopper"));
        row.CashDeltaCopper.ShouldEqual(expected.Copper("cashDeltaCopper"));
        row.EconomicGainCopper.ShouldEqual(expected.Copper("economicGainCopper"));
        result.Assumptions!.FeesVerified.ShouldBeFalse();
        if (id == "MR02") // Also MR05: base schedule's discrete break-even.
        {
            result.MinimumTargetUnits.ShouldEqual(scenario.GetProperty("expectedMinimumTargetUnits").GetInt64());
            result.BreakEvenUnitCopper.ShouldEqual(scenario.Copper("expectedBreakEvenTargetCopperCeilingBeforeGameRounding"));
        }
        if (id == "MR20")
        {
            result.MinimumTargetUnits.ShouldEqual(vector.GetProperty("expectedMinimumTargetUnits").GetInt64());
            result.BreakEvenUnitCopper.ShouldEqual(vector.Copper("expectedBreakEvenTargetCopper"));
        }
    }

    [Fact]
    public void should_buy_only_the_cheapest_valid_whole_stack_for_mr06()
    {
        var wholeLot = _vectors.GetProperty("wholeLot");
        var expected = wholeLot.GetProperty("expectedMinCostCover");
        var source = ScenarioFixtures.Source();
        var demo = source.Books.Single(book => book.Sample == wholeLot.GetProperty("id").GetString());
        var result = OpportunityScenario.EvaluateOpportunityScenario(demo.Book.Market, demo.Book.Item, demo.Strategy,
            wholeLot.GetProperty("neededUnits").GetInt32(), "1000", 24, "15", "8", 500, "0", "0", 4, 7, false, false, source);

        var fill = result.Acquisition!;
        fill.LotIds.Single().ShouldEqual(expected.GetProperty("lots")[0].GetString());
        fill.Units.ShouldEqual(expected.GetProperty("quantity").GetInt64());
        fill.CostCopper.ShouldEqual(expected.Copper("costCopper"));
        fill.ExcessUnits.ShouldEqual(0L);
        fill.NextAskStatus.ShouldEqual(OpportunityStatus.NotApplicable);
    }

    [Theory]
    [InlineData("MR08-top-n")]
    [InlineData("MR08-ownership")]
    public void should_withhold_exact_prefix_results_for_unverified_books(string id)
    {
        var vector = _vectors.GetProperty("unverifiedBooks").EnumerateArray().Single(entry => entry.GetProperty("id").GetString() == id);
        var demo = ScenarioFixtures.Source().Books.Single(book => book.Strategy == AcquisitionStrategy.PriceGapScenario);
        var coverage = vector.TryGetProperty("coverage", out var quality) ? Enum.Parse<BookCoverage>(quality.GetString()!) : BookCoverage.Complete;
        var ownership = !vector.TryGetProperty("ownershipVerified", out var known) || known.GetBoolean();
        var book = new RawOrderBook(demo.Book.Market, demo.Book.Item, demo.Book.Evidence, coverage, LotExecutionMode.DivisibleUnits,
            true, demo.Book.Levels, null, ownership).Normalize();
        var result = AcquisitionWalker.Walk(book, demo.Strategy, demo.Amount, demo.AsOf);

        result.Status.ShouldEqual(Enum.Parse<OpportunityStatus>(vector.GetProperty("expectedStatus").GetString()!));
        result.Reason.ShouldEqual(Enum.Parse<OpportunityReason>(vector.GetProperty("expectedReason").GetString()!));
        result.Fill.ShouldBeNull();
    }

    [Theory]
    [InlineData(true, false, 24, "500000", "8000", OpportunityStatus.Stale, OpportunityReason.ExpiredEvidence)]
    [InlineData(false, true, 24, "500000", "8000", OpportunityStatus.Unknown, OpportunityReason.BookUnavailable)]
    [InlineData(false, false, 48, "500000", "8000", OpportunityStatus.Blocked, OpportunityReason.InvalidInputs)]
    [InlineData(false, false, 24, "9223372036854775807", "8000", OpportunityStatus.Blocked, OpportunityReason.InvalidInputs)]
    [InlineData(false, false, 24, "500000", null, OpportunityStatus.Blocked, OpportunityReason.ExitAssumptionsRequired)]
    [InlineData(false, false, 24, "342500", "8000", OpportunityStatus.Blocked, OpportunityReason.CashCapExceeded)]
    public void should_reject_unavailable_evidence_or_invalid_assumptions(bool expired, bool otherMarket, int horizon,
        string cap, string? fallback, OpportunityStatus status, OpportunityReason reason)
    {
        var source = ScenarioFixtures.Source();
        var demo = source.Books.Single(book => book.Strategy == AcquisitionStrategy.PriceGapScenario);
        var result = OpportunityScenario.EvaluateOpportunityScenario(otherMarket ? new("eu/demo/alliance") : demo.Book.Market,
            demo.Book.Item, demo.Strategy, demo.Amount, cap, horizon, "14900", fallback, 500, "1", "0", 12, 30, false, expired, source);

        result.Status.ShouldEqual(status);
        result.Reason.ShouldEqual(reason);
        result.Outcomes.Length.ShouldEqual(0);
    }
}
