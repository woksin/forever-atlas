using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Selling.Outcomes;

/// <summary>Local sidecar for the ingestion time of first-seen outcomes and Journalator rows, with no copied payloads.</summary>
internal sealed class SellingEvidenceClock(MarketAnalyticsStore store)
{
    internal const string Journalator = "journalator";
    internal const string AtlasMail = "atlas-mail";

    internal async Task Record(WorkspaceId workspace, string source, IEnumerable<Guid> keys, DateTimeOffset ingestedAt,
        CancellationToken cancellationToken)
    {
        if (!store.IsAvailable || workspace == WorkspaceId.NotSet) return;
        await using var connection = await store.Open(cancellationToken);
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""
            INSERT INTO {OpportunityTables.SellingEvidence} (workspace_id, source_id, evidence_id, ingested_at)
            VALUES ($workspace, $source, $key, $at)
            ON CONFLICT (workspace_id, source_id, evidence_id) DO NOTHING
            """;
        command.Parameters.AddWithValue("$workspace", workspace.Value.ToString("D"));
        command.Parameters.AddWithValue("$source", source);
        // Preserve sub-millisecond ordering at a cutoff; truncating to milliseconds can admit a later import.
        command.Parameters.AddWithValue("$at", ingestedAt.UtcTicks);
        var keyParameter = command.Parameters.Add("$key", SqliteType.Text);
        foreach (var key in keys)
        {
            keyParameter.Value = key.ToString("D");
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Filter before source precedence, name resolution or outcome counting. No ingestion row means unknown.</summary>
    internal async Task<AuctionOutcomeHistory.OutcomeEvidence> KnownAt(AuctionOutcomeHistory.OutcomeEvidence current,
        DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        var known = new HashSet<(string Source, Guid Key)>();
        if (current.Workspace is { IsDeleted: false, IsDemo: false } workspace)
        {
            await using var connection = await store.OpenExisting(cancellationToken, [OpportunityTables.SellingEvidence]);
            if (connection is not null)
            {
                using var query = connection.CreateCommand();
                query.CommandText = $"""
                    SELECT source_id, evidence_id FROM {OpportunityTables.SellingEvidence}
                    WHERE workspace_id = $workspace AND ingested_at <= $cutoff
                    """;
                query.Parameters.AddWithValue("$workspace", workspace.Id.Value.ToString("D"));
                query.Parameters.AddWithValue("$cutoff", cutoff.UtcTicks);
                using var rows = await query.ExecuteReaderAsync(cancellationToken);
                while (await rows.ReadAsync(cancellationToken)) known.Add((rows.GetString(0), rows.GetGuid(1)));
            }
        }

        return current with
        {
            Book = current.Book is { } book ? book with { Logs = book.Logs.Select(log => log with
            {
                Rows = log.Rows.Where(row => row.At <= cutoff && known.Contains((Journalator, row.Key))).ToArray()
            }).Where(log => log.Rows.Length != 0).ToArray() } : null,
            Invoices = current.Invoices.Where(row => row.ObservedAt <= cutoff && known.Contains((AtlasMail, row.Id.Value))).ToArray(),
            Returns = current.Returns.Where(row => row.ObservedAt <= cutoff && known.Contains((AtlasMail, row.Id.Value))).ToArray()
        };
    }
}
