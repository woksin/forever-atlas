using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.Json;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Settings.Blizzard.Profile;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Settings.Storage.Backups;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal sealed class ErasureStores(IEventStore store, MarketAnalyticsStore analytics, AnalyticsBookHistory history,
    PlayersMetStore players, GroupMembersStore members, LootRulesPrivate loot, ProfileStore profiles, ConversationStore conversations, SourceIndexStore index, WorkspaceBackups backups, ProfileFlow blizzard)
{
    static readonly JsonSerializerOptions _json = new() { ReferenceHandler = ReferenceHandler.IgnoreCycles };
    static readonly MethodInfo _check = typeof(ErasureStores).GetMethod(nameof(ContainsOwnedRows), BindingFlags.Static | BindingFlags.NonPublic)!;
    static readonly Type[] _readModels = typeof(ErasureStores).Assembly.GetTypes().Where(type => type.IsDefined(typeof(ReadModelAttribute), false)).ToArray();
    static readonly string[] _workspaceTables =
    [
        OpportunityTables.Level, OpportunityTables.Lot, OpportunityTables.ModelRun, OpportunityTables.SellingEvidence,
        OpportunityTables.Candidate, OpportunityTables.Regime, OpportunityTables.Feature, OpportunityTables.Observation
    ];

    internal async Task PurgeAndVerify(Guid workspace, WorkspaceErasureSourcesPlanned plan, Dictionary<ErasureResidual, int> residuals, CancellationToken token)
    {
        // ReplayPartition provides no completion acknowledgement. Verify the durable outputs
        // instead: the index, Players Met, conversations and market history below, and the sealed
        // backtest event streams in ReadBack. An unknown output cannot be counted as repaired.
        var exclusiveSources = plan.Sources.Where(source => source.Exclusive).Select(source => source.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var repair in plan.Repairs.Where(repair => repair.Kind == RepairKind.Reactor))
        {
            var verifiedByReadBack = repair.ObserverId switch
            {
                "execute-forecast-backtest" => repair.Sources.All(exclusiveSources.Contains),
                WorkspaceSourceIndex.Id or "maintain-private-players-met" or "maintain-private-group-members" or "maintain-private-loot-decisions" or "maintain-private-council-profiles" or "delete-advisor-workspace-conversations" or
                    "delete-blizzard-workspace-profile" or "project-opportunity-book-history" or "capture-selling-evidence-ingestion" => true,
                _ => false
            };
            if (!verifiedByReadBack) throw new ErasureRefused(ErasureFailure.OperationFailed);
        }

        // Restore points contain workspace-owned data; no erasure may complete without verified removal.
        await backups.Erase(workspace, token);
        await blizzard.RemoveWorkspace(workspace, token);
        if (await PurgeMarket(workspace, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);
        if (await players.Locked(() =>
        {
            players.DeleteWorkspace(workspace);
            return Task.FromResult(players.Workspaces().Contains(workspace));
        }, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);
        if (await members.Locked(() =>
        {
            members.DeleteWorkspace(workspace);
            return Task.FromResult(members.Workspaces().Contains(workspace));
        }, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);

        if (!await members.Locked(() => Task.FromResult(loot.Erase(workspace)), token))
            ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);

        if (!await members.Locked(() => Task.FromResult(profiles.Erase(workspace)), token))
            ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);

        // DeleteWorkspace refuses directories containing other files; read back rather than
        // treating the refusal itself as evidence of a residual.
        try { await conversations.DeleteWorkspace(workspace); }
        catch (IOException) { if (!conversations.HasWorkspaceFiles(workspace)) throw; }
        if (conversations.HasWorkspaceFiles(workspace)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);
        if (await index.RemoveWorkspace(workspace, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);

        var keys = plan.Sources.Where(source => source.Exclusive).Select(source => source.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        keys.Add(workspace.ToString("D"));
        foreach (var model in _readModels)
        {
            token.ThrowIfCancellationRequested();
            // Passive read models have no materialized store and are checked by event read-back instead.
            if (!store.Projections.HasFor(model) && !store.Reducers.HasFor(model)) continue;
            if (model.IsDefined(typeof(PassiveAttribute), false)) continue;
            if (await (Task<bool>)_check.MakeGenericMethod(model).Invoke(null, [store.ReadModels.Materialized, keys, token])!)
                ErasureJob.Add(residuals, ErasureResidual.WorkspaceReadModels);
        }
    }

    async Task<bool> PurgeMarket(Guid workspace, CancellationToken token)
    {
        if (!analytics.IsAvailable) throw new ErasureRefused(ErasureFailure.OperationFailed);
        // Installs the pre-existing write barrier and performs the app's logical cleanup first.
        await history.DeleteWorkspace(workspace, token);
        await using var connection = await analytics.Open(token);
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$workspace", workspace.ToString("D"));
        command.CommandText = $"SELECT COUNT(*) FROM {OpportunityTables.RemovedWorkspace} WHERE workspace_id = $workspace";
        if ((long)(await command.ExecuteScalarAsync(token))! != 1) throw new ErasureRefused(ErasureFailure.OperationFailed);
        // Orphans cannot be attributed safely; count as residual rather than delete across workspaces.
        command.CommandText = $"SELECT COUNT(*) FROM {OpportunityTables.BacktestOutcome} WHERE NOT EXISTS (SELECT 1 FROM {OpportunityTables.ModelRun} AS model WHERE model.run_key = {OpportunityTables.BacktestOutcome}.run_key)";
        var residual = (long)(await command.ExecuteScalarAsync(token))! != 0;
        foreach (var table in _workspaceTables)
        {
            command.CommandText = $"DELETE FROM {table} WHERE workspace_id = $workspace";
            await command.ExecuteNonQueryAsync(token);
            command.CommandText = $"SELECT COUNT(*) FROM {table} WHERE workspace_id = $workspace";
            residual |= (long)(await command.ExecuteScalarAsync(token))! != 0;
        }
        await transaction.CommitAsync(token);
        return residual;
    }

    static async Task<bool> ContainsOwnedRows<T>(IMaterializedReadModels models, HashSet<string> keys, CancellationToken token)
    {
        const int pageSize = 100;
        for (var offset = 0; ; offset += pageSize)
        {
            token.ThrowIfCancellationRequested();
            var batch = (await models.GetInstances<T>(offset, pageSize)).ToArray();
            foreach (var row in batch)
                if (ContainsKey(JsonSerializer.SerializeToElement(row, _json), keys)) return true;
            if (batch.Length < pageSize) return false;
        }
    }

    static bool ContainsKey(JsonElement value, HashSet<string> keys) => value.ValueKind switch
    {
        JsonValueKind.Object => value.EnumerateObject().Any(property => keys.Contains(property.Name) || ContainsKey(property.Value, keys)),
        JsonValueKind.Array => value.EnumerateArray().Any(item => ContainsKey(item, keys)),
        JsonValueKind.String => value.GetString() is { } text && keys.Contains(text),
        _ => false
    };
}
