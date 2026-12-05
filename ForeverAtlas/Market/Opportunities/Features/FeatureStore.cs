using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Opportunities.Features;

/// <summary>Writes the disposable latest feature projection to the migrated market analytics database.</summary>
internal sealed class FeatureStore(MarketAnalyticsStore analytics)
{
    const string WriteFeature = """
        INSERT INTO market_feature (workspace_id, market_key, item_id, as_of, reference_unit_copper, observation_count,
            distinct_days, warming_up, regime, current_lowest_unit_copper, discount_to_reference_percent, refill_units_per_hour,
            regime_reason, lineage_json)
        VALUES ($workspace, $market, $item, $asOf, $reference, $observations,
            $days, $warming, $regime, $lowest, $discount, $refill, $reason, $lineage)
        ON CONFLICT (workspace_id, market_key, item_id) DO UPDATE SET
            as_of = excluded.as_of, reference_unit_copper = excluded.reference_unit_copper,
            observation_count = excluded.observation_count, distinct_days = excluded.distinct_days, warming_up = excluded.warming_up,
            regime = excluded.regime, current_lowest_unit_copper = excluded.current_lowest_unit_copper,
            discount_to_reference_percent = excluded.discount_to_reference_percent, refill_units_per_hour = excluded.refill_units_per_hour,
            regime_reason = excluded.regime_reason, lineage_json = excluded.lineage_json
        WHERE excluded.as_of >= market_feature.as_of
          AND json_extract(excluded.lineage_json, '$.newestObservedAt') >= json_extract(market_feature.lineage_json, '$.newestObservedAt')
        """;

    const string WriteRegime = """
        INSERT INTO market_regime (workspace_id, market_key, item_id, as_of, regime, regime_reason, lineage_json)
        VALUES ($workspace, $market, $item, $asOf, $regime, $reason, $lineage)
        ON CONFLICT (workspace_id, market_key, item_id, as_of) DO UPDATE SET
            regime = excluded.regime, regime_reason = excluded.regime_reason, lineage_json = excluded.lineage_json
        """;

    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal async Task<IReadOnlyList<MarketFeatureSnapshot>> Record(IReadOnlyList<CalculatedFeature> features, CancellationToken cancellationToken)
    {
        var permitted = features.Where(CanPersist).ToArray();
        if (permitted.Length == 0) return [];

        await using var connection = await analytics.Open(cancellationToken);
        await using var transaction = connection.BeginTransaction(deferred: false);
        var published = new List<MarketFeatureSnapshot>(permitted.Length);
        foreach (var feature in permitted)
        {
            if (!await WriteSnapshot(connection, transaction, feature.Snapshot, cancellationToken)) continue;
            await WriteAssessment(connection, transaction, feature, cancellationToken);
            published.Add(feature.Snapshot);
        }
        await transaction.CommitAsync(cancellationToken);
        return published.AsReadOnly();
    }

    static bool CanPersist(CalculatedFeature feature) => feature.Snapshot.Lineage.Sources is { Count: > 0 } sources &&
        sources.All(source => SourceRights.CanPersist(source, SourceCapabilities.DerivedPersistence));

    static async Task<bool> WriteSnapshot(SqliteConnection connection, SqliteTransaction transaction, MarketFeatureSnapshot feature,
        CancellationToken cancellationToken)
    {
        await using var command = CommandFor(connection, transaction, feature, WriteFeature, feature.AsOf);
        command.Parameters.AddWithValue("$reference", DbValue(feature.ReferenceUnitCopper));
        command.Parameters.AddWithValue("$observations", feature.ObservationCount);
        command.Parameters.AddWithValue("$days", feature.DistinctDays);
        command.Parameters.AddWithValue("$warming", feature.WarmingUp ? 1 : 0);
        command.Parameters.AddWithValue("$lowest", DbValue(feature.CurrentLowestUnitCopper));
        command.Parameters.AddWithValue("$discount", DbValue(feature.DiscountToReferencePercent?.ToString(CultureInfo.InvariantCulture)));
        command.Parameters.AddWithValue("$refill", DbValue(feature.RefillUnitsPerHour?.ToString(CultureInfo.InvariantCulture)));
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    static async Task WriteAssessment(SqliteConnection connection, SqliteTransaction transaction, CalculatedFeature feature,
        CancellationToken cancellationToken)
    {
        await using var command = CommandFor(connection, transaction, feature.Snapshot, WriteRegime, feature.RegimeAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    static SqliteCommand CommandFor(SqliteConnection connection, SqliteTransaction transaction, MarketFeatureSnapshot feature, string sql, DateTimeOffset at)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$workspace", feature.Workspace.Value.ToString("D"));
        command.Parameters.AddWithValue("$market", feature.Market.Value);
        command.Parameters.AddWithValue("$item", feature.Item.Value.ToString("D"));
        command.Parameters.AddWithValue("$asOf", at.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$regime", (int)feature.Regime);
        command.Parameters.AddWithValue("$reason", DbValue(feature.RegimeReason));
        command.Parameters.AddWithValue("$lineage", JsonSerializer.Serialize(new
        {
            sources = feature.Lineage.Sources.Select(source => source.Value),
            snapshotIds = feature.Lineage.SnapshotIds,
            oldestObservedAt = feature.Lineage.OldestObservedAt.ToUnixTimeMilliseconds(),
            newestObservedAt = feature.Lineage.NewestObservedAt.ToUnixTimeMilliseconds(),
            // Only the latest item projection carries demand. Regime history must not retain old prep evidence.
            demandWindows = sql == WriteFeature && feature.DemandWindows.Count > 0 ? feature.DemandWindows : null
        }, _json));
        return command;
    }

    static object DbValue(object? value) => value ?? DBNull.Value;
}
