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

    internal async Task<OpportunityCandidate[]> ReadForAi(WorkspaceId workspace, MarketKey market, int offset, int limit,
        CancellationToken cancellationToken)
    {
        if (offset is < 0 or > 1_980) throw new ArgumentOutOfRangeException(nameof(offset));
        if (limit is < 1 or > 21) throw new ArgumentOutOfRangeException(nameof(limit));
        await using var connection = await analytics.OpenExisting(cancellationToken, [OpportunityTables.Candidate]);
        if (connection is null) return [];
        var now = clock.GetUtcNow();
        connection.CreateFunction<string, bool>("candidate_may_be_shown", payload =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return CanReadForAi(JsonSerializer.Deserialize<OpportunityCandidate>(payload, _json), workspace, market, now);
        });

        using var query = connection.CreateCommand();
        query.CommandText = $"""
            SELECT payload_json FROM {OpportunityTables.Candidate}
            WHERE workspace_id = $workspace AND market_key = $market AND expires_at > $now
                AND candidate_may_be_shown(payload_json)
            ORDER BY generated_at DESC, item_id, strategy
            LIMIT $limit OFFSET $offset
            """;
        BindScope(query, workspace, market);
        query.Parameters.AddWithValue("$now", now.ToUnixTimeMilliseconds());
        query.Parameters.AddWithValue("$limit", limit);
        query.Parameters.AddWithValue("$offset", offset);
        using var rows = await query.ExecuteReaderAsync(cancellationToken);
        var result = new List<OpportunityCandidate>(limit);
        while (await rows.ReadAsync(cancellationToken))
            result.Add(JsonSerializer.Deserialize<OpportunityCandidate>(rows.GetString(0), _json)!);
        return result.ToArray();
    }

    static bool CanReadForAi(OpportunityCandidate? row, WorkspaceId workspace, MarketKey market, DateTimeOffset now) =>
        row is { IsFixture: false, Evidence: { } evidence } && row.WorkspaceId == workspace && row.MarketKey == market &&
        row.EvaluatedAt <= now && evidence.RetrievedAt <= now && evidence.ValidUntil > now && CanShowToAi(evidence);

    internal static bool CanShowToAi(CandidateEvidence evidence) => evidence.Sources is { Length: > 0 } &&
        evidence.Sources.Contains(evidence.Source, StringComparer.Ordinal) &&
        evidence.SnapshotIds?.Contains(evidence.SnapshotId, StringComparer.Ordinal) == true &&
        evidence.Sources.All(source => SourceRights.CanShowToAi(new(source), SourceCapabilities.DerivedPersistence) &&
            SourceRights.CanShowToAi(new(source), SourceCapabilities.ObservedAt)) &&
        (evidence.Coverage switch
        {
            nameof(BookCoverage.SummaryOnly) => SourceRights.CanShowToAi(new(evidence.Source), SourceCapabilities.ItemSummary),
            // Candidate lineage does not identify the execution mode, so require both depth grants.
            nameof(BookCoverage.Complete) or nameof(BookCoverage.Partial) =>
                SourceRights.CanShowToAi(new(evidence.Source), SourceCapabilities.AggregateDepth) &&
                SourceRights.CanShowToAi(new(evidence.Source), SourceCapabilities.ExecutableLots),
            _ => false
        });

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
