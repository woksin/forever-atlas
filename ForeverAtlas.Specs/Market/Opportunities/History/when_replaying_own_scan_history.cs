using Cratis.Chronicle.Events;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Ingest;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Market.Opportunities.History;

public class when_replaying_own_scan_history : Specification
{
    static readonly DateTimeOffset _older = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _newer = _older.AddHours(2);
    static readonly MarketKey _market = MarketKey.For("eu", "pve", "horde");
    static readonly MarketItemId _item = MarketItemId.For(_market, 414);

    [Fact]
    public async Task should_keep_the_newer_observation_and_scope_erasure_even_if_imports_replay()
    {
        var directory = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Market"] = $"Data Source={Path.Combine(directory.FullName, "market.db")}"
            }).Build();
            var history = new AnalyticsBookHistory(new MarketAnalyticsStore(config));
            var projector = new BookHistoryProjector(history);
            var workspace = WorkspaceId.New();
            var other = WorkspaceId.New();

            await Import(projector, workspace, _newer, 30);
            await Import(projector, workspace, _older, 20);
            await Import(projector, workspace, _older, 20);
            await Import(projector, other, _older, 50);

            var books = await history.ForItem(workspace, _market, _item, _older, CancellationToken.None);
            books.Count.ShouldEqual(2);
            books.Last().SummaryLowestUnitCopper.ShouldEqual((long?)30);
            (await history.ObservedItems(workspace, _market, _newer, CancellationToken.None)).Single().ShouldEqual(_item);

            await projector.Deleted(new WorkspaceDeleted(), EventContext.EmptyWithEventSourceId(workspace));
            await Import(new BookHistoryProjector(new AnalyticsBookHistory(new MarketAnalyticsStore(config))), workspace, _newer, 30);

            (await history.ForItem(workspace, _market, _item, _older, CancellationToken.None)).ShouldBeEmpty();
            (await history.ForItem(other, _market, _item, _older, CancellationToken.None)).Single().SummaryLowestUnitCopper.ShouldEqual((long?)50);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }

    static Task Import(BookHistoryProjector projector, WorkspaceId workspace, DateTimeOffset observedAt, long ask)
    {
        var retrieved = _newer.AddMinutes(1);
        var imported = new AuctionScanImportedIntoWorkspace(workspace, new(_market, 414, "", "", AuctionatorScanProvider.Id,
            "known-house", AuctionatorScanProvider.SchemaVersion, FactTypes.Observed, retrieved, false,
            [new(observedAt, ask, null, null, null, null)]));
        return projector.Imported(imported, EventContext.EmptyWithEventSourceId(WorkspaceScanItemId.For(workspace, _market, 414)) with
        {
            Occurred = retrieved
        });
    }
}
