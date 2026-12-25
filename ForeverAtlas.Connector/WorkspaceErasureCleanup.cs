using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Connector;

internal sealed record PendingWorkspaceErasure(Guid WorkspaceId, Guid ErasureId);
internal sealed record CleanupReceipt(Guid WorkspaceId, Guid ErasureId, int RemovedFileCount, int SkippedOutOfScopeCount);

internal sealed class WorkspaceErasureCleanup(ConnectorSettings settings, string config, AppClient app)
{
    static readonly (string File, string Binding)[] _outputs =
    [
        ("Agenda", "ForeverAtlasAgenda"), ("AlsoOn", "ForeverAtlasAlsoOn"), ("CraftQueue", "ForeverAtlasCraftQueue"), ("Goals", "ForeverAtlasGoals"),
        ("Mail", "ForeverAtlasMail"), ("RaidPrep", "ForeverAtlasRaidPrep"), ("Recommendations", "ForeverAtlasRecommendations"),
        ("Route", "ForeverAtlasRoute"), ("Sell", "ForeverAtlasSell"), ("SellHints", "ForeverAtlasSellHints"),
        ("Shopping", "ForeverAtlasShopping"), ("Targets", "ForeverAtlasTargets"), ("OpportunityChecklist", "opportunityChecklist"),
        ("TooltipPrices", "ForeverAtlasTooltipPrices"), ("FarmPace", "ForeverAtlasFarmPace"), ("LevelSplits", "ForeverAtlasLevelSplits"),
        ("SessionPlan", "ForeverAtlasSessionPlan")
    ];
    static readonly TimeSpan _pollInterval = TimeSpan.FromMinutes(1);
    long? _lastPoll;
    readonly CleanupReceiptStore _receipts = new(settings, config);

    internal static async Task<ConnectorSettings> ForCleanupReceipt(ConnectorSettings settings, string config, CancellationToken token)
    {
        if (settings.WorkspaceId != Guid.Empty) return settings;
        var receipt = await new CleanupReceiptStore(settings, config).Read(token);
        return receipt is null ? settings : settings with { WorkspaceId = receipt.WorkspaceId };
    }

    internal async Task<bool> StopIfErased(string cursorPath, CancellationToken token)
    {
        if (_lastPoll is { } lastPoll && TimeProvider.System.GetElapsedTime(lastPoll) < _pollInterval) return false;
        var pollStarted = TimeProvider.System.GetTimestamp();
        var receipt = await _receipts.Read(token);
        if (receipt is not null) return await Acknowledge(receipt, token);
        if (settings.WorkspaceId == Guid.Empty) return true;

        var pending = await FetchPending(token);
        _lastPoll = pollStarted;
        if (pending is null) return false;

        // Pause sync while retrying so nothing writes an erased workspace's files back during the same run.
        var removed = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            receipt = await Retry(async ct =>
            {
                var verified = await Clean(pending, cursorPath, removed, ct);
                await _receipts.Save(verified, ct);
                return verified;
            }, token);
        }
        catch (Exception error) when (Retryable(error, token))
        {
            throw new CleanupFailed("Connector cleanup could not be verified. Check the configured addon directory, file scopes, and permissions; rerun sync. No receipt was sent.");
        }
        return await Acknowledge(receipt, token);
    }

    async Task<PendingWorkspaceErasure?> FetchPending(CancellationToken token)
    {
        try { return await Retry(app.PendingErasure, token); }
        catch (Exception error) when (AppClient.IsCleanupAuthorizationRefusal(error))
        {
            throw new CleanupFailed("Connector cleanup authorization refused. Check the workspace pairing in the local app.");
        }
        catch (Exception error) when (Retryable(error, token))
        {
            const string message = "Connector cleanup status could not be checked after retries. Sync stopped; try again.";
            if (error is OperationCanceledException or HttpRequestException { StatusCode: null } ||
                error is HttpRequestException request && (int?)request.StatusCode >= 500)
                throw new CleanupCheckUnavailable(message);
            throw new CleanupFailed(message);
        }
    }

    async Task<CleanupReceipt> Clean(PendingWorkspaceErasure pending, string cursorPath, HashSet<string> removed, CancellationToken token)
    {
        var skipped = await CleanGeneratedFiles(settings, pending.WorkspaceId, removed, token);
        await Synchronization.RemoveWorkspaceCursor(settings, cursorPath, token);
        foreach (var name in GeneratedCaches.Names)
            await CacheWriteCursor.RemoveForWorkspace(settings, cursorPath, name, token);

        // Recheck the directory, including when all of the files initially appeared absent.
        _ = VerifiedAddonDirectory(settings);
        return new(pending.WorkspaceId, pending.ErasureId, removed.Count, skipped);
    }

    internal static async Task<int> CleanGeneratedFiles(ConnectorSettings settings, Guid workspace, HashSet<string> removed, CancellationToken token)
    {
        var directory = VerifiedAddonDirectory(settings);
        var skipped = 0;
        foreach (var (file, binding) in _outputs)
        {
            token.ThrowIfCancellationRequested();
            var path = LocalFiles.Confined(directory, $"Generated/{file}.lua");
            if (!LocalFiles.ExistsForCleanup(path)) continue;
            var content = LocalFiles.Utf8.GetString(await LocalFiles.Read(path, 256 * 1024, token));
            var owner = ReadScope(content, binding);
            if (owner is null) continue; // The shipped empty template has no workspace data.
            if (owner != workspace) { skipped++; continue; }
            LocalFiles.DeleteAndVerify(path);
            removed.Add(file);
        }
        return skipped;
    }

    static string VerifiedAddonDirectory(ConnectorSettings settings)
    {
        var directory = GeneratedAddonFile.ConfinedAddonDirectory(settings) ?? throw new InvalidDataException("The addon directory could not be resolved.");
        LocalFiles.VerifyNoLinks(directory, requireExisting: true);
        if ((File.GetAttributes(directory) & FileAttributes.Directory) == 0) throw new InvalidDataException("The addon path is not a directory.");
        return directory;
    }

    async Task<bool> Acknowledge(CleanupReceipt receipt, CancellationToken token)
    {
        await _receipts.ClearPairing(receipt, removeKey: false, token);
        try
        {
            await Retry(async ct => { await app.ConfirmErasure(receipt, ct); return true; }, token);
        }
        catch (Exception error) when (AppClient.IsCleanupAuthorizationRefusal(error))
        {
            throw new CleanupFailed("Connector cleanup receipt needs owner verification. In local Settings, choose Verify Connector cleanup and compare the IDs in the .erasure-receipt file beside connector.json. The receipt and key were kept.");
        }
        catch (Exception error) when (Retryable(error, token))
        {
            throw new CleanupFailed("The local app did not acknowledge Connector cleanup. The receipt and key were kept; rerun sync or check the owner erasure status.");
        }
        await _receipts.ClearPairing(receipt, removeKey: true, token);
        ConnectorLog.Write("Erased workspace cleanup confirmed; sync stopped. Pair this connector again before syncing another workspace.");
        return true;
    }

    static bool Retryable(Exception error, CancellationToken token) =>
        !token.IsCancellationRequested && Errors.IsExpected(error) && !AppClient.IsCleanupAuthorizationRefusal(error);

    static async Task<T> Retry<T>(Func<CancellationToken, Task<T>> attempt, CancellationToken token)
    {
        const int maximumAttempts = 4;
        for (var pass = 1; ; pass++)
        {
            token.ThrowIfCancellationRequested();
            try { return await attempt(token); }
            catch (Exception error) when (pass < maximumAttempts && Retryable(error, token))
            {
                await Task.Delay(TimeSpan.FromSeconds(1 << (pass - 1)), token);
            }
        }
    }

    internal static Guid? ReadScope(string lua, string binding)
    {
        lua = UnwrapChecklist(lua, binding);
        var trimmed = lua.TrimEnd();
        if (trimmed == $"{binding} = {{ schema = 1 }}" ||
            (binding == "ForeverAtlasTooltipPrices" && trimmed == "ForeverAtlasTooltipPrices = { schema = 2 }")) return null;
        var parsed = LuaDataParser.Parse(lua, LuaParseLimits.Default);
        if (parsed is { Error: null, Values: { } values } && values.GetValueOrDefault(binding) is LuaTable table &&
            (values.Count == 1 || HasTooltipTrends(binding, values, table)) &&
            ReadWorkspaceId(UniqueField(table, "scope")) is { } workspace) return workspace;
        throw new InvalidDataException("The generated file workspace scope could not be verified.");
    }

    static bool HasTooltipTrends(string binding, IReadOnlyDictionary<string, LuaValue> values, LuaTable table) =>
        binding == "ForeverAtlasTooltipPrices" && values.Count == 2 &&
        UniqueField(table, "schema") is LuaNumber { Integer: TooltipPrices.TrendSchema } &&
        values.GetValueOrDefault(TooltipPrices.TrendBinding) is LuaTable;

    static string UnwrapChecklist(string lua, string binding)
    {
        if (binding != "opportunityChecklist") return lua;
        const string addonNamespace = "local _, ns = ...\nns.opportunityChecklist = ";
        lua = lua.Replace("\r\n", "\n", StringComparison.Ordinal);
        return lua.StartsWith(addonNamespace, StringComparison.Ordinal) ? "opportunityChecklist = " + lua[addonNamespace.Length..] : lua;
    }

    static Guid? ReadWorkspaceId(LuaValue? value) => value is LuaTable scope && UniqueField(scope, "workspaceId") is LuaString id &&
        Guid.TryParseExact(id.Value, "D", out var workspace) && workspace != Guid.Empty ? workspace : null;

    static LuaValue? UniqueField(LuaTable table, string field) => table.Entries.Count(entry => entry.Key is LuaString key && key.Value == field) == 1 &&
        table.TryGetField(field, out var value) ? value : null;
}

internal sealed class CleanupReceiptStore(ConnectorSettings settings, string config)
{
    internal async Task FinishAfterOwnerVerification(string erasure, CancellationToken token)
    {
        using var exclusive = LocalFiles.OpenWrite(config + ".cursor.lock", FileMode.OpenOrCreate, FileAccess.ReadWrite);
        var receipt = await Read(token);
        if (receipt is null || !Guid.TryParseExact(erasure, "D", out var verified) || verified != receipt.ErasureId)
            throw new CleanupFailed("No local cleanup receipt matches that erasure ID. Use the ID shown as recorded in the local app's owner erasure status.");
        await ClearPairing(receipt, removeKey: true, token);
    }

    string Path => config + ".erasure-receipt";

    internal Task Save(CleanupReceipt receipt, CancellationToken token) =>
        LocalFiles.Replace(Path, JsonSerializer.Serialize(receipt, ConnectorSettings.Json), token, userOnly: true);

    internal async Task<CleanupReceipt?> Read(CancellationToken token)
    {
        if (!LocalFiles.ExistsForCleanup(Path)) return null;
        var receipt = JsonSerializer.Deserialize<CleanupReceipt>(await LocalFiles.Read(Path, 4096, token), ConnectorSettings.Json);
        return receipt is { ErasureId: var erasure, WorkspaceId: var workspace } && erasure != Guid.Empty && workspace != Guid.Empty &&
            (settings.WorkspaceId == Guid.Empty || workspace == settings.WorkspaceId)
            ? receipt : throw new CleanupFailed("The local cleanup receipt is invalid or belongs to another workspace. Sync stopped.");
    }

    internal async Task ClearPairing(CleanupReceipt receipt, bool removeKey, CancellationToken token)
    {
        var current = await ConnectorSettings.Load(config, token);
        if ((current.WorkspaceId != Guid.Empty && current.WorkspaceId != receipt.WorkspaceId) ||
            current.ErasureCleanupCredential != settings.ErasureCleanupCredential)
            throw new CleanupFailed("The Connector pairing changed. The local cleanup receipt was kept.");
        var cleared = current with
        {
            WorkspaceId = Guid.Empty, AgendaScope = null, AlsoOnScope = null, CraftQueueScope = null, GoalsScope = null, MailScope = null,
            OpportunityChecklistScope = null, RaidPrepScope = null, RecommendationsScope = null, SellScope = null,
            SellHintsScope = null, ShoppingScope = null, TargetsScope = null, TooltipPricesScope = null, FarmPaceScope = null,
            LevelSplitsScope = null, SessionPlanScope = null, PlayCharacter = null,
            BossStatsSources = [],
            DetailsSources = [],
            ErasureCleanupCredential = removeKey ? null : current.ErasureCleanupCredential
        };
        if (cleared != current)
            await LocalFiles.Replace(config, JsonSerializer.Serialize(cleared, ConnectorSettings.Json), token, userOnly: true);
        if (removeKey) LocalFiles.DeleteAndVerify(Path);
    }
}

internal sealed class CleanupFailed(string message) : IOException(message);
internal sealed class CleanupCheckUnavailable(string message) : IOException(message);
