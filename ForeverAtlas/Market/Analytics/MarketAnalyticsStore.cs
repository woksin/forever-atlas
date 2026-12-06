using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Analytics;

/// <summary>
/// The analytical SQLite store (<c>market.db</c>): asks derived from <see cref="MarketSnapshotsObserved"/>, kept raw for a
/// window and as hourly and daily aggregates after a prune. It is a projection, not a source of truth: the Chronicle
/// events it is built from are never changed or removed here (ADR 0201).
/// This type opens no other database and writes only its own tables. A prune deletes from two of them only.
/// </summary>
public sealed partial class MarketAnalyticsStore(IConfiguration configuration)
{
    internal const string ObservationsTable = "observations";
    internal const string AggregatesTable = "aggregates";
    internal const string ProcessedTable = "processed";
    internal const string PrunedThroughTable = "pruned_through";
    internal const long HourMs = 3_600_000;
    internal const long DayMs = 86_400_000;
    const long ChecksumModulus = 1_000_000_007;

    const string Schema = $"""
        CREATE TABLE IF NOT EXISTS {ObservationsTable} (
            market_key TEXT NOT NULL,
            item_id INTEGER NOT NULL,
            provider_id TEXT NOT NULL,
            is_fixture INTEGER NOT NULL,
            observed_at INTEGER NOT NULL,
            retrieved_at INTEGER NULL,
            schema_version TEXT NULL,
            min_ask INTEGER NULL,
            median_ask INTEGER NULL,
            listings INTEGER NULL,
            quantity INTEGER NULL,
            PRIMARY KEY (market_key, item_id, provider_id, is_fixture, observed_at)
        ) WITHOUT ROWID;
        CREATE INDEX IF NOT EXISTS observations_by_source ON {ObservationsTable} (provider_id, observed_at);
        CREATE INDEX IF NOT EXISTS observations_by_source_day ON {ObservationsTable}
            (provider_id, {ObservedDay}, market_key, item_id, is_fixture, observed_at);
        CREATE TABLE IF NOT EXISTS {AggregatesTable} (
            market_key TEXT NOT NULL,
            item_id INTEGER NOT NULL,
            provider_id TEXT NOT NULL,
            is_fixture INTEGER NOT NULL,
            resolution INTEGER NOT NULL,
            bucket_start INTEGER NOT NULL,
            samples INTEGER NOT NULL,
            priced INTEGER NOT NULL,
            low INTEGER NULL,
            median INTEGER NULL,
            high INTEGER NULL,
            first_at INTEGER NOT NULL,
            last_at INTEGER NOT NULL,
            first_priced_at INTEGER NULL,
            last_priced_at INTEGER NULL,
            PRIMARY KEY (market_key, item_id, provider_id, is_fixture, resolution, bucket_start)
        ) WITHOUT ROWID;
        CREATE INDEX IF NOT EXISTS aggregates_by_source ON {AggregatesTable} (provider_id, resolution, bucket_start);
        CREATE TABLE IF NOT EXISTS {ProcessedTable} (
            market_key TEXT NOT NULL,
            item_id INTEGER NOT NULL,
            last_sequence INTEGER NOT NULL,
            PRIMARY KEY (market_key, item_id)
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS {PrunedThroughTable} (
            provider_id TEXT NOT NULL PRIMARY KEY,
            raw_before INTEGER NOT NULL
        ) WITHOUT ROWID;
        """;

    // The legacy reader requires only the base tables, including on stores not yet migrated by a writer.
    static readonly string[] _storeTables = [ObservationsTable, AggregatesTable, ProcessedTable, PrunedThroughTable];

    static readonly AnalyticsTableSet[] _extensions = [OpportunityTables.TableSet];

    // The only tables a prune counts or deletes rows of. What was processed and how far a prune reached is never removed.
    static readonly string[] _prunableTables = [ObservationsTable, AggregatesTable];

    readonly string? _path = ResolvePath(configuration);
    readonly SemaphoreSlim _schemaGate = new(1, 1);
    bool _schemaReady;

    /// <summary>Full path of the store, or null when no separate local file can be used.</summary>
    public string? FilePath => _path;

    public bool IsAvailable => _path is not null;

    /// <summary>
    /// Stores the snapshots of one retrieval, once. The sequence number of the event is remembered per item stream, and an
    /// event at or below the remembered one is skipped. A replay of the reactor therefore changes nothing: it neither
    /// overwrites rows nor brings back raw rows that a prune replaced with buckets.
    /// An observation older than what a prune already aggregated is stored raw like any other; the next prune folds it
    /// into its bucket (see <see cref="Prune"/>).
    /// </summary>
    /// <param name="observed">The event.</param>
    /// <param name="sequenceNumber">Sequence number of the event in the event log. Events of one item arrive in this order.</param>
    /// <param name="cancellationToken">Cancels the write; a cancelled write changes nothing.</param>
    /// <returns>A task that completes when the event is stored or skipped.</returns>
    public async Task Record(MarketSnapshotsObserved observed, ulong sequenceNumber, CancellationToken cancellationToken)
    {
        if (observed.MarketKey?.Value is not { Length: > 0 } market || observed.ProviderId?.Value is not { Length: > 0 } provider) return;

        await using var connection = await Open(cancellationToken);
        await using var transaction = connection.BeginTransaction(deferred: false);
        await using (var claim = connection.CreateCommand())
        {
            claim.Transaction = transaction;
            claim.CommandText = $"""
                INSERT INTO {ProcessedTable} (market_key, item_id, last_sequence) VALUES ($market, $item, $sequence)
                ON CONFLICT (market_key, item_id) DO UPDATE SET last_sequence = excluded.last_sequence
                WHERE excluded.last_sequence > last_sequence
                """;
            claim.Parameters.AddWithValue("$market", market);
            claim.Parameters.AddWithValue("$item", observed.ItemId);
            claim.Parameters.AddWithValue("$sequence", (long)sequenceNumber);

            // No row changed: this event, or a later one of the same item, was already stored. Disposing rolls back.
            if (await claim.ExecuteNonQueryAsync(cancellationToken) == 0) return;
        }

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = $"""
            INSERT INTO {ObservationsTable} (market_key, item_id, provider_id, is_fixture, observed_at, retrieved_at, schema_version, min_ask, median_ask, listings, quantity)
            VALUES ($market, $item, $provider, $fixture, $at, $retrieved, $schema, $min, $median, $listings, $quantity)
            ON CONFLICT (market_key, item_id, provider_id, is_fixture, observed_at) DO UPDATE SET
                retrieved_at = excluded.retrieved_at, schema_version = excluded.schema_version,
                min_ask = excluded.min_ask, median_ask = excluded.median_ask, listings = excluded.listings, quantity = excluded.quantity
            """;
        insert.Parameters.AddWithValue("$market", market);
        insert.Parameters.AddWithValue("$item", observed.ItemId);
        insert.Parameters.AddWithValue("$provider", provider);
        insert.Parameters.AddWithValue("$fixture", observed.IsFixture ? 1 : 0);
        insert.Parameters.AddWithValue("$retrieved", observed.RetrievedAt.ToUnixTimeMilliseconds());
        insert.Parameters.AddWithValue("$schema", (object?)observed.SchemaVersion ?? DBNull.Value);
        var at = insert.Parameters.Add("$at", SqliteType.Integer);
        var min = insert.Parameters.Add("$min", SqliteType.Integer);
        var median = insert.Parameters.Add("$median", SqliteType.Integer);
        var listings = insert.Parameters.Add("$listings", SqliteType.Integer);
        var quantity = insert.Parameters.Add("$quantity", SqliteType.Integer);

        foreach (var snapshot in observed.Snapshots ?? [])
        {
            at.Value = snapshot.ObservedAt.ToUnixTimeMilliseconds();
            min.Value = (object?)snapshot.MinAskCopper ?? DBNull.Value;
            median.Value = (object?)snapshot.MedianAskCopper ?? DBNull.Value;
            listings.Value = (object?)snapshot.Listings ?? DBNull.Value;
            quantity.Value = (object?)snapshot.Quantity ?? DBNull.Value;
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Reads one item in one market scope: raw observations, and the aggregates that replaced older ones. Within the hourly
    /// window a day is returned as hourly buckets, otherwise as its daily bucket; a period is never returned twice.
    /// A bucket is returned only when all of it lies inside the requested window.
    /// Both are read in one transaction, so a prune that runs meanwhile is seen either entirely or not at all.
    /// The read creates nothing: without a store file the series is empty.
    /// </summary>
    /// <param name="market">The market scope.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="provider">One source, or null for all sources of the item.</param>
    /// <param name="isFixture">Synthetic and real series are never read together.</param>
    /// <param name="from">Start of the window.</param>
    /// <param name="until">End of the window.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <param name="includeRaw">False to read only the buckets.</param>
    /// <returns>The series; empty when nothing is stored.</returns>
    public Task<AnalyticalSeries> Read(
        MarketKey market, int itemId, ProviderId? provider, bool isFixture, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken,
        bool includeRaw = true) => ReadSeries(market, itemId, provider, isFixture, from, until, cancellationToken, includeRaw, chartRawLimit: null);

    internal Task<AnalyticalSeries> ReadForChart(
        MarketKey market, int itemId, bool isFixture, DateTimeOffset until, int rawLimit, CancellationToken cancellationToken) =>
        ReadSeries(market, itemId, null, isFixture, DateTimeOffset.MinValue, until, cancellationToken, includeRaw: true, chartRawLimit: rawLimit);

    async Task<AnalyticalSeries> ReadSeries(
        MarketKey market, int itemId, ProviderId? provider, bool isFixture, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken,
        bool includeRaw, int? chartRawLimit)
    {
        if (!IsAvailable) return AnalyticalSeries.Empty;

        var readingChart = chartRawLimit.HasValue;
        var fromMs = from.ToUnixTimeMilliseconds();
        var untilMs = until.ToUnixTimeMilliseconds();
        await using var connection = await OpenExisting(cancellationToken);
        if (connection is null) return AnalyticalSeries.Empty;

        // One snapshot for both queries: a period is never seen both as raw rows and as the buckets that replaced them.
        await using var transaction = connection.BeginTransaction(deferred: true);
        var raw = new List<AnalyticalPoint>();
        if (includeRaw)
        {
            await using var query = connection.CreateCommand();
            query.Transaction = transaction;
            query.CommandText = $"""
                SELECT observed_at, min_ask, provider_id, median_ask FROM {ObservationsTable}
                WHERE market_key = $market AND item_id = $item AND is_fixture = $fixture AND ($provider IS NULL OR provider_id = $provider)
                    AND observed_at >= $from AND observed_at <= $until
                ORDER BY observed_at {(readingChart ? "DESC LIMIT $rawLimit" : "ASC")}
                """;
            if (chartRawLimit is { } limit) query.Parameters.AddWithValue("$rawLimit", limit);
            AddSeries(query, market, itemId, provider, isFixture);
            query.Parameters.AddWithValue("$from", fromMs);
            query.Parameters.AddWithValue("$until", untilMs);
            await using var rows = await query.ExecuteReaderAsync(cancellationToken);
            while (await rows.ReadAsync(cancellationToken))
            {
                raw.Add(new(Instant(rows.GetInt64(0)), rows.IsDBNull(1) ? null : rows.GetInt64(1), rows.GetString(2))
                {
                    MedianAskCopper = readingChart && !rows.IsDBNull(3) ? rows.GetInt64(3) : null
                });
            }
        }

        var buckets = new List<AnalyticalBucket>();
        await using (var query = connection.CreateCommand())
        {
            // Existing readers prefer hourly. The chart reads both and checks whether hourly covers the full day.
            query.Transaction = transaction;
            query.CommandText = $"""
                SELECT resolution, bucket_start, samples, priced, low, median, high, first_at, last_at, provider_id, first_priced_at, last_priced_at
                FROM {AggregatesTable}
                WHERE market_key = $market AND item_id = $item AND is_fixture = $fixture AND ($provider IS NULL OR provider_id = $provider)
                    AND first_at >= $from AND last_at <= $until
                ORDER BY resolution, bucket_start
                """;
            AddSeries(query, market, itemId, provider, isFixture);
            query.Parameters.AddWithValue("$from", fromMs);
            query.Parameters.AddWithValue("$until", untilMs);
            await using var rows = await query.ExecuteReaderAsync(cancellationToken);
            var hourlyDays = new HashSet<(string Provider, long Day)>();
            while (await rows.ReadAsync(cancellationToken))
            {
                var resolution = rows.GetInt64(0);
                var start = rows.GetInt64(1);
                var source = rows.GetString(9);
                if (resolution == HourMs) hourlyDays.Add((source, BucketStart(start, DayMs)));
                else if (!readingChart && hourlyDays.Contains((source, start))) continue;

                buckets.Add(new(
                    Instant(start), TimeSpan.FromMilliseconds(resolution), rows.GetInt32(2), rows.GetInt32(3),
                    rows.IsDBNull(4) ? null : rows.GetInt64(4), rows.IsDBNull(5) ? null : rows.GetInt64(5), rows.IsDBNull(6) ? null : rows.GetInt64(6),
                    Instant(rows.GetInt64(7)), Instant(rows.GetInt64(8)), source,
                    rows.IsDBNull(10) ? null : Instant(rows.GetInt64(10)), rows.IsDBNull(11) ? null : Instant(rows.GetInt64(11))));
            }
        }

        return new([.. raw], [.. buckets.OrderBy(bucket => bucket.LastObservedAt)])
        {
            PrunedThrough = readingChart ? await ReadWatermarks(connection, transaction, cancellationToken) : null
        };
    }

    /// <summary>
    /// Counts what is stored per source and what the given plan would remove. Nothing is written and nothing is created:
    /// without a store file there is nothing to count.
    /// </summary>
    /// <param name="planFor">The cutoffs of one source.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>One row per source that has stored data.</returns>
    public async Task<SourceCounts[]> Count(Func<ProviderId, PrunePlan> planFor, CancellationToken cancellationToken)
    {
        await using var connection = await OpenExisting(cancellationToken);
        if (connection is null) return [];

        await using var transaction = connection.BeginTransaction(deferred: true);
        return await Count(connection, transaction, planFor, cancellationToken);
    }

    /// <summary>
    /// Applies the plans in one transaction: raw observations older than the raw cutoff become hourly and daily
    /// minimum/median/maximum/count buckets and are then deleted; hourly and daily buckets older than their cutoffs are deleted.
    /// The rows are counted again inside the write transaction and handed to <paramref name="confirmed"/>; nothing is
    /// removed unless it accepts them, so what is deleted is what was confirmed.
    /// <para>
    /// Late data: a raw observation in a period that already has a bucket (it arrived after that period was pruned) is
    /// folded into the bucket. Counts, lowest, highest and the first and last instants stay exact. The median cannot be
    /// recomputed without the pruned observations, so it becomes null when both the bucket and the late observations had
    /// prices. An observation of an instant that was already pruned counts as one more sample.
    /// </para>
    /// </summary>
    /// <param name="planFor">The cutoffs of one source.</param>
    /// <param name="confirmed">Decides, from the counts taken inside the transaction, whether this is the prune that was confirmed.</param>
    /// <param name="cancellationToken">Cancels the prune; a cancelled prune changes nothing.</param>
    /// <returns>What was removed and written per source, or null when <paramref name="confirmed"/> refused and nothing changed.</returns>
    public async Task<SourcePruned[]?> Prune(Func<ProviderId, PrunePlan> planFor, Func<SourceCounts[], bool> confirmed, CancellationToken cancellationToken)
    {
        await using var connection = await Open(cancellationToken);
        await using var transaction = connection.BeginTransaction(deferred: false);
        await RefuseForeignTables(connection, transaction, cancellationToken);

        var counts = await Count(connection, transaction, planFor, cancellationToken);
        if (!confirmed(counts))
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        var pruned = new List<SourcePruned>();
        foreach (var source in counts.Where(source => source.Removable > 0))
        {
            var plan = planFor(source.ProviderId);
            var (hourly, daily) = await Compact(connection, transaction, plan, cancellationToken);
            var rawRemoved = await Delete(connection, transaction, ObservationsTable, "observed_at", null, plan.ProviderId, plan.RawBefore, cancellationToken);
            var hourlyRemoved = await Delete(connection, transaction, AggregatesTable, "bucket_start", HourMs, plan.ProviderId, plan.HourlyBefore, cancellationToken);
            var dailyRemoved = plan.DailyBefore is { } before
                ? await Delete(connection, transaction, AggregatesTable, "bucket_start", DayMs, plan.ProviderId, before, cancellationToken)
                : 0;
            await MarkPrunedThrough(connection, transaction, plan, cancellationToken);
            pruned.Add(new(plan.ProviderId, rawRemoved, hourly, daily, hourlyRemoved, dailyRemoved));
        }

        await transaction.CommitAsync(cancellationToken);
        return [.. pruned];
    }

    internal static long BucketStart(long instantMs, long resolutionMs) => instantMs - (((instantMs % resolutionMs) + resolutionMs) % resolutionMs);

    static DateTimeOffset Instant(long milliseconds) => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);

    static void AddSeries(SqliteCommand command, MarketKey market, int itemId, ProviderId? provider, bool isFixture)
    {
        command.Parameters.AddWithValue("$market", market.Value);
        command.Parameters.AddWithValue("$item", itemId);
        command.Parameters.AddWithValue("$fixture", isFixture ? 1 : 0);
        command.Parameters.AddWithValue("$provider", (object?)provider?.Value ?? DBNull.Value);
    }

    static async Task<SourceCounts[]> Count(
        SqliteConnection connection, SqliteTransaction transaction, Func<ProviderId, PrunePlan> planFor, CancellationToken cancellationToken)
    {
        var providers = new List<string>();
        await using (var query = connection.CreateCommand())
        {
            query.Transaction = transaction;
            query.CommandText = $"SELECT provider_id FROM {ObservationsTable} UNION SELECT provider_id FROM {AggregatesTable} ORDER BY 1";
            await using var rows = await query.ExecuteReaderAsync(cancellationToken);
            while (await rows.ReadAsync(cancellationToken)) providers.Add(rows.GetString(0));
        }

        var counts = new List<SourceCounts>();
        foreach (var provider in providers)
        {
            var plan = planFor(provider);
            var prunedThrough = await PrunedThrough(connection, transaction, provider, cancellationToken);
            var raw = await Measure(connection, transaction, ObservationsTable, "observed_at", null, provider, null, cancellationToken);
            var rawOld = await Measure(connection, transaction, ObservationsTable, "observed_at", null, provider, plan.RawBefore, cancellationToken);
            var hourly = await Measure(connection, transaction, AggregatesTable, "bucket_start", HourMs, provider, null, cancellationToken);
            var hourlyOld = await Measure(connection, transaction, AggregatesTable, "bucket_start", HourMs, provider, plan.HourlyBefore, cancellationToken);
            var daily = await Measure(connection, transaction, AggregatesTable, "bucket_start", DayMs, provider, null, cancellationToken);
            var dailyOld = plan.DailyBefore is { } before
                ? await Measure(connection, transaction, AggregatesTable, "bucket_start", DayMs, provider, before, cancellationToken)
                : new StoredRange(0, null, null, 0);
            counts.Add(new(provider, raw, hourly, daily, rawOld, hourlyOld, dailyOld, prunedThrough));
        }

        return [.. counts];
    }

    static async Task<StoredRange> Measure(
        SqliteConnection connection, SqliteTransaction transaction, string table, string column, long? resolution, string provider, DateTimeOffset? before,
        CancellationToken cancellationToken)
    {
        await using var query = connection.CreateCommand();
        query.Transaction = transaction;

        // The checksum tells two sets of equal size and range apart. The modulus keeps the sum inside 64 bits.
        query.CommandText = $"""
            SELECT COUNT(*), MIN({column}), MAX({column}), COALESCE(SUM({column} % {ChecksumModulus} + item_id), 0)
            FROM {Own(table)} WHERE {Filter(column, resolution, before)}
            """;
        AddFilter(query, provider, resolution, before);
        await using var rows = await query.ExecuteReaderAsync(cancellationToken);
        await rows.ReadAsync(cancellationToken);
        return new(rows.GetInt64(0), rows.IsDBNull(1) ? null : Instant(rows.GetInt64(1)), rows.IsDBNull(2) ? null : Instant(rows.GetInt64(2)), rows.GetInt64(3));
    }

    static async Task<DateTimeOffset?> PrunedThrough(SqliteConnection connection, SqliteTransaction transaction, string provider, CancellationToken cancellationToken)
    {
        await using var query = connection.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = $"SELECT raw_before FROM {PrunedThroughTable} WHERE provider_id = $provider";
        query.Parameters.AddWithValue("$provider", provider);
        return await query.ExecuteScalarAsync(cancellationToken) is long before ? Instant(before) : null;
    }

    // The watermark only moves forward. It is never deleted, so a later prune knows how far an earlier one reached.
    static async Task MarkPrunedThrough(SqliteConnection connection, SqliteTransaction transaction, PrunePlan plan, CancellationToken cancellationToken)
    {
        await using var mark = connection.CreateCommand();
        mark.Transaction = transaction;
        mark.CommandText = $"""
            INSERT INTO {PrunedThroughTable} (provider_id, raw_before) VALUES ($provider, $before)
            ON CONFLICT (provider_id) DO UPDATE SET raw_before = excluded.raw_before
            WHERE excluded.raw_before > raw_before
            """;
        mark.Parameters.AddWithValue("$provider", plan.ProviderId.Value);
        mark.Parameters.AddWithValue("$before", plan.RawBefore.ToUnixTimeMilliseconds());
        await mark.ExecuteNonQueryAsync(cancellationToken);
    }

    static async Task<long> Delete(
        SqliteConnection connection, SqliteTransaction transaction, string table, string column, long? resolution, ProviderId provider, DateTimeOffset before,
        CancellationToken cancellationToken)
    {
        await using var delete = connection.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = $"DELETE FROM {Own(table)} WHERE {Filter(column, resolution, before)}";
        AddFilter(delete, provider.Value, resolution, before);
        return await delete.ExecuteNonQueryAsync(cancellationToken);
    }

    // The only tables a counting or deleting statement built here can name.
    static string Own(string table) => _prunableTables.Contains(table, StringComparer.Ordinal)
        ? table
        : throw new InvalidOperationException("Not a table of the analytical store.");

    static string Filter(string column, long? resolution, DateTimeOffset? before) =>
        "provider_id = $provider" + (resolution is null ? string.Empty : " AND resolution = $resolution") + (before is null ? string.Empty : $" AND {column} < $before");

    static void AddFilter(SqliteCommand command, string provider, long? resolution, DateTimeOffset? before)
    {
        command.Parameters.AddWithValue("$provider", provider);
        if (resolution is { } value) command.Parameters.AddWithValue("$resolution", value);
        if (before is { } cutoff) command.Parameters.AddWithValue("$before", cutoff.ToUnixTimeMilliseconds());
    }

    static async Task RefuseForeignTables(SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        await using var query = connection.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'";
        await using var rows = await query.ExecuteReaderAsync(cancellationToken);
        while (await rows.ReadAsync(cancellationToken))
        {
            var table = rows.GetString(0);
            if (!_storeTables.Contains(table, StringComparer.Ordinal) &&
                !_extensions.Any(extension => extension.Tables.Contains(table, StringComparer.Ordinal)))
            {
                throw new InvalidOperationException("The analytical store holds tables that are not its own. Nothing was pruned.");
            }
        }
    }

    // Whole UTC days cross the raw cutoff together. Merging another set of priced rows (late or batched) loses the median.
    static async Task<(long Hourly, long Daily)> Compact(
        SqliteConnection connection, SqliteTransaction transaction, PrunePlan plan, CancellationToken cancellationToken, int? limit = null)
    {
        if (!SourceRights.CanPersist(plan.ProviderId, SourceCapabilities.DerivedPersistence)) return (0, 0);

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = $"""
            INSERT INTO {AggregatesTable}
                (market_key, item_id, provider_id, is_fixture, resolution, bucket_start, samples, priced, low, median, high, first_at, last_at,
                 first_priced_at, last_priced_at)
            VALUES ($market, $item, $provider, $fixture, $resolution, $start, $samples, $priced, $low, $median, $high, $first, $last, $firstPriced, $lastPriced)
            ON CONFLICT (market_key, item_id, provider_id, is_fixture, resolution, bucket_start) DO UPDATE SET
                samples = samples + excluded.samples,
                priced = priced + excluded.priced,
                low = MIN(COALESCE(low, excluded.low), COALESCE(excluded.low, low)),
                high = MAX(COALESCE(high, excluded.high), COALESCE(excluded.high, high)),
                median = CASE WHEN priced > 0 AND excluded.priced > 0 THEN NULL WHEN priced > 0 THEN median ELSE excluded.median END,
                first_at = MIN(first_at, excluded.first_at),
                last_at = MAX(last_at, excluded.last_at),
                first_priced_at = MIN(COALESCE(first_priced_at, excluded.first_priced_at), COALESCE(excluded.first_priced_at, first_priced_at)),
                last_priced_at = MAX(COALESCE(last_priced_at, excluded.last_priced_at), COALESCE(excluded.last_priced_at, last_priced_at))
            """;
        insert.Parameters.AddWithValue("$provider", plan.ProviderId.Value);
        foreach (var name in new[] { "$item", "$fixture", "$resolution", "$start", "$samples", "$priced", "$low", "$median", "$high", "$first", "$last", "$firstPriced", "$lastPriced" })
        {
            insert.Parameters.Add(name, SqliteType.Integer);
        }

        insert.Parameters.Add("$market", SqliteType.Text);

        await using var query = connection.CreateCommand();
        query.Transaction = transaction;
        var observations = limit is null ? ObservationsTable : $"({RawRetentionBatch})";
        query.CommandText = $"""
            SELECT market_key, item_id, is_fixture, observed_at, min_ask FROM {observations}
            WHERE provider_id = $provider AND observed_at < $before
            ORDER BY market_key, item_id, is_fixture, observed_at
            """;
        if (limit is { } batchSize) query.Parameters.AddWithValue("$limit", batchSize);
        query.Parameters.AddWithValue("$provider", plan.ProviderId.Value);
        query.Parameters.AddWithValue("$before", plan.RawBefore.ToUnixTimeMilliseconds());

        var hourlyBefore = plan.HourlyBefore.ToUnixTimeMilliseconds();
        var dailyBefore = plan.DailyBefore?.ToUnixTimeMilliseconds();
        long hourly = 0, daily = 0;
        (string Market, long Item, long Fixture, long Day)? current = null;
        var day = new List<(long At, long? Ask)>();

        async Task Flush()
        {
            if (current is not { } key || day.Count == 0) return;

            // A bucket older than its own cutoff would be deleted by this same prune, so it is not written.
            if (dailyBefore is null || key.Day >= dailyBefore)
            {
                daily += await Write(insert, key.Market, key.Item, key.Fixture, DayMs, key.Day, day, cancellationToken);
            }

            if (key.Day >= hourlyBefore)
            {
                foreach (var hour in day.GroupBy(row => BucketStart(row.At, HourMs)))
                {
                    hourly += await Write(insert, key.Market, key.Item, key.Fixture, HourMs, hour.Key, [.. hour], cancellationToken);
                }
            }

            day.Clear();
        }

        await using (var rows = await query.ExecuteReaderAsync(cancellationToken))
        {
            while (await rows.ReadAsync(cancellationToken))
            {
                var at = rows.GetInt64(3);
                var key = (rows.GetString(0), rows.GetInt64(1), rows.GetInt64(2), BucketStart(at, DayMs));
                if (current is not { } open || open != key)
                {
                    await Flush();
                    current = key;
                }

                day.Add((at, rows.IsDBNull(4) ? null : rows.GetInt64(4)));
            }
        }

        await Flush();
        return (hourly, daily);
    }

    static async Task<int> Write(
        SqliteCommand insert, string market, long item, long fixture, long resolution, long start, List<(long At, long? Ask)> rows,
        CancellationToken cancellationToken)
    {
        // An observation without an ask counts as a sample but never as a price of zero.
        var priced = rows.Where(row => row.Ask is > 0).ToArray();
        var asks = priced.Select(row => row.Ask!.Value).Order().ToArray();
        insert.Parameters["$market"].Value = market;
        insert.Parameters["$item"].Value = item;
        insert.Parameters["$fixture"].Value = fixture;
        insert.Parameters["$resolution"].Value = resolution;
        insert.Parameters["$start"].Value = start;
        insert.Parameters["$samples"].Value = rows.Count;
        insert.Parameters["$priced"].Value = asks.Length;
        insert.Parameters["$low"].Value = asks.Length > 0 ? asks[0] : (object)DBNull.Value;
        insert.Parameters["$median"].Value = (object?)Prices.RobustStatistics.Median(asks) ?? DBNull.Value;
        insert.Parameters["$high"].Value = asks.Length > 0 ? asks[^1] : (object)DBNull.Value;
        insert.Parameters["$first"].Value = rows.Min(row => row.At);
        insert.Parameters["$last"].Value = rows.Max(row => row.At);
        insert.Parameters["$firstPriced"].Value = priced.Length > 0 ? priced.Min(row => row.At) : (object)DBNull.Value;
        insert.Parameters["$lastPriced"].Value = priced.Length > 0 ? priced.Max(row => row.At) : (object)DBNull.Value;
        return await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    // For reads: opens the store only when it already exists with its tables, and never writes to it.
    internal async Task<SqliteConnection?> OpenExisting(CancellationToken cancellationToken, IReadOnlyList<string>? requiredTables = null)
    {
        if (_path is null || !File.Exists(_path)) return null;

        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path,
            Mode = SqliteOpenMode.ReadOnly,
            DefaultTimeout = 30,
        }.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            await Execute(connection, "PRAGMA busy_timeout = 30000", cancellationToken);
            requiredTables ??= _storeTables;
            await using var tables = connection.CreateCommand();
            var names = string.Join(", ", requiredTables.Select((table, index) => tables.Parameters.AddWithValue($"$table{index}", table).ParameterName));
            tables.CommandText = $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ({names})";
            if (await tables.ExecuteScalarAsync(cancellationToken) is long found && found == requiredTables.Count) return connection;

            await connection.DisposeAsync();
            return null;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    // For writers: creates the file and installs the base and registered schemas when missing.
    internal async Task<SqliteConnection> Open(CancellationToken cancellationToken)
    {
        if (_path is null) throw new InvalidOperationException("The analytical market store is not configured as a separate local file.");

        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            DefaultTimeout = 30,
            ForeignKeys = true,
        }.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            await Execute(connection, "PRAGMA busy_timeout = 30000", cancellationToken);
            if (!_schemaReady)
            {
                await _schemaGate.WaitAsync(cancellationToken);
                try
                {
                    if (!_schemaReady)
                    {
                        await Execute(connection, "PRAGMA journal_mode = WAL", cancellationToken);
                        await Execute(connection, Schema, cancellationToken);
                        await AddObservationProvenance(connection, cancellationToken);
                        foreach (var extension in _extensions)
                            await Execute(connection, extension.Schema, cancellationToken);
                        _schemaReady = true;
                    }
                }
                finally
                {
                    _schemaGate.Release();
                }
            }

            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    // Keep pre-existing observations readable; their missing provenance is unknown, not a guessed retrieval date.
    static async Task AddObservationProvenance(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var transaction = connection.BeginTransaction(deferred: false);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA table_info({ObservationsTable})";
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var rows = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await rows.ReadAsync(cancellationToken)) columns.Add(rows.GetString(1));
        }
        if (!columns.Contains("retrieved_at"))
        {
            command.CommandText = $"ALTER TABLE {ObservationsTable} ADD COLUMN retrieved_at INTEGER NULL";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        if (!columns.Contains("schema_version"))
        {
            command.CommandText = $"ALTER TABLE {ObservationsTable} ADD COLUMN schema_version TEXT NULL";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    static async Task Execute(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // The store must be its own file: never the read-model database and never a Chronicle database.
    static string? ResolvePath(IConfiguration configuration)
    {
        var readModels = DataSource(configuration.GetConnectionString("Cratis"));
        var path = DataSource(configuration.GetConnectionString("Market"))
            ?? (readModels is not null && Path.GetDirectoryName(readModels) is { Length: > 0 } folder ? Path.Combine(folder, "market.db") : null);
        if (path is null) return null;

        path = Path.GetFullPath(path);
        var isReadModels = readModels is not null && Same(path, readModels);
        return isReadModels || IsChronicleDatabase(path, configuration["Storage:ChronicleDatabasePath"]) ? null : path;
    }

    // Chronicle names its databases <cluster>, <cluster>+es+<store> and <cluster>+es+<store>+<namespace>.
    static bool IsChronicleDatabase(string path, string? chronicle)
    {
        if (string.IsNullOrEmpty(chronicle) || !Path.IsPathFullyQualified(chronicle)) return false;

        var cluster = Path.GetFileNameWithoutExtension(chronicle);
        var name = Path.GetFileNameWithoutExtension(path);
        var sameFolder = Same(Path.GetDirectoryName(path) ?? string.Empty, Path.GetDirectoryName(Path.GetFullPath(chronicle)) ?? string.Empty);
        var sameName = name.Equals(cluster, StringComparison.OrdinalIgnoreCase) || name.StartsWith(cluster + "+", StringComparison.OrdinalIgnoreCase);
        return sameFolder && sameName;
    }

    static bool Same(string left, string right) => string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);

    static string? DataSource(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return null;
        try
        {
            var sqlite = new SqliteConnectionStringBuilder(connectionString);
            return sqlite.Mode != SqliteOpenMode.Memory && Path.IsPathFullyQualified(sqlite.DataSource) && Path.HasExtension(sqlite.DataSource)
                ? sqlite.DataSource
                : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}

/// <summary>DDL and table ownership for one registered analytics extension.</summary>
internal sealed record AnalyticsTableSet(IReadOnlyList<string> Tables, string Schema);

/// <summary>One raw observation: the minimum ask a source reported at an instant. Null means no ask, never zero.</summary>
public sealed record AnalyticalPoint(DateTimeOffset ObservedAt, long? MinAskCopper, ProviderId ProviderId)
{
    internal long? MedianAskCopper { get; init; }
}

/// <summary>
/// The minimum asks one source reported inside one hour or one UTC day, after the raw observations were pruned.
/// The range and the sample count are what is known; no single ask at an instant inside the bucket is.
/// </summary>
/// <param name="Start">Start of the bucket.</param>
/// <param name="Resolution">One hour or one day.</param>
/// <param name="Samples">Observations in the bucket, with or without an ask.</param>
/// <param name="Priced">Observations that had an ask.</param>
/// <param name="LowCopper">Lowest minimum ask, or null when no observation had one.</param>
/// <param name="MedianCopper">Median of the minimum asks. Null also when late observations were merged into the bucket, because the median is then unknown.</param>
/// <param name="HighCopper">Highest minimum ask.</param>
/// <param name="FirstObservedAt">Instant of the first observation in the bucket.</param>
/// <param name="LastObservedAt">Instant of the last observation in the bucket.</param>
/// <param name="ProviderId">The source.</param>
/// <param name="FirstPricedAt">Instant of the first observation that had an ask, or null when none had.</param>
/// <param name="LastPricedAt">Instant of the last observation that had an ask. Equal to <paramref name="LastObservedAt"/> when the bucket ended with an ask.</param>
public sealed record AnalyticalBucket(
    DateTimeOffset Start, TimeSpan Resolution, int Samples, int Priced, long? LowCopper, long? MedianCopper, long? HighCopper,
    DateTimeOffset FirstObservedAt, DateTimeOffset LastObservedAt, ProviderId ProviderId,
    DateTimeOffset? FirstPricedAt = null, DateTimeOffset? LastPricedAt = null)
{
    public DateTimeOffset End => Start + Resolution;
}

public sealed record AnalyticalSeries(AnalyticalPoint[] Raw, AnalyticalBucket[] Buckets)
{
    public static readonly AnalyticalSeries Empty = new([], []);

    internal IReadOnlyDictionary<ProviderId, DateTimeOffset>? PrunedThrough { get; init; }

    public bool IsEmpty => Raw.Length == 0 && Buckets.Length == 0;
}

/// <summary>The cutoffs of one source at the instant a prune is planned. All are starts of UTC days.</summary>
/// <param name="ProviderId">The source.</param>
/// <param name="RawBefore">Raw observations before this are aggregated and removed.</param>
/// <param name="HourlyBefore">Hourly buckets before this are removed; the daily buckets stay.</param>
/// <param name="DailyBefore">Daily buckets before this are removed, or null to keep them.</param>
public sealed record PrunePlan(ProviderId ProviderId, DateTimeOffset RawBefore, DateTimeOffset HourlyBefore, DateTimeOffset? DailyBefore);

/// <summary>A row count with the oldest and newest instant it covers, and a checksum over the instants and items of the rows.</summary>
public sealed record StoredRange(long Rows, DateTimeOffset? Oldest, DateTimeOffset? Newest, long Checksum);

/// <summary>
/// What one source has stored, the part of it that is older than the planned cutoffs, and the raw cutoff the last prune
/// of the source applied (null when it was never pruned).
/// </summary>
public sealed record SourceCounts(
    ProviderId ProviderId, StoredRange Raw, StoredRange Hourly, StoredRange Daily, StoredRange RawOld, StoredRange HourlyOld, StoredRange DailyOld,
    DateTimeOffset? PrunedThrough)
{
    public long Removable => RawOld.Rows + HourlyOld.Rows + DailyOld.Rows;
}

/// <summary>What a prune did for one source. A bucket that late observations were merged into counts as created.</summary>
public sealed record SourcePruned(ProviderId ProviderId, long RawRemoved, long HourlyCreated, long DailyCreated, long HourlyRemoved, long DailyRemoved);
