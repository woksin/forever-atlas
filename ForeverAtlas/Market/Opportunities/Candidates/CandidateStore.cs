using System.Text.Json;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;

using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Opportunities.Candidates;

internal sealed class CandidateStore(MarketAnalyticsStore analytics, TimeProvider clock)
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    // Candidate refreshes replace a scope atomically; don't let an older calculation overwrite a newer refresh.
    internal SemaphoreSlim RefreshGate { get; } = new(1, 1);

    internal async Task<IReadOnlyList<OpportunityCandidate>> Publish(WorkspaceId workspace, MarketKey market, MarketItemId? item,
        IReadOnlyList<OpportunityCandidate> rows, CancellationToken cancellationToken)
    {
        if (!analytics.IsAvailable) return [];
        await using var connection = await analytics.Open(cancellationToken);
        await using var transaction = connection.BeginTransaction(deferred: false);
        using var clear = connection.CreateCommand();
        clear.Transaction = transaction;
        clear.CommandText = $"""
            DELETE FROM {OpportunityTables.Candidate}
            WHERE workspace_id = $workspace AND market_key = $market AND ($item IS NULL OR item_id = $item OR expires_at <= $now)
            """;
        BindScope(clear, workspace, market);
        clear.Parameters.AddWithValue("$item", (object?)item?.Value.ToString("D") ?? DBNull.Value);
        var now = clock.GetUtcNow();
        clear.Parameters.AddWithValue("$now", now.ToUnixTimeMilliseconds());
        await clear.ExecuteNonQueryAsync(cancellationToken);

        var published = new List<OpportunityCandidate>();
        foreach (var row in rows.Where(row => row.WorkspaceId == workspace && row.MarketKey == market &&
                     (item is null || row.ItemId == item) && row.Evidence.ValidUntil > now && CanPersist(row)))
        {
            using var insert = Insert(connection, transaction, row);
            // The M2a deletion trigger ignores insertion into an erased workspace, including a late refresh.
            if (await insert.ExecuteNonQueryAsync(cancellationToken) == 1) published.Add(row);
        }
        await transaction.CommitAsync(cancellationToken);
        return published;
    }

    static bool CanPersist(OpportunityCandidate row) => !row.IsFixture && row.Evidence.Sources.Length > 0 &&
        row.Evidence.SnapshotIds.Contains(row.Evidence.SnapshotId, StringComparer.Ordinal) &&
        row.Evidence.Sources.Contains(row.Evidence.Source, StringComparer.Ordinal) &&
        row.Evidence.Sources.All(source => SourceRights.CanPersist(new ProviderId(source), SourceCapabilities.DerivedPersistence));

    static SqliteCommand Insert(SqliteConnection connection, SqliteTransaction transaction, OpportunityCandidate row)
    {
        var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = $"""
            INSERT INTO {OpportunityTables.Candidate} (workspace_id, market_key, item_id, strategy, status, reason,
                generated_at, expires_at, payload_json, lineage_json)
            VALUES ($workspace, $market, $item, $strategy, $status, $reason, $generated, $expires, $payload, $lineage)
            """;
        BindScope(insert, row.WorkspaceId, row.MarketKey);
        insert.Parameters.AddWithValue("$item", row.ItemId.Value.ToString("D"));
        insert.Parameters.AddWithValue("$strategy", row.Strategy);
        insert.Parameters.AddWithValue("$status", row.Status);
        insert.Parameters.AddWithValue("$reason", row.Reason);
        insert.Parameters.AddWithValue("$generated", row.EvaluatedAt.ToUnixTimeMilliseconds());
        insert.Parameters.AddWithValue("$expires", row.Evidence.ValidUntil.ToUnixTimeMilliseconds());
        insert.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(row, _json));
        insert.Parameters.AddWithValue("$lineage", JsonSerializer.Serialize(row.Evidence, _json));
        return insert;
    }

    static void BindScope(SqliteCommand command, WorkspaceId workspace, MarketKey market)
    {
        command.Parameters.AddWithValue("$workspace", workspace.Value.ToString("D"));
        command.Parameters.AddWithValue("$market", market.Value);
    }
}
