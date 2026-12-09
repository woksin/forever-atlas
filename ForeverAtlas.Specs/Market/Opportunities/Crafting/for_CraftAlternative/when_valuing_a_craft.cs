using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Crafting;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Opportunities.Crafting.for_CraftAlternative;

public class when_valuing_a_craft : Specification
{
    static readonly DateTimeOffset _now = new(2026, 4, 21, 14, 0, 0, TimeSpan.Zero);
    static readonly CraftMarket _market = new(new WorkspaceId(Guid.Parse("b940f7cf-51a3-4eed-8c43-90bdf67d0b4c")), MarketKey.For("EU", "Classic", "Horde"), "synthetic-v1");
    static readonly ScenarioTerms _terms = new(500, new(14_900, 0), new(500, 0, 0), 1, 1, false);

    [Fact]
    public async Task should_charge_net_owned_value_separately_from_cash_for_mr16()
    {
        var vector = ScenarioFixtures.Read().GetProperty("craftAlternative");
        var inputs = new CraftPlayerInputs(new Dictionary<int, FreeCraftStock> { [101] = new(1, 1, vector.GetProperty("ownedInputOpportunityCopper").GetInt64()) },
            new HashSet<int>(), new HashSet<int>(), new Dictionary<int, VerifiedVendorSupply>(), 0);
        var item = MarketItemId.For(_market.Key, 102);
        var book = Book(BookCoverage.Complete, item, _now,
            [new("buy-reagent", item, 1, vector.GetProperty("cashInputCopper").GetInt64(), false)]);
        var pricing = new CraftPricing(new BookHistory([book]), _market, _now, true);
        var materials = await pricing.Materials([new(102, "Purchased reagent", 1, "", null, null, null, 0, null, "")],
            new Dictionary<int, long> { [101] = 1 }, inputs, CancellationToken.None);

        var terms = _terms with { Prices = new(vector.GetProperty("targetCopper").GetInt64(), 0), Fees = new(vector.GetProperty("feeBasisPoints").GetInt32(), 0, 0) };
        var craft = CraftAlternative.PriceCraft(1, materials, inputs.CraftTimeAndCooldownOpportunityCopper, terms);
        var expected = vector.GetProperty("expected");
        craft.Status.ShouldEqual(OpportunityStatus.Available);
        var cost = craft.Cost!;
        cost.CashCopper.ShouldEqual(expected.GetProperty("cashCostCopper").GetInt64());
        cost.EconomicCopper.ShouldEqual(expected.GetProperty("economicCostCopper").GetInt64());
        var sold = craft.Scenario!.Valuation!.Outcomes.Single(row => row.Kind == ScenarioKind.AllAtTarget);
        sold.SaleNetCopper.ShouldEqual(expected.GetProperty("netRevenueCopper").GetInt64());
        sold.EconomicGainCopper.ShouldEqual(expected.GetProperty("economicGainIfSoldCopper").GetInt64());
    }

    [Theory]
    [InlineData("summary", (int)OpportunityStatus.Unknown, (int)OpportunityReason.DepthUnavailable)]
    [InlineData("short", (int)OpportunityStatus.Unknown, (int)OpportunityReason.InsufficientDepth)]
    [InlineData("ownership", (int)OpportunityStatus.Blocked, (int)OpportunityReason.OwnershipUnverified)]
    public async Task should_not_price_a_craft_without_full_executable_non_owned_depth(string evidence, int status, int reason)
    {
        var item = MarketItemId.For(_market.Key, 102);
        var earlier = Book(BookCoverage.Complete, item, _now.AddHours(-1), [new("older-depth", item, 8, 100, false)]);
        var current = evidence == "summary" ? Book(BookCoverage.SummaryOnly, item, _now, []) :
            Book(BookCoverage.Complete, item, _now, [new("current", item, 1, 100, evidence == "short" ? false : null)]);
        var pricing = new CraftPricing(new BookHistory([earlier, current]), _market, _now, true);
        var inputs = new CraftPlayerInputs(new Dictionary<int, FreeCraftStock>(), new HashSet<int>(), new HashSet<int>(), new Dictionary<int, VerifiedVendorSupply>(), 0);
        var materials = await pricing.Materials([new(102, "Reagent", 2, "", 5, 10, null, 0, null, "")],
            new Dictionary<int, long>(), inputs, CancellationToken.None);
        var craft = CraftAlternative.PriceCraft(1, materials, inputs.CraftTimeAndCooldownOpportunityCopper, _terms);

        craft.Status.ShouldEqual((OpportunityStatus)status);
        craft.Reason.ShouldEqual((OpportunityReason)reason);
        craft.Cost.ShouldBeNull();
        craft.Scenario.ShouldBeNull();
        craft.Materials.Single().Evidence.ShouldEqual(current.Evidence);
    }

    static OrderBookObservation Book(BookCoverage coverage, MarketItemId item, DateTimeOffset observed, AuctionLot[] lots)
    {
        var evidence = new BookEvidence("market-reset-fixture", observed.ToUnixTimeSeconds().ToString(), _market.GameBuild,
            observed, observed, observed.AddHours(6));
        return OrderBookObservation.Normalize(new(_market.Key, item, evidence, coverage,
            coverage == BookCoverage.SummaryOnly ? LotExecutionMode.Unknown : LotExecutionMode.WholeLotOnly,
            coverage != BookCoverage.SummaryOnly, null, lots,
            SummaryLowestUnitCopper: coverage == BookCoverage.SummaryOnly ? 5 : null,
            SummaryQuantity: coverage == BookCoverage.SummaryOnly ? 99 : null), _market.Key, item);
    }

    sealed class BookHistory(IReadOnlyList<OrderBookObservation> books) : IBookHistory
    {
        public Task<IReadOnlyList<OrderBookObservation>> ForItem(WorkspaceId workspace, MarketKey market, MarketItemId item, DateTimeOffset since, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<OrderBookObservation>>(books.Where(book => book.Item == item).ToArray());

        public Task<IReadOnlyList<MarketItemId>> ObservedItems(WorkspaceId workspace, MarketKey market, DateTimeOffset since, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MarketItemId>>([]);
    }
}
