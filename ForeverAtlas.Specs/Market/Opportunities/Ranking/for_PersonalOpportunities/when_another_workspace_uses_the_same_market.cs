using System.Net;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Backtesting;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Crafting;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Ranking;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

using ForeverAtlas.Specs.Infrastructure;

namespace ForeverAtlas.Specs.Market.Opportunities.Ranking.for_PersonalOpportunities;

public class when_another_workspace_uses_the_same_market : Specification
{
    [Fact]
    public async Task should_return_only_the_selected_workspaces_character_and_gold_after_the_liquid_reserve()
    {
        var directory = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            await CompareWorkspaces(Path.Combine(directory.FullName, "market.db"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }

    static async Task CompareWorkspaces(string database)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Market"] = $"Data Source={database}"
        }).Build();
        var models = new InMemoryReadModels();
        var analytics = new MarketAnalyticsStore(config);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero));
        var now = clock.GetUtcNow();
        var market = MarketKey.For("eu", "pvp", "horde");
        var item = MarketItemId.For(market, 414);
        var owner = Character(WorkspaceId.New(), "Owner", 10_000, now);
        var other = Character(WorkspaceId.New(), "Other", 90_000, now);
        foreach (var character in new[] { owner, other })
        {
            models.SetInstance<WorkspaceContents>(character.WorkspaceId.Value, new(character.WorkspaceId, false, [character.Id.Value], []));
            models.SetInstance<GoalTree>(character.WorkspaceId.Value, new(character.WorkspaceId, [], false));
        }
        models.SetRows(owner, other);
        models.SetRows(new WorkspaceItemScan(WorkspaceScanItemId.For(owner.WorkspaceId, market, 414), owner.WorkspaceId, market, 414, []));
        var book = new RawOrderBook(market, item, new(AuctionatorScanProvider.Id, "own-scan", "unknown", now, now, now.AddHours(1)),
            BookCoverage.SummaryOnly, LotExecutionMode.Unknown, false, null, null, SummaryLowestUnitCopper: 20).Normalize();
        var history = new ObservedBook(owner.WorkspaceId, market, item, book);
        var feature = new MarketFeatureSnapshot(owner.WorkspaceId, market, item, now, null, 1, 1, true, MarketRegime.Unknown,
            20, null, null, null, new([book.Evidence.Source], [book.Evidence.SnapshotId], now, now));
        var features = new ObservedMarket(feature);
        var fixtures = new OpportunityFixtureSource(config);
        var backtests = new OpportunityBacktests(analytics, fixtures, new BacktestStore(analytics));
        var generic = new GenericOpportunities(analytics, new CandidateStore(analytics, clock), features, history, fixtures, models, clock, backtests);
        var evaluation = new PersonalEvaluation(history, fixtures, new CraftAlternative(history, models, clock, []));
        var reader = new PersonalOpportunityReader(generic, evaluation, models, Substitute.For<IItemPriceLookup>(), clock);
        var http = new DefaultHttpContext();
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = IPAddress.Loopback;
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("localhost");

        var page = await PersonalOpportunityPage.PersonalOpportunities(owner.WorkspaceId, market, reader,
            new HttpContextAccessor { HttpContext = http }, CancellationToken.None);

        page.Rows.Select(row => row.CharacterId).Distinct().Single().ShouldEqual(owner.Id);
        page.SpendableCopper.ShouldEqual("6500");
    }

    sealed class ObservedBook(WorkspaceId owner, MarketKey market, MarketItemId item, OrderBookObservation book) : IBookHistory
    {
        public Task<IReadOnlyList<OrderBookObservation>> ForItem(WorkspaceId workspace, MarketKey requestedMarket, MarketItemId requestedItem, DateTimeOffset since,
            CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<OrderBookObservation>>(
                workspace == owner && requestedMarket == market && requestedItem == item ? [book] : []);

        public Task<IReadOnlyList<MarketItemId>> ObservedItems(WorkspaceId workspace, MarketKey requestedMarket, DateTimeOffset since,
            CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<MarketItemId>>(workspace == owner && requestedMarket == market ? [item] : []);
    }

    sealed class ObservedMarket(MarketFeatureSnapshot feature) : IMarketFeatures
    {
        public Task<MarketFeatureSnapshot?> Latest(WorkspaceId workspace, MarketKey market, MarketItemId item, CancellationToken cancellationToken) =>
            Task.FromResult(workspace == feature.Workspace && market == feature.Market && item == feature.Item ? feature : null);

        public Task<IReadOnlyList<MarketFeatureSnapshot>> LatestForMarket(WorkspaceId workspace, MarketKey market, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MarketFeatureSnapshot>>(workspace == feature.Workspace && market == feature.Market ? [feature] : []);
    }

    static CharacterDetail Character(WorkspaceId workspace, string name, long copper, DateTimeOffset now) =>
        new(new(Guid.NewGuid()), workspace, name, null, null, 42, "Horde", "EU", "PvP", now, false, [],
            Currency: new(SectionCompleteness.Complete, now, copper));
}
