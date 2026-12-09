using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Opportunities.History;

internal sealed class AnalyticsBookHistory(MarketAnalyticsStore store) : IBookHistory
{
    public async Task<IReadOnlyList<OrderBookObservation>> ForItem(WorkspaceId workspace, MarketKey market, MarketItemId item,
        DateTimeOffset since, CancellationToken cancellationToken)
    {
        await using var connection = await store.OpenExisting(cancellationToken, OpportunityTables.BookTables);
        if (connection is null) return [];
        using var transaction = connection.BeginTransaction(deferred: true);
        var books = await ReadItem(transaction, workspace, market, item, since, cancellationToken);
        var result = new List<OrderBookObservation>(books.Count);
        foreach (var book in books)
        {
            if (book.Coverage == BookCoverage.SummaryOnly)
            {
                result.Add(book.Normalize());
                continue;
            }

            using var depth = transaction.Connection!.CreateCommand();
            depth.Transaction = transaction;
            BindScope(depth, workspace, market, item);
            depth.Parameters.AddWithValue("$source", book.Evidence.Source.Value);
            depth.Parameters.AddWithValue("$snapshot", book.Evidence.SnapshotId);
            var hasLevels = book.ExecutionMode != LotExecutionMode.WholeLotOnly;
            var hasLots = book.ExecutionMode != LotExecutionMode.DivisibleUnits;
            result.Add((book with
            {
                Levels = hasLevels ? await ReadLevels(depth, cancellationToken) : null,
                Lots = hasLots ? await ReadLots(depth, item, cancellationToken) : null
            }).Normalize());
        }
        return result;
    }

    public async Task<IReadOnlyList<MarketItemId>> ObservedItems(WorkspaceId workspace, MarketKey market, DateTimeOffset since,
        CancellationToken cancellationToken)
    {
        await using var connection = await store.OpenExisting(cancellationToken, OpportunityTables.BookTables);
        if (connection is null) return [];
        using var query = connection.CreateCommand();
        query.CommandText = $"""
            SELECT DISTINCT item_id, source_id, coverage, execution_mode FROM {OpportunityTables.Observation}
            WHERE workspace_id = $workspace AND market_key = $market AND observed_at >= $since
            ORDER BY item_id
            """;
        BindScope(query, workspace, market);
        query.Parameters.AddWithValue("$since", Since(since));
        var items = new HashSet<MarketItemId>();
        using var rows = await query.ExecuteReaderAsync(cancellationToken);
        while (await rows.ReadAsync(cancellationToken))
            if (CanRead(new(rows.GetString(1)), (BookCoverage)rows.GetInt32(2), (LotExecutionMode)rows.GetInt32(3)))
                items.Add(new(rows.GetGuid(0)));
        return items.OrderBy(item => item.Value).ToArray();
    }

    internal async Task Record(AuctionScanImportedIntoWorkspace imported, IEnumerable<OrderBookObservation> observations,
        CancellationToken cancellationToken)
    {
        if (!store.IsAvailable) return;
        var scan = imported.Observation;
        if (scan.ProviderId is null || !SourceRights.CanPersist(scan.ProviderId, SourceCapabilities.ItemSummary)) return;
        var summaries = observations.Where(book => book.Coverage == BookCoverage.SummaryOnly && book.Evidence.Source == scan.ProviderId &&
            book.Market == scan.MarketKey && book.Item == MarketItemId.For(scan.MarketKey, scan.ItemId)).ToArray();
        if (summaries.Length == 0) return;

        await using var connection = await store.Open(cancellationToken);
        using var transaction = connection.BeginTransaction(deferred: false);
        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = $"""
            INSERT INTO {OpportunityTables.Observation} (workspace_id, market_key, item_id, source_id, snapshot_id,
                observed_at, retrieved_at, valid_until, game_build, provider_market_key, schema_version, fact_type,
                is_fixture, coverage, execution_mode, divisible_ownership_verified, summary_lowest_unit_copper, summary_median_unit_copper, summary_quantity)
            VALUES ($workspace, $market, $item, $source, $snapshot, $observed, $retrieved, $until, $build, $providerMarket,
                $schemaVersion, $factType, $fixture, $coverage, $mode, $ownership, $lowest, $median, $quantity)
            ON CONFLICT (workspace_id, market_key, item_id, source_id, snapshot_id) DO NOTHING
            """;
        BindScope(insert, imported.WorkspaceId, scan.MarketKey, summaries[0].Item);
        insert.Parameters.AddWithValue("$source", scan.ProviderId.Value);
        insert.Parameters.AddWithValue("$providerMarket", scan.ProviderMarketKey);
        insert.Parameters.AddWithValue("$schemaVersion", scan.SchemaVersion);
        insert.Parameters.AddWithValue("$factType", scan.FactType);
        insert.Parameters.AddWithValue("$fixture", scan.IsFixture);
        insert.Parameters.AddWithValue("$coverage", (int)BookCoverage.SummaryOnly);
        insert.Parameters.AddWithValue("$mode", (int)LotExecutionMode.Unknown);
        insert.Parameters.AddWithValue("$ownership", false);
        foreach (var name in new[] { "$snapshot", "$observed", "$retrieved", "$until", "$build", "$lowest", "$median", "$quantity" })
            insert.Parameters.AddWithValue(name, DBNull.Value);

        foreach (var book in summaries)
        {
            var evidence = book.Evidence;
            insert.Parameters["$snapshot"].Value = evidence.SnapshotId;
            insert.Parameters["$observed"].Value = evidence.ObservedAt.ToUnixTimeMilliseconds();
            insert.Parameters["$retrieved"].Value = evidence.RetrievedAt.ToUnixTimeMilliseconds();
            insert.Parameters["$until"].Value = evidence.ValidUntil.ToUnixTimeMilliseconds();
            insert.Parameters["$build"].Value = evidence.GameBuild;
            insert.Parameters["$lowest"].Value = SqlValue(book.SummaryLowestUnitCopper);
            insert.Parameters["$median"].Value = SqlValue(book.SummaryMedianUnitCopper);
            insert.Parameters["$quantity"].Value = SqlValue(book.SummaryQuantity);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    internal async Task DeleteWorkspace(WorkspaceId workspace, CancellationToken cancellationToken)
    {
        if (!store.IsAvailable) return;
        await using var connection = await store.Open(cancellationToken);
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""
            INSERT OR IGNORE INTO {OpportunityTables.RemovedWorkspace} (workspace_id) VALUES ($workspace);
            DELETE FROM {OpportunityTables.ModelRun} WHERE workspace_id = $workspace;
            DELETE FROM {OpportunityTables.SellingEvidence} WHERE workspace_id = $workspace;
            DELETE FROM {OpportunityTables.Candidate} WHERE workspace_id = $workspace;
            DELETE FROM {OpportunityTables.Regime} WHERE workspace_id = $workspace;
            DELETE FROM {OpportunityTables.Feature} WHERE workspace_id = $workspace;
            DELETE FROM {OpportunityTables.Observation} WHERE workspace_id = $workspace;
            """;
        command.Parameters.AddWithValue("$workspace", Id(workspace.Value));
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    static async Task<List<RawOrderBook>> ReadItem(SqliteTransaction transaction, WorkspaceId workspace, MarketKey market,
        MarketItemId item, DateTimeOffset since, CancellationToken cancellationToken)
    {
        using var query = transaction.Connection!.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = $"""
            SELECT source_id, snapshot_id, observed_at, retrieved_at, valid_until, game_build, coverage, execution_mode,
                divisible_ownership_verified, summary_lowest_unit_copper, summary_median_unit_copper, summary_quantity
            FROM {OpportunityTables.Observation}
            WHERE workspace_id = $workspace AND market_key = $market AND item_id = $item AND observed_at >= $since
            ORDER BY observed_at, retrieved_at, source_id, snapshot_id
            """;
        BindScope(query, workspace, market, item);
        query.Parameters.AddWithValue("$since", Since(since));
        using var rows = await query.ExecuteReaderAsync(cancellationToken);
        var books = new List<RawOrderBook>();
        while (await rows.ReadAsync(cancellationToken))
        {
            var source = new ProviderId(rows.GetString(0));
            var coverage = (BookCoverage)rows.GetInt32(6);
            var mode = (LotExecutionMode)rows.GetInt32(7);
            if (!CanRead(source, coverage, mode)) continue;
            var evidence = new BookEvidence(source, rows.GetString(1), rows.GetString(5), At(rows, 2), At(rows, 3), At(rows, 4));
            books.Add(new(market, item, evidence, coverage, mode, IdentityAndTradabilityVerified: coverage != BookCoverage.SummaryOnly,
                Levels: null, Lots: null, DivisibleOwnershipVerified: rows.GetBoolean(8),
                SummaryLowestUnitCopper: Number(rows, 9), SummaryMedianUnitCopper: Number(rows, 10), SummaryQuantity: Number(rows, 11)));
        }
        return books;
    }

    static Task<PriceLevel[]> ReadLevels(SqliteCommand query, CancellationToken cancellationToken) =>
        ReadDepth(query, $"SELECT unit_copper, quantity, listing_count FROM {OpportunityTables.Level}",
            rows => new PriceLevel(rows.GetInt64(0), rows.GetInt64(1), rows.IsDBNull(2) ? null : rows.GetInt32(2)), cancellationToken);

    static Task<AuctionLot[]> ReadLots(SqliteCommand query, MarketItemId item, CancellationToken cancellationToken) =>
        ReadDepth(query, $"SELECT source_auction_id, quantity, total_buyout_copper, is_owned FROM {OpportunityTables.Lot}",
            rows => new AuctionLot(rows.IsDBNull(0) ? null : rows.GetString(0), item, rows.GetInt32(1), Number(rows, 2),
                rows.IsDBNull(3) ? null : rows.GetBoolean(3)), cancellationToken, "ORDER BY ordinal");

    static async Task<T[]> ReadDepth<T>(SqliteCommand query, string select, Func<SqliteDataReader, T> map, CancellationToken cancellationToken,
        string order = "")
    {
        query.CommandText = $"""
            {select}
            WHERE workspace_id = $workspace AND market_key = $market AND item_id = $item AND source_id = $source AND snapshot_id = $snapshot
            {order}
            """;
        using var rows = await query.ExecuteReaderAsync(cancellationToken);
        var result = new List<T>();
        while (await rows.ReadAsync(cancellationToken)) result.Add(map(rows));
        return result.ToArray();
    }

    static bool CanRead(ProviderId source, BookCoverage coverage, LotExecutionMode mode) => coverage switch
    {
        BookCoverage.SummaryOnly => SourceRights.CanPersist(source, SourceCapabilities.ItemSummary),
        _ when mode == LotExecutionMode.DivisibleUnits => SourceRights.CanPersist(source, SourceCapabilities.AggregateDepth),
        _ when mode == LotExecutionMode.WholeLotOnly => SourceRights.CanPersist(source, SourceCapabilities.ExecutableLots),
        _ => SourceRights.CanPersist(source, SourceCapabilities.AggregateDepth) && SourceRights.CanPersist(source, SourceCapabilities.ExecutableLots)
    };

    static void BindScope(SqliteCommand command, WorkspaceId workspace, MarketKey market, MarketItemId? item = null)
    {
        command.Parameters.AddWithValue("$workspace", Id(workspace.Value));
        command.Parameters.AddWithValue("$market", market.Value);
        if (item is not null) command.Parameters.AddWithValue("$item", Id(item.Value));
    }

    static string Id(Guid id) => id.ToString("D");
    static long Since(DateTimeOffset since) => since.ToUnixTimeMilliseconds() + (since.UtcTicks % TimeSpan.TicksPerMillisecond == 0 ? 0 : 1);
    static DateTimeOffset At(SqliteDataReader rows, int index) => DateTimeOffset.FromUnixTimeMilliseconds(rows.GetInt64(index));
    static long? Number(SqliteDataReader rows, int index) => rows.IsDBNull(index) ? null : rows.GetInt64(index);
    static object SqlValue(long? value) => value is { } number ? number : DBNull.Value;
}
