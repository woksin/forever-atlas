using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Connector;

internal sealed record PendingWorkspaceErasure(Guid WorkspaceId, Guid ErasureId);

internal sealed class WorkspaceErasureCleanup(ConnectorSettings settings, string configPath, AppClient app)
{
    static readonly TimeSpan _pollInterval = TimeSpan.FromMinutes(1);
    long? _lastPoll;
    static readonly (string Name, string Binding)[] _generated =
    [
        ("Agenda", "ForeverAtlasAgenda"), ("AlsoOn", "ForeverAtlasAlsoOn"), ("Goals", "ForeverAtlasGoals"),
        ("Mail", "ForeverAtlasMail"), ("RaidPrep", "ForeverAtlasRaidPrep"), ("Recommendations", "ForeverAtlasRecommendations"),
        ("Route", "ForeverAtlasRoute"), ("Sell", "ForeverAtlasSell"), ("SellHints", "ForeverAtlasSellHints"),
        ("Shopping", "ForeverAtlasShopping"), ("Targets", "ForeverAtlasTargets"), ("OpportunityChecklist", "opportunityChecklist")
    ];

    internal static async Task<ConnectorSettings> ForCleanupReceipt(ConnectorSettings settings, string configPath, CancellationToken token)
    {
        if (settings.WorkspaceId != Guid.Empty) return settings;
        var path = configPath + ".erasure-receipt";
        LocalFiles.VerifyNoLinks(path);
        if (!File.Exists(path)) return settings;
        var receipt = JsonSerializer.Deserialize<CleanupReceipt>(await LocalFiles.Read(path, 4096, token), ConnectorSettings.Json)
            ?? throw new InvalidDataException("Invalid cleanup receipt.");
        return settings with { WorkspaceId = receipt.WorkspaceId };
    }

    internal async Task<bool> StopIfErased(string cursorPath, CancellationToken token)
    {
        if (_lastPoll is { } lastPoll && TimeProvider.System.GetElapsedTime(lastPoll) < _pollInterval) return false;
        _lastPoll = TimeProvider.System.GetTimestamp();
        var receiptPath = configPath + ".erasure-receipt";
        LocalFiles.VerifyNoLinks(receiptPath);
        if (File.Exists(receiptPath))
        {
            var existing = JsonSerializer.Deserialize<CleanupReceipt>(await LocalFiles.Read(receiptPath, 4096, token), ConnectorSettings.Json)
                ?? throw new InvalidDataException("Invalid cleanup receipt.");
            if (settings.WorkspaceId != Guid.Empty && settings.WorkspaceId != existing.WorkspaceId)
                throw new InvalidDataException("The cleanup receipt does not match the configured workspace.");
            await ClearAndConfirm(existing, receiptPath, token);
            return true;
        }
        if (settings.WorkspaceId == Guid.Empty) return true;
        PendingWorkspaceErasure? pending;
        try { pending = await app.PendingErasure(token); }
        catch (Exception error) when (!token.IsCancellationRequested && Errors.IsExpected(error)) { return false; }
        if (pending is null || pending.WorkspaceId != settings.WorkspaceId || pending.ErasureId == Guid.Empty) return false;

        var removed = 0;
        var skipped = 0;
        if (GeneratedAddonFile.ConfinedAddonDirectory(settings) is { } addon)
        {
            foreach (var (name, binding) in _generated)
            {
                try
                {
                    var path = LocalFiles.Confined(addon, $"Generated/{name}.lua");
                    if (!File.Exists(path)) continue;
                    var content = LocalFiles.Utf8.GetString(await LocalFiles.Read(path, 256 * 1024, token));
                    if (!MatchesScope(content, binding, settings.WorkspaceId)) { skipped++; continue; }
                    LocalFiles.VerifyNoLinks(path, requireExisting: true);
                    File.Delete(path);
                    removed++;
                }
                catch (Exception error) when (!token.IsCancellationRequested && Errors.IsExpected(error)) { skipped++; }
            }
        }
        await Synchronization.RemoveWorkspaceCursor(settings, cursorPath, token);
        foreach (var name in GeneratedCaches.Names)
        {
            try { await CacheWriteCursor.RemoveForWorkspace(settings, cursorPath, name, token); }
            catch (Exception error) when (!token.IsCancellationRequested && Errors.IsExpected(error)) { skipped++; }
        }
        var receipt = new CleanupReceipt(pending.WorkspaceId, pending.ErasureId, removed, skipped);
        await LocalFiles.Replace(receiptPath, JsonSerializer.Serialize(receipt, ConnectorSettings.Json), token);
        await ClearAndConfirm(receipt, receiptPath, token);
        return true;
    }

    async Task ClearAndConfirm(CleanupReceipt receipt, string receiptPath, CancellationToken token)
    {
        var cleared = settings with
        {
            WorkspaceId = Guid.Empty, AgendaScope = null, AlsoOnScope = null, GoalsScope = null, MailScope = null,
            OpportunityChecklistScope = null, RaidPrepScope = null, RecommendationsScope = null, SellScope = null,
            SellHintsScope = null, ShoppingScope = null, TargetsScope = null
        };
        await LocalFiles.Replace(configPath, JsonSerializer.Serialize(cleared, ConnectorSettings.Json), token, userOnly: true);
        // Retain the proof and receipt until acknowledged. On refusal, stop sync and try once on the next start.
        if (!await app.ConfirmErasure(receipt, token)) return;
        cleared = cleared with { ErasureCleanupCredential = null };
        await LocalFiles.Replace(configPath, JsonSerializer.Serialize(cleared, ConnectorSettings.Json), token, userOnly: true);
        File.Delete(receiptPath);
    }

    internal static bool MatchesScope(string lua, string binding, Guid workspace)
    {
        const string addonNamespace = "local _, ns = ...\nns.opportunityChecklist = ";
        if (binding == "opportunityChecklist" && lua.StartsWith(addonNamespace, StringComparison.Ordinal))
            lua = "opportunityChecklist = " + lua[addonNamespace.Length..];
        var parsed = LuaDataParser.Parse(lua, LuaParseLimits.Default);
        return parsed is { Error: null, Values.Count: 1 } && parsed.Values.TryGetValue(binding, out var value) &&
            value is LuaTable table && table.TryGetField("scope", out var rawScope) && rawScope is LuaTable scope &&
            scope.Entries.Count(entry => entry.Key is LuaString { Value: "workspaceId" }) == 1 &&
            scope.TryGetField("workspaceId", out var rawId) && rawId is LuaString id &&
            Guid.TryParseExact(id.Value, "D", out var parsedId) && parsedId == workspace && workspace != Guid.Empty;
    }
}

internal sealed record CleanupReceipt(Guid WorkspaceId, Guid ErasureId, int RemovedFileCount, int SkippedOutOfScopeCount);
