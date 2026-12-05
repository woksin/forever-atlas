using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Market.Analytics;

public class when_recording_provider_provenance_in_an_existing_store : Specification
{
    [Fact]
    public async Task should_store_new_provenance_without_inventing_it_for_older_rows()
    {
        var directory = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var connectionString = $"Data Source={Path.Combine(directory.FullName, "market.db")};Pooling=False";
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Market"] = connectionString
            }).Build();
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync();
            await CreateLegacyStore(connection);

            var retrieved = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
            var market = MarketKey.For("eu", "pve", "alliance");
            var provider = AuctionHouseTkProvider.Id;
            var version = AuctionHouseTkProvider.SchemaVersion;
            var observation = new MarketSnapshotsObserved(market, 414, "Item 414", ItemCategories.Other,
                provider, "test", version, FactTypes.Community, retrieved, false, [new(retrieved.AddHours(-1), 100, null, null, null, null)]);
            await new MarketAnalyticsStore(config).Record(observation, 1, CancellationToken.None);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT provider_id, min_ask, retrieved_at, schema_version FROM observations ORDER BY observed_at";
            await using var records = await command.ExecuteReaderAsync();
            (await records.ReadAsync()).ShouldBeTrue();
            records.GetInt64(1).ShouldEqual(50L);
            records.IsDBNull(2).ShouldBeTrue();
            records.IsDBNull(3).ShouldBeTrue();
            (await records.ReadAsync()).ShouldBeTrue();
            records.GetString(0).ShouldEqual(provider);
            records.GetInt64(1).ShouldEqual(100L);
            records.GetInt64(2).ShouldEqual(retrieved.ToUnixTimeMilliseconds());
            records.GetString(3).ShouldEqual(version);
            (await records.ReadAsync()).ShouldBeFalse();
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }

    static async Task CreateLegacyStore(SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE observations (
                market_key TEXT NOT NULL, item_id INTEGER NOT NULL, provider_id TEXT NOT NULL, is_fixture INTEGER NOT NULL,
                observed_at INTEGER NOT NULL, min_ask INTEGER NULL, median_ask INTEGER NULL, listings INTEGER NULL, quantity INTEGER NULL,
                PRIMARY KEY (market_key, item_id, provider_id, is_fixture, observed_at)
            ) WITHOUT ROWID;
            INSERT INTO observations (market_key, item_id, provider_id, is_fixture, observed_at, min_ask)
            VALUES ('eu/pve/alliance', 414, 'auctionhouse-tk', 0, 1, 50);
            """;
        await command.ExecuteNonQueryAsync();
    }
}
