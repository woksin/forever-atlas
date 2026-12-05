using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.Json;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal sealed class ErasureStores(IEventStore store, MarketAnalyticsStore analytics, AnalyticsBookHistory history,
    PlayersMetStore players, ConversationStore conversations, SourceIndexStore index)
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
        try { if (await PurgeMarket(workspace, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores); }
        catch when (!token.IsCancellationRequested) { ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores); }

        try
        {
            if (await players.Locked(() =>
            {
                players.DeleteWorkspace(workspace);
                return Task.FromResult(players.Workspaces().Contains(workspace));
            }, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);
        }
        catch when (!token.IsCancellationRequested) { ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores); }

        try
        {
            await conversations.DeleteWorkspace(workspace);
            if (conversations.HasWorkspaceFiles(workspace)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores);
        }
        catch when (!token.IsCancellationRequested) { ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores); }

        try { if (await index.RemoveWorkspace(workspace, token)) ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores); }
        catch when (!token.IsCancellationRequested) { ErasureJob.Add(residuals, ErasureResidual.WorkspaceDerivedStores); }

        var keys = plan.Sources.Where(source => source.Exclusive).Select(source => source.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        keys.Add(workspace.ToString("D"));
        foreach (var model in _readModels)
        {
            token.ThrowIfCancellationRequested();
            // Passive read models have no materialized store and are checked by event read-back instead.
            if (!store.Projections.HasFor(model) && !store.Reducers.HasFor(model)) continue;
            if (model.IsDefined(typeof(PassiveAttribute), false)) continue;
            try
            {
                if (await (Task<bool>)_check.MakeGenericMethod(model).Invoke(null, [store.ReadModels.Materialized, keys, token])!)
                    ErasureJob.Add(residuals, ErasureResidual.WorkspaceReadModels);
            }
            catch when (!token.IsCancellationRequested) { ErasureJob.Add(residuals, ErasureResidual.WorkspaceReadModels); }
        }
    }

    async Task<bool> PurgeMarket(Guid workspace, CancellationToken token)
    {
        if (!analytics.IsAvailable) return true;
        // Installs the pre-existing write barrier and performs the app's logical cleanup first.
        await history.DeleteWorkspace(workspace, token);
        await using var connection = await analytics.Open(token);
        using var transaction = connection.BeginTransaction(deferred: false);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$workspace", workspace.ToString("D"));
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
