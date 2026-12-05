using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Analytics;

public sealed partial class MarketAnalyticsStore
{
    const int RetentionBatchSize = 2_000;
    const string SqlDayMs = "86400000";
    const string ObservedDay = $"(observed_at - (((observed_at % {SqlDayMs}) + {SqlDayMs}) % {SqlDayMs}))";

    // Keep a series' UTC day together when it fits. One extra row tells us whether the final day is complete.
    const string RawRetentionBatch = $"""
        WITH page AS (
            SELECT *, {ObservedDay} AS day FROM {ObservationsTable}
            WHERE provider_id = $provider AND {ObservedDay} < $before
            ORDER BY {ObservedDay}, market_key, item_id, is_fixture, observed_at LIMIT ($limit + 1)
        ), ranked AS (
            SELECT *, ROW_NUMBER() OVER (ORDER BY day, market_key, item_id, is_fixture, observed_at) AS position,
                DENSE_RANK() OVER (ORDER BY day, market_key, item_id, is_fixture) AS day_rank
            FROM page
        ), boundary AS (
            SELECT COALESCE(MAX(day_rank), 0) AS last_rank, COUNT(*) AS total FROM ranked
        )
        SELECT ranked.* FROM ranked CROSS JOIN boundary
        WHERE position <= $limit AND (total <= $limit OR day_rank < last_rank OR last_rank = 1)
        """;

    // Walk the leading provider indexes, without scanning the price rows to discover each source.
    internal async Task<ProviderId[]> RetentionSources(CancellationToken cancellationToken)
    {
        await using var connection = await OpenExisting(cancellationToken);
        if (connection is null) return [];

        await using var query = connection.CreateCommand();
        query.CommandText = $"""
            SELECT MIN(provider_id) FROM (
                SELECT MIN(provider_id) AS provider_id FROM {ObservationsTable} WHERE provider_id > $after
                UNION ALL
                SELECT MIN(provider_id) AS provider_id FROM {AggregatesTable} WHERE provider_id > $after
            )
            """;
        var after = query.Parameters.AddWithValue("$after", string.Empty);
        var sources = new List<ProviderId>();
        while (await query.ExecuteScalarAsync(cancellationToken) is string provider)
        {
            sources.Add(provider);
            after.Value = provider;
        }

        return [.. sources];
    }

    /// <summary>Commits at most one batch per resolution. Returns true when there may be more rows to prune.</summary>
    internal async Task<bool> RetainBatch(PrunePlan plan, CancellationToken cancellationToken)
    {
        await using var connection = await Open(cancellationToken);
        await using var transaction = connection.BeginTransaction(deferred: false);
        await RefuseForeignTables(connection, transaction, cancellationToken);

        // Compact and delete select the same ordered raw rows under one write lock. Committing both makes retries safe.
        await Compact(connection, transaction, plan, cancellationToken, RetentionBatchSize);
        var raw = await DeleteRetentionBatch(transaction, new(plan.ProviderId, null, plan.RawBefore), cancellationToken);
        var (hourly, daily) = await DeleteExpiredAggregates(transaction, plan, cancellationToken);
        if (raw + hourly + daily > 0) await MarkPrunedThrough(connection, transaction, plan, cancellationToken);

        var more = hourly == RetentionBatchSize || daily == RetentionBatchSize ||
            await HasExpiredRaw(connection, transaction, plan, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await transaction.CommitAsync(cancellationToken);
        return more;
    }

    static async Task<(int Hourly, int Daily)> DeleteExpiredAggregates(
        SqliteTransaction transaction, PrunePlan plan, CancellationToken cancellationToken)
    {
        var canPersist = SourceRights.CanPersist(plan.ProviderId, SourceCapabilities.DerivedPersistence);
        var hourlyBefore = canPersist ? plan.HourlyBefore : DateTimeOffset.MaxValue;
        var dailyBefore = canPersist ? plan.DailyBefore : DateTimeOffset.MaxValue;
        var hourly = await DeleteRetentionBatch(transaction, new(plan.ProviderId, HourMs, hourlyBefore), cancellationToken);
        var daily = dailyBefore is { } before
            ? await DeleteRetentionBatch(transaction, new(plan.ProviderId, DayMs, before), cancellationToken)
            : 0;
        return (hourly, daily);
    }

    static async Task<bool> HasExpiredRaw(SqliteConnection connection, SqliteTransaction transaction, PrunePlan plan, CancellationToken cancellationToken)
    {
        await using var query = connection.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = $"SELECT 1 FROM {ObservationsTable} WHERE provider_id = $provider AND observed_at < $before LIMIT 1";
        AddFilter(query, plan.ProviderId.Value, null, plan.RawBefore);
        return await query.ExecuteScalarAsync(cancellationToken) is not null;
    }

    static async Task<IReadOnlyDictionary<ProviderId, DateTimeOffset>> ReadWatermarks(
        SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        await using var query = connection.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = $"SELECT provider_id, raw_before FROM {PrunedThroughTable}";
        var cutoffs = new Dictionary<ProviderId, DateTimeOffset>();
        await using var rows = await query.ExecuteReaderAsync(cancellationToken);
        while (await rows.ReadAsync(cancellationToken)) cutoffs.Add(rows.GetString(0), Instant(rows.GetInt64(1)));
        return cutoffs;
    }

    readonly record struct BatchCutoff(ProviderId Provider, long? Resolution, DateTimeOffset Before);

    static async Task<int> DeleteRetentionBatch(SqliteTransaction transaction, BatchCutoff cutoff, CancellationToken cancellationToken)
    {
        await using var delete = transaction.Connection!.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = cutoff.Resolution is null
            ? $"""
                DELETE FROM {ObservationsTable} WHERE (market_key, item_id, provider_id, is_fixture, observed_at) IN (
                    SELECT market_key, item_id, provider_id, is_fixture, observed_at FROM ({RawRetentionBatch})
                )
                """
            : $"""
                DELETE FROM {AggregatesTable} WHERE (market_key, item_id, provider_id, is_fixture, resolution, bucket_start) IN (
                    SELECT market_key, item_id, provider_id, is_fixture, resolution, bucket_start FROM {AggregatesTable}
                    WHERE provider_id = $provider AND resolution = $resolution AND bucket_start < $before
                    ORDER BY bucket_start LIMIT $limit
                )
                """;
        AddFilter(delete, cutoff.Provider.Value, cutoff.Resolution, cutoff.Before);
        delete.Parameters.AddWithValue("$limit", RetentionBatchSize);
        return await delete.ExecuteNonQueryAsync(cancellationToken);
    }
}
