using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Market.Opportunities.Ranking;
using ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;

namespace ForeverAtlas.Specs.Market.Opportunities.Ranking.for_PortfolioSelection;

public class when_offers_compete : Specification
{
    static readonly MarketKey _market = MarketKey.For("eu", "pvp", "horde");
    static readonly CharacterId _character = new(Guid.Parse("00000000-0000-0000-0000-000000000001"));

    [Theory]
    [InlineData("MR09")]
    [InlineData("MR12")]
    [InlineData("MR17")]
    [InlineData("MR18")]
    [InlineData("MR23")]
    [InlineData("MR35-depth")]
    [InlineData("MR35-demand")]
    [InlineData("MR38")]
    [InlineData("correlated-loss")]
    [InlineData("cooldown")]
    public void should_explain_why_an_offer_does_not_fit_the_portfolio(string id)
    {
        var fixture = ScenarioFixtures.Read();
        var craft = fixture.GetProperty("craftAlternative");
        var portfolio = fixture.GetProperty("portfolio");
        var vector = portfolio.GetProperty("cases").EnumerateArray().Single(row => row.GetProperty("id").GetString() == id);
        var ingredient = portfolio.GetProperty("reagentItem").GetInt32();
        var claim = new DepthUse(Item(ingredient), portfolio.GetProperty("lotId").GetString());
        var first = Offer("A", Item(1), craft.GetProperty("expected").GetProperty("cashCostCopper").GetInt64(),
            Metrics(craft.GetProperty("expected").GetProperty("economicGainIfSoldCopper").GetInt64(), 50)) with
        {
            Stock = [new(ingredient, 1)], Depth = [claim], Cooldowns = ["daily"]
        };
        var reserve = Flag(vector, "fullyReserved");
        var amount = vector.GetProperty("cashCopper");
        var second = Offer("B", Flag(vector, "sameOutput") ? first.Item : Item(2), amount.ValueKind == JsonValueKind.Null ? null : amount.GetInt64(),
            Metrics(1_000, vector.TryGetProperty("lossCopper", out var loss) ? loss.GetInt64() : 0)) with
        {
            Eligibility = vector.TryGetProperty("status", out var status) ? Enum.Parse<OpportunityStatus>(status.GetString()!) : OpportunityStatus.Available,
            Stock = Flag(vector, "usesReagent") ? [new(ingredient, 1)] : [],
            Depth = Flag(vector, "usesLot") ? [claim] : [],
            Cooldowns = Flag(vector, "usesCooldown") ? ["daily"] : []
        };
        var decisions = PortfolioSelection.Select(reserve ? [second] : [second, first], portfolio.GetProperty("sharedGoldCopper").GetInt64(),
            portfolio.GetProperty("sharedLossCapCopper").GetInt64(), (_, _) => reserve ? 0 : portfolio.GetProperty("freeReagentUnits").GetInt32(),
            (_, _) => true);

        decisions.Where(offer => offer.Selection.HasValue).Select(offer => offer.Offer.Id)
            .SequenceEqual(reserve ? Array.Empty<string>() : [first.Id]).ShouldBeTrue();
        decisions.Single(row => row.Offer.Id == "B").Exclusion.ShouldEqual(Enum.Parse<PortfolioExclusion>(vector.GetProperty("expected").GetString()!));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_break_ties_stably_and_recheck_character_and_speculative_caps(bool reverse)
    {
        var available = ScenarioFixtures.Read().GetProperty("budget").GetProperty("expected").GetProperty("availableCopper").GetInt64();
        var a = Offer("A", Item(1), 100, Metrics(1000)) with { Speculative = true };
        var b = a with { Id = "B", Item = Item(2) };
        var result = PortfolioSelection.Select(reverse ? [b, a] : [a, b], available, available, (_, _) => 0,
            (_, pending) => pending is { MarketCopper: 0, CharacterCopper: 0, SpeculativeCopper: 0 });

        result.Select(decision => decision.Offer.Id).SequenceEqual(["A", "B"]).ShouldBeTrue();
        result.Where(decision => decision.Selection.HasValue).Select(decision => decision.Offer.Id).Single().ShouldEqual("A");
        result[1].Exclusion.ShouldEqual(PortfolioExclusion.PortfolioGates);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_only_prune_an_alternative_when_known_tradeoffs_are_comparable(bool timeUnknown)
    {
        var craft = ScenarioFixtures.Read().GetProperty("craftAlternative").GetProperty("expected");
        var amount = craft.GetProperty("cashCostCopper").GetInt64();
        var gain = craft.GetProperty("economicGainIfSoldCopper").GetInt64();
        var quick = Offer("A", Item(1), amount, Metrics(gain) with { ActiveHours = 1, CashRecoveryHours = 2 });
        var other = quick with { Id = "B", Metrics = Metrics(gain - 1) with { ActiveHours = timeUnknown ? null : 1, CashRecoveryHours = 2 } };
        var result = PortfolioSelection.Select([other, quick], amount, 0, (_, _) => 0, (_, _) => true);

        result.Single(row => row.Selection == 1).Offer.Id.ShouldEqual("A");
        result.Single(row => row.Offer.Id == "B").Exclusion.ShouldEqual(timeUnknown ? PortfolioExclusion.AlternativeSelected : PortfolioExclusion.Dominated);
    }

    [Fact]
    public void should_prefer_no_action_when_the_base_gain_does_not_pay_for_the_downside()
    {
        var vector = ScenarioFixtures.Read().GetProperty("scenario");
        var cases = vector.GetProperty("cases").EnumerateArray().ToArray();
        var scenario = new PositionEvaluation(vector.GetProperty("acquisitionCopper").GetInt64(), OpportunityReason.None, new(
            [Outcome("MR03", ScenarioKind.Collapse), Outcome("MR04", ScenarioKind.Base), Outcome("optimistic", ScenarioKind.Optimistic)], null, null));
        var metrics = RankingMetrics.From(scenario, 1)!;
        var offer = Offer("price-gap", Item(1), scenario.CashRequiredCopper, metrics);
        var result = PortfolioSelection.Select([offer], 1_000_000, 1_000_000, (_, _) => 0, (_, _) => true).Single();

        metrics.Score.ShouldEqual(-17_590m);
        result.Exclusion.ShouldEqual(PortfolioExclusion.NonPositive);
        result.Selection.ShouldBeNull();

        ScenarioOutcome Outcome(string id, ScenarioKind kind)
        {
            var row = cases.Single(entry => entry.GetProperty("id").GetString() == id);
            var expected = row.GetProperty("expected");
            var sold = row.GetProperty("targetUnits").GetInt64();
            return new(kind, sold, vector.GetProperty("quantity").GetInt64() - sold, expected.GetProperty("saleNetCopper").GetInt64(), 0,
                expected.GetProperty("residualCopper").GetInt64(), expected.GetProperty("cashDeltaCopper").GetInt64(),
                expected.GetProperty("economicGainCopper").GetInt64());
        }
    }

    static PortfolioOffer Offer(string id, MarketItemId item, long? cash, RankingMetrics metrics) =>
        new(id, item, _character, false, cash, metrics, OpportunityStatus.Available, [], [], []);

    static RankingMetrics Metrics(long gain, long loss = 0) => new(gain, -loss, gain, gain, 0, null, null, 1);

    static MarketItemId Item(int item) => MarketItemId.For(_market, item);

    static bool Flag(JsonElement vector, string property) => vector.TryGetProperty(property, out var value) && value.GetBoolean();
}
