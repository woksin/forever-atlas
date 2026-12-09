using System.Text.Json;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Opportunities.Backtesting;

internal sealed class BacktestStore(MarketAnalyticsStore store)
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    internal async Task<ReplayScorecard?> Record(WorkspaceId workspace, MarketKey market, MarketItemId item, string fixtureVersion,
        ReplayScorecard scorecard, IReadOnlyList<ReplayCutoff> outcomes, CancellationToken cancellationToken)
    {
        if (!store.IsAvailable || !FixtureReplay.IsPermitted || outcomes.Count == 0) return null;

        var workspaceKey = workspace.Value.ToString("D");
        var itemKey = item.Value.ToString("D");
        var runKey = MarketIdentifier.For(FixtureReplay.ModelVersion, workspaceKey, market.Value, itemKey, fixtureVersion).ToString("D");
        await using var connection = await store.Open(cancellationToken);
        using var transaction = connection.BeginTransaction(deferred: false);
        using var claim = connection.CreateCommand();
        claim.Transaction = transaction;
        claim.CommandText = $"""
            INSERT INTO {OpportunityTables.ModelRun} (run_key, workspace_id, market_key, item_id, model_version, source_id, fixture_version, scorecard_json)
            VALUES ($run, $workspace, $market, $item, $model, $source, $fixture, $score)
            ON CONFLICT (run_key) DO NOTHING
            """;
        claim.Parameters.AddWithValue("$run", runKey);
        claim.Parameters.AddWithValue("$workspace", workspaceKey);
        claim.Parameters.AddWithValue("$market", market.Value);
        claim.Parameters.AddWithValue("$item", itemKey);
        claim.Parameters.AddWithValue("$model", FixtureReplay.ModelVersion);
        claim.Parameters.AddWithValue("$source", FixtureReplay.Source);
        claim.Parameters.AddWithValue("$fixture", fixtureVersion);
        claim.Parameters.AddWithValue("$score", JsonSerializer.Serialize(scorecard, _json));
        if (await claim.ExecuteNonQueryAsync(cancellationToken) == 0)
            return await ReadScorecard(connection, transaction, runKey, cancellationToken);

        await WriteOutcomes(connection, transaction, runKey, outcomes, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return scorecard;
    }

    static async Task<ReplayScorecard?> ReadScorecard(SqliteConnection connection, SqliteTransaction transaction,
        string runKey, CancellationToken cancellationToken)
    {
        using var query = connection.CreateCommand();
        query.Transaction = transaction;
        query.CommandText = $"SELECT scorecard_json FROM {OpportunityTables.ModelRun} WHERE run_key = $run";
        query.Parameters.AddWithValue("$run", runKey);
        return await query.ExecuteScalarAsync(cancellationToken) is string json ? JsonSerializer.Deserialize<ReplayScorecard>(json, _json) : null;
    }

    static async Task WriteOutcomes(SqliteConnection connection, SqliteTransaction transaction, string runKey,
        IReadOnlyList<ReplayCutoff> outcomes, CancellationToken cancellationToken)
    {
        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = $"""
            INSERT INTO {OpportunityTables.BacktestOutcome} (run_key, cutoff, snapshot_id, status, result_json)
            VALUES ($run, $cutoff, $snapshot, $status, $result)
            """;
        insert.Parameters.AddWithValue("$run", runKey);
        var cutoff = insert.Parameters.Add("$cutoff", SqliteType.Integer);
        var snapshot = insert.Parameters.Add("$snapshot", SqliteType.Text);
        var status = insert.Parameters.Add("$status", SqliteType.Text);
        var result = insert.Parameters.Add("$result", SqliteType.Text);
        foreach (var outcome in outcomes)
        {
            cutoff.Value = outcome.Cutoff.ToUnixTimeMilliseconds();
            snapshot.Value = outcome.SnapshotId;
            status.Value = outcome.Status;
            result.Value = JsonSerializer.Serialize(outcome, _json);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
