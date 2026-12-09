using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Backtesting;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Market.Opportunities.Backtesting;

public class when_recording_a_fixture_backtest : Specification
{
    [Fact]
    public async Task should_allow_retry_after_a_failed_outcome_and_return_the_committed_scorecard_on_duplicates()
    {
        var directory = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Market"] = $"Data Source={Path.Combine(directory.FullName, "market.db")}"
            }).Build();
            var analytics = new MarketAnalyticsStore(config);
            var store = new BacktestStore(analytics);
            var workspace = WorkspaceId.New();
            var market = MarketKey.For("fixture", "pvp", "horde");
            var item = MarketItemId.For(market, 414);
            var cutoff = new ReplayCutoff(new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), "synthetic/1", "Unfilled");
            var score = FixtureReplay.Score([cutoff]);
            var duplicateScore = FixtureReplay.Score([cutoff, cutoff]);

            await Assert.ThrowsAsync<SqliteException>(() => Record(duplicateScore, cutoff, cutoff));
            (await Record(score, cutoff)).ShouldEqual(score);
            (await Record(duplicateScore, cutoff, cutoff)).ShouldEqual(score);

            await new AnalyticsBookHistory(analytics).DeleteWorkspace(workspace, CancellationToken.None);
            (await Record(score, cutoff)).ShouldBeNull();

            Task<ReplayScorecard?> Record(ReplayScorecard card, params ReplayCutoff[] outcomes) =>
                store.Record(workspace, market, item, "test-fixture", card, outcomes, CancellationToken.None);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }
}
