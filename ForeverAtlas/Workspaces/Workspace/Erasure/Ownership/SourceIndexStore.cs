using System.Collections.Concurrent;
using System.Reflection;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Observation;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Progression.CombatLogs.Importing;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

internal sealed class SourceIndexStore(MarketAnalyticsStore database)
{
    const string Schema = """
        CREATE TABLE IF NOT EXISTS workspace_source (
            workspace_id TEXT NOT NULL, event_source_id TEXT NOT NULL,
            first_seq INTEGER NOT NULL, last_seq INTEGER NOT NULL, ownership INTEGER NOT NULL,
            PRIMARY KEY (workspace_id, event_source_id)
        );
        CREATE INDEX IF NOT EXISTS workspace_source_by_source ON workspace_source(event_source_id);
        CREATE TABLE IF NOT EXISTS workspace_source_erased (workspace_id TEXT PRIMARY KEY);
        """;

    static readonly ConcurrentDictionary<Type, PropertyInfo[]> _workspaceProperties = new();

    internal async Task Index(EventBatch batch)
    {
        await using var connection = await Open(default);
        using var transaction = connection.BeginTransaction();
        foreach (var entry in batch)
        {
            var source = entry.Context.EventSourceId.Value;
            if (entry.Event is WorkspaceSourceRetired or WorkspaceDeleted) continue;
            foreach (var (workspace, ownedSource) in Bindings(entry.Event, source))
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT INTO workspace_source(workspace_id, event_source_id, first_seq, last_seq, ownership)
                        SELECT $workspace, $source, $seq, $seq, $ownership
                        WHERE NOT EXISTS (SELECT 1 FROM workspace_source_erased WHERE workspace_id = $workspace)
                        ON CONFLICT(workspace_id, event_source_id) DO UPDATE SET
                            first_seq = MIN(first_seq, excluded.first_seq),
                            last_seq = MAX(last_seq, excluded.last_seq),
                            ownership = MAX(ownership, excluded.ownership)
                    """;
                command.Parameters.AddWithValue("$workspace", workspace.ToString("D"));
                command.Parameters.AddWithValue("$source", ownedSource);
                command.Parameters.AddWithValue("$seq", checked((long)entry.Context.SequenceNumber.Value));
                command.Parameters.AddWithValue("$ownership", (int)EventOwnershipRules.ById[entry.Context.EventType.Id.Value]);
                await command.ExecuteNonQueryAsync();
            }
        }
        await transaction.CommitAsync();
    }

    internal async Task<Dictionary<string, HashSet<Guid>>> Owners(CancellationToken cancellationToken)
    {
        await using var connection = await Open(cancellationToken);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT event_source_id, workspace_id FROM workspace_source";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var owners = new Dictionary<string, HashSet<Guid>>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            var source = reader.GetString(0);
            if (!owners.TryGetValue(source, out var workspaces)) owners[source] = workspaces = [];
            workspaces.Add(Guid.Parse(reader.GetString(1)));
        }
        return owners;
    }

    internal async Task<Guid[]> WorkspacesFor(string source)
    {
        if (!database.IsAvailable) return [];
        await using var connection = await Open(default);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT workspace_id FROM workspace_source WHERE event_source_id = $source LIMIT 2";
        command.Parameters.AddWithValue("$source", source);
        await using var reader = await command.ExecuteReaderAsync();
        var workspaces = new List<Guid>();
        while (await reader.ReadAsync()) workspaces.Add(Guid.Parse(reader.GetString(0)));
        return [.. workspaces];
    }

    internal static IEnumerable<Guid> Workspaces(object value, string source)
    {
        if ((value is WorkspaceCreated or WorkspaceDeleted) && Guid.TryParse(source, out var workspace)) yield return workspace;
        var properties = _workspaceProperties.GetOrAdd(value.GetType(), static type => type.GetProperties()
            .Where(property => property.PropertyType == typeof(WorkspaceId) && property.GetIndexParameters().Length == 0).ToArray());
        foreach (var property in properties)
            if (property.GetValue(value) is WorkspaceId { Value: var id } && id != Guid.Empty) yield return id;
    }

    internal static IEnumerable<(Guid Workspace, string Source)> Bindings(object value, string source)
    {
        foreach (var workspace in Workspaces(value, source)) yield return (workspace, source);
        if (!Guid.TryParse(source, out var workspaceId) || workspaceId == Guid.Empty) yield break;
        IEnumerable<Guid> related = value switch
        {
            WorkspaceImportIndexed imported => imported.CharacterIds.Append(imported.BatchId.Value),
            WorkspaceProductionPlanIndexed plan => [plan.PlanId],
            WorkspaceItemInfoIndexed catalog => catalog.Items.Select(item => item.Id),
            WorkspaceCombatLogIndexed log => [log.ReceiptId],
            WorkspaceFarmSessionIndexed farm => [farm.Entry.StreamId],
            WorkspaceAlertIndexed alert => [alert.AlertId.Value],
            WorkspaceLootWindowsIndexed loot => loot.Ids,
            WorkspaceWeekBlockIndexed block => [block.BlockId],
            WorkspaceRecurringReminderIndexed reminder => [reminder.ReminderId],
            WorkspaceGdkpCashIndexed cash => [cash.EntryId],
            _ => []
        };
        foreach (var id in related.Where(id => id != Guid.Empty)) yield return (workspaceId, id.ToString("D"));
    }

    internal async Task<bool> RemoveWorkspace(Guid workspace, CancellationToken token)
    {
        await using var connection = await Open(token);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        // Install the write barrier in the same transaction: a late reactor replay cannot restore purged rows.
        command.CommandText = """
            INSERT OR IGNORE INTO workspace_source_erased (workspace_id) VALUES ($workspace);
            DELETE FROM workspace_source WHERE workspace_id = $workspace;
            """;
        command.Parameters.AddWithValue("$workspace", workspace.ToString("D"));
        await command.ExecuteNonQueryAsync(token);
        command.CommandText = "SELECT COUNT(*) FROM workspace_source WHERE workspace_id = $workspace";
        var remaining = (long)(await command.ExecuteScalarAsync(token))!;
        command.CommandText = "SELECT COUNT(*) FROM workspace_source_erased WHERE workspace_id = $workspace";
        if ((long)(await command.ExecuteScalarAsync(token))! != 1) throw new IOException("The workspace source index write barrier is missing.");
        await transaction.CommitAsync(token);
        return remaining != 0;
    }

    async Task<SqliteConnection> Open(CancellationToken cancellationToken)
    {
        var connection = await database.Open(cancellationToken);
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = Schema;
            await command.ExecuteNonQueryAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
