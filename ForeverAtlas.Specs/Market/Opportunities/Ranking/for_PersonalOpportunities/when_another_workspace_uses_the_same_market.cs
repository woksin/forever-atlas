using System.Linq.Expressions;
using System.Net;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities;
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
        var models = Substitute.For<IReadModels>();
        var analytics = new MarketAnalyticsStore(config);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero));
        var now = clock.GetUtcNow();
        var market = MarketKey.For("eu", "pvp", "horde");
        var item = MarketItemId.For(market, 414);
        var owner = Character(WorkspaceId.New(), "Owner", 10_000, now);
        var other = Character(WorkspaceId.New(), "Other", 90_000, now);
        foreach (var character in new[] { owner, other })
        {
            models.GetInstanceById<WorkspaceContents>(character.WorkspaceId.Value)
                .Returns(Task.FromResult<WorkspaceContents?>(new(character.WorkspaceId, false, [character.Id.Value], [])));
            models.GetInstanceById<GoalTree>(character.WorkspaceId.Value)
                .Returns(Task.FromResult<GoalTree?>(new(character.WorkspaceId, [], false)));
        }
        Rows(models, owner, other);
        Rows(models, new WorkspaceItemScan(WorkspaceScanItemId.For(owner.WorkspaceId, market, 414), owner.WorkspaceId, market, 414, []));
        var book = new RawOrderBook(market, item, new(AuctionatorScanProvider.Id, "own-scan", "unknown", now, now, now.AddHours(1)),
            BookCoverage.SummaryOnly, LotExecutionMode.Unknown, false, null, null, SummaryLowestUnitCopper: 20).Normalize();
        var history = Substitute.For<IBookHistory>();
        history.ForItem(owner.WorkspaceId, market, item, now, Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<OrderBookObservation>>([book]));
        var features = Substitute.For<IMarketFeatures>();
        var feature = new MarketFeatureSnapshot(owner.WorkspaceId, market, item, now, null, 1, 1, true, MarketRegime.Unknown,
            20, null, null, null, new([book.Evidence.Source], [book.Evidence.SnapshotId], now, now));
        features.LatestForMarket(owner.WorkspaceId, market, Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<MarketFeatureSnapshot>>([feature]));
        var fixtures = new OpportunityFixtureSource(config);
        var generic = new GenericOpportunities(analytics, new CandidateStore(analytics, clock), features, history, fixtures, models, clock);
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

    static CharacterDetail Character(WorkspaceId workspace, string name, long copper, DateTimeOffset now) =>
        new(new(Guid.NewGuid()), workspace, name, null, null, 42, "Horde", "EU", "PvP", now, false, [],
            Currency: new(SectionCompleteness.Complete, now, copper));

    static void Rows<T>(IReadModels models, params T[] rows) where T : class =>
        models.Observe<T>(Arg.Any<Expression<Func<T, bool>>?>()).Returns(call =>
        {
            var filter = call.ArgAt<Expression<Func<T, bool>>?>(0)?.Compile();
            IEnumerable<T> matches = filter is null ? rows : rows.Where(filter).ToArray();
            return Subject.Create<IEnumerable<T>>(Observer.Create<IEnumerable<T>>(_ => { }), Observable.Return(matches));
        });
}
