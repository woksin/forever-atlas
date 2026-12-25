using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Agenda.Lockouts.BossAttempts;
using ForeverAtlas.Characters.Performance;

namespace ForeverAtlas.Connector;

internal sealed record CursorEntry(string? Hash, DateTimeOffset? SyncedAt, string? RefusedHash = null, ConnectorAdapterDrift? Drift = null, string? WorkspaceScope = null);
internal sealed record StableSnapshot(string Hash, string Text, DateTimeOffset FileModifiedAt);

internal sealed class Synchronization(ConnectorSettings settings, string cursorPath, AppClient app, WorkspaceErasureCleanup? erasure = null)
{
    readonly GeneratedCaches _caches = new(settings, cursorPath);
    DateTimeOffset _nextWaitingCheck;

    internal static async Task<Dictionary<string, CursorEntry>> LoadCursor(string cursorPath, CancellationToken cancellationToken)
    {
        LocalFiles.VerifyNoLinks(cursorPath);
        if (!File.Exists(cursorPath)) return [];
        return await ReadCursor(cursorPath, cancellationToken);
    }

    static async Task<Dictionary<string, CursorEntry>> ReadCursor(string cursorPath, CancellationToken cancellationToken) =>
        JsonSerializer.Deserialize<Dictionary<string, CursorEntry>>(
            await LocalFiles.Read(cursorPath, 256 * 1024, cancellationToken), ConnectorSettings.Json)
            ?? throw new InvalidDataException("The local cursor is invalid.");

    internal static async Task RemoveWorkspaceCursor(ConnectorSettings settings, string cursorPath, CancellationToken cancellationToken)
    {
        if (!LocalFiles.ExistsForCleanup(cursorPath)) return;
        var cursor = await ReadCursor(cursorPath, cancellationToken);
        var scope = WorkspaceScopeFor(settings);
        var currentKeys = new Lazy<HashSet<string>>(() => settings.Sources.Select(source => Key(settings, source, settings.SourcePath(source)))
            .Concat(settings.AuctionatorSources.Select(source => AuctionatorKey(settings, source, source.PathUnder(settings.WowRoots))))
            .Concat(settings.BossStatsSources.Select(source => BossStatsKey(settings, source, source.Resolve(settings.WowRoots).Path)))
            .Concat(settings.DetailsSources.Select(source => DetailsKey(settings, source, source.Resolve(settings.WowRoots).Path)))
            .ToHashSet(StringComparer.Ordinal));

        // Legacy entries lack a workspace scope. Only a key reproducible from the current pairing proves ownership.
        var owned = cursor.Where(pair => IsOwned(pair.Key, pair.Value)).Select(pair => pair.Key).ToArray();
        if (owned.Length == 0) return;
        foreach (var key in owned) cursor.Remove(key);
        await LocalFiles.Replace(cursorPath, JsonSerializer.Serialize(cursor, ConnectorSettings.Json), cancellationToken);
        if ((await ReadCursor(cursorPath, cancellationToken)).Any(pair => IsOwned(pair.Key, pair.Value)))
            throw new IOException("Workspace cursor removal could not be verified.");

        bool IsOwned(string key, CursorEntry? entry) => entry?.WorkspaceScope switch
        {
            { Length: 64 } defined when defined.All(Uri.IsHexDigit) => string.Equals(defined, scope, StringComparison.OrdinalIgnoreCase),
            null when entry is not null && currentKeys.Value.Contains(key) => true,
            _ => throw new InvalidDataException("The import cursor scope could not be verified.")
        };
    }

    static string WorkspaceScopeFor(ConnectorSettings settings) => Hash(LocalFiles.Utf8.GetBytes(
        $"{settings.LocalEndpoint()}\n{settings.WorkspaceId:N}"));

    internal string Key(SavedFile source) => Key(settings, source, settings.SourcePath(source));

    internal static string Key(ConnectorSettings settings, SavedFile source, string path) => Hash(LocalFiles.Utf8.GetBytes(
        $"{settings.LocalEndpoint()}\n{settings.WorkspaceId:N}\n{source.AccountToken:N}\n{path}"));

    internal string AuctionatorKey(AuctionatorSource source, string path) => AuctionatorKey(settings, source, path);

    internal static string AuctionatorKey(ConnectorSettings settings, AuctionatorSource source, string path) => Hash(JsonSerializer.SerializeToUtf8Bytes(new
    {
        kind = "auctionator",
        endpoint = settings.LocalEndpoint(),
        settings.WorkspaceId,
        path = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path,
        mapping = source.Mapping()
    }, ConnectorSettings.Json));

    internal static string BossStatsKey(ConnectorSettings settings, BossStatsSource source, string path) => Hash(JsonSerializer.SerializeToUtf8Bytes(new
    {
        kind = "boss-attempts",
        layout = BossAttemptLimits.Layout,
        endpoint = settings.LocalEndpoint(),
        settings.WorkspaceId,
        source.CharacterId,
        path = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path
    }, ConnectorSettings.Json));

    internal static string DetailsKey(ConnectorSettings settings, DetailsSource source, string path) => Hash(JsonSerializer.SerializeToUtf8Bytes(new
    {
        kind = "details-performance",
        layout = PerformanceLimits.Layout,
        endpoint = settings.LocalEndpoint(),
        settings.WorkspaceId,
        source.CharacterId,
        path = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path
    }, ConnectorSettings.Json));

    internal static async Task<StableSnapshot> Snapshot(string path, CancellationToken cancellationToken, int limit = LocalFiles.SnapshotLimit)
    {
        var stamp = Stamp(path);
        if (stamp.Length < 0) throw new FileNotFoundException("Waiting for a SavedVariables file.");
        await Task.Delay(TimeSpan.FromMilliseconds(650), cancellationToken);
        if (Stamp(path) != stamp) throw new IOException("Waiting for a stable SavedVariables snapshot.");
        var bytes = await LocalFiles.Read(path, limit, cancellationToken);
        var hash = Hash(bytes);
        await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken);
        if (Stamp(path) != stamp || Hash(await LocalFiles.Read(path, limit, cancellationToken)) != hash)
            throw new IOException("Waiting for a stable SavedVariables snapshot.");
        return new(hash, LocalFiles.Utf8.GetString(bytes).TrimStart('\uFEFF'), new DateTimeOffset(stamp.LastWrite));
    }

    internal async Task Watch(CancellationToken cancellationToken, ConnectorBackground? background = null)
    {
        LocalFiles.VerifyNoLinks(cursorPath + ".lock");
        using var exclusive = LocalFiles.OpenWrite(cursorPath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite);
        if (await StopIfErased(background, cancellationToken)) return;
        if (settings.SourceCount == 0)
            throw new InvalidDataException("Configure at least one source before syncing.");
        var cursor = await LoadCursor(cursorPath, cancellationToken);
        var watch = settings.Sources.Select((source, index) => new WatchEntry(settings.SourcePath(source), Key(source), source, null) { Label = $"Source {index + 1}" })
            .Concat(settings.AuctionatorSources.Select((source, index) =>
            {
                var path = source.PathUnder(settings.WowRoots);
                var entry = new WatchEntry(path, AuctionatorKey(source, path), null, source) { Label = $"Auctionator {index + 1}" };
                // An existing file is not a new write just because the Connector started.
                entry.MarkChecked(Stamp(path), 0);
                return entry;
            }))
            .Concat(settings.BossStatsSources.Select((source, index) =>
            {
                var (path, addon) = source.Resolve(settings.WowRoots);
                return new WatchEntry(path, BossStatsKey(settings, source, path), null, null)
                {
                    Label = $"Boss-mod source {index + 1} ({addon}, candidate layout)",
                    BossStats = (source.CharacterId, addon)
                };
            }))
            .Concat(settings.DetailsSources.Select((source, index) =>
            {
                var (path, owner) = source.Resolve(settings.WowRoots);
                return new WatchEntry(path, DetailsKey(settings, source, path), null, null)
                {
                    Label = $"Details! source {index + 1} (candidate layout)",
                    Details = (source.CharacterId, owner)
                };
            })).ToArray();
        var watchedPaths = watch.Select(entry => (entry.Path, entry.Auctionator is null));
        if (background is not null) watchedPaths = watchedPaths.Append((background.PausePath, false));
        using var changes = new SourceChanges(watchedPaths);
        while (!cancellationToken.IsCancellationRequested)
        {
            if (await StopIfErased(background, cancellationToken)) return;
            if (background?.IsPaused() == true)
            {
                await ConnectorBackground.WaitWhilePaused(cancellationToken);
                continue;
            }
            foreach (var entry in watch)
            {
                if (background?.IsPaused() == true) break;
                if (entry.RetryAfter <= DateTimeOffset.UtcNow)
                    cursor = await Refresh(entry, changes, cursor, cancellationToken);
            }
            if (background?.IsPaused() == true) continue;
            ReportWaiting(watch, changes, cursor);
            await _caches.RefreshIfDue(app, cancellationToken);
            var wait = watch.Any(entry => entry.Failures > 0) ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(1);
            await changes.Wait(_caches.LimitWait(wait), cancellationToken);
        }
    }

    async Task<bool> StopIfErased(ConnectorBackground? background, CancellationToken cancellationToken)
    {
        if (erasure is null) return false;
        return background is null
            ? await erasure.StopIfErased(cursorPath, cancellationToken)
            : await ConnectorBackground.CheckErasure(erasure, cursorPath, cancellationToken);
    }

    void ReportWaiting(WatchEntry[] watch, SourceChanges changes, Dictionary<string, CursorEntry> cursor)
    {
        var now = DateTimeOffset.UtcNow;
        if (now < _nextWaitingCheck) return;
        _nextWaitingCheck = now + GameWriteHint.QuietPeriod;
        var gameAppearsRunning = GameWriteHint.LatestGameStart() is not null;
        foreach (var entry in watch)
            entry.ReportWaiting(gameAppearsRunning, cursor.GetValueOrDefault(entry.Key)?.SyncedAt, now, changes.Revision(entry.Path));
    }

    async Task<Dictionary<string, CursorEntry>> Refresh(WatchEntry entry, SourceChanges changes,
        Dictionary<string, CursorEntry> cursor, CancellationToken cancellationToken)
    {
        try
        {
            var revision = changes.Revision(entry.Path);
            LocalFiles.VerifyNoLinks(entry.Path);
            var stamp = Stamp(entry.Path);
            if (!entry.ShouldSnapshot(stamp, revision)) return cursor;

            if (entry.Details is not null && stamp.Length > DetailsSource.MaxFileBytes)
            {
                ConnectorLog.Write($"{entry.Label}: file exceeds {DetailsSource.MaxFileMiB} MiB; nothing imported. See doctor.");
                entry.MarkChecked(stamp, revision);
                return cursor;
            }

            var snapshot = await Snapshot(entry.Path, cancellationToken, entry.InputLimit);
            // A new notification during the quiet period also invalidates a snapshot with unchanged metadata.
            if ((entry.Auctionator is not null || entry.BossStats is not null || entry.Details is not null) && changes.Revision(entry.Path) != revision) return cursor;
            if (entry.BossStats is not null || entry.Details is not null)
                snapshot = snapshot with { Hash = Hash(LocalFiles.Utf8.GetBytes($"{snapshot.Hash}\n{snapshot.FileModifiedAt:O}")) };
            var previous = cursor.GetValueOrDefault(entry.Key);
            if (previous?.RefusedHash == snapshot.Hash)
            {
                entry.MarkChecked(stamp, revision);
                return cursor;
            }
            if (previous?.Hash != snapshot.Hash || previous?.Drift is not null)
                cursor = await Submit(entry, snapshot, cursor, cancellationToken);
            entry.MarkChecked(stamp, revision);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            entry.DelayRetry();
        }
        return cursor;
    }

    async Task<Dictionary<string, CursorEntry>> Submit(WatchEntry entry, StableSnapshot snapshot,
        Dictionary<string, CursorEntry> cursor, CancellationToken cancellationToken)
    {
        if (entry.Auctionator is { } auctionator)
        {
            var outcome = await app.ImportAuctionator(auctionator, snapshot, dryRun: false, cancellationToken);
            ConnectorLog.Write($"{entry.Label} (unverified format): {outcome.GetProperty("items").GetInt32()} asks imported.");
        }
        else if (entry.BossStats is { } stats)
        {
            if (BossStatsFile.Read(stats.Addon, snapshot.Text) is not { } rows)
            {
                ConnectorLog.Write($"{entry.Label}: file does not match the bounded candidate layout; nothing imported.");
                var previous = cursor.GetValueOrDefault(entry.Key);
                return await SaveCursor(cursor, entry.Key, new(previous?.Hash, previous?.SyncedAt, snapshot.Hash), cancellationToken);
            }
            await app.ImportBossStats(stats.CharacterId, stats.Addon, snapshot.FileModifiedAt, rows, cancellationToken);
            ConnectorLog.Write($"{entry.Label}: {rows.Length} boss and difficulty records read.");
            return await SaveCursor(cursor, entry.Key, new(snapshot.Hash, DateTimeOffset.UtcNow), cancellationToken);
        }
        else if (entry.Details is { } details)
        {
            return await SubmitDetails(entry, snapshot, details, cursor, cancellationToken);
        }
        else
        {
            var source = entry.Source!;
            if (await app.CheckLayout(snapshot.Text, source, report: true, cancellationToken) is { } drift)
            {
                drift.Write(entry.Label);
                var previous = cursor.GetValueOrDefault(entry.Key);
                var saved = await SaveCursor(cursor, entry.Key, new(previous?.Hash, previous?.SyncedAt, snapshot.Hash, drift), cancellationToken);
                await app.WriteClientChangeNotices(cancellationToken);
                return saved;
            }
            var preview = await app.Preview(snapshot.Text, source.AccountToken, cancellationToken);
            await app.Import(preview, cancellationToken);
            await app.ImportPlayersMet(snapshot.Text, cancellationToken);
        }

        var next = await SaveCursor(cursor, entry.Key, new(snapshot.Hash, DateTimeOffset.UtcNow), cancellationToken);
        if (entry.Auctionator is null) ConnectorLog.Write("SavedVariables sync completed.");
        await _caches.Refresh(app, cancellationToken);
        return next;
    }

    async Task<Dictionary<string, CursorEntry>> SubmitDetails(WatchEntry entry, StableSnapshot snapshot,
        (Guid CharacterId, DetailsOwner Owner) details, Dictionary<string, CursorEntry> cursor, CancellationToken cancellationToken)
    {
        var rows = DetailsFile.Read(snapshot.Text, details.Owner, snapshot.FileModifiedAt);
        var previous = cursor.GetValueOrDefault(entry.Key);
        if (rows is null)
        {
            ConnectorLog.Write($"{entry.Label}: file does not match the bounded candidate layout; nothing imported.");
            return await SaveCursor(cursor, entry.Key, new(previous?.Hash, previous?.SyncedAt, snapshot.Hash), cancellationToken);
        }
        if (rows.Length == 0)
        {
            ConnectorLog.Write($"{entry.Label}: no bounded own-character encounters observed; nothing imported.");
            return await SaveCursor(cursor, entry.Key, new(snapshot.Hash, previous?.SyncedAt), cancellationToken);
        }
        await app.ImportDetails(details.CharacterId, snapshot.FileModifiedAt, rows, cancellationToken);
        ConnectorLog.Write($"{entry.Label}: {rows.Length} own-character encounters read.");
        return await SaveCursor(cursor, entry.Key, new(snapshot.Hash, DateTimeOffset.UtcNow), cancellationToken);
    }

    async Task<Dictionary<string, CursorEntry>> SaveCursor(Dictionary<string, CursorEntry> cursor, string key, CursorEntry status,
        CancellationToken cancellationToken)
    {
        var next = new Dictionary<string, CursorEntry>(cursor) { [key] = status with { WorkspaceScope = WorkspaceScopeFor(settings) } };
        // Keep recent status for all configured sources without allowing diagnostics to grow the cursor unboundedly.
        foreach (var expired in next.Where(pair => pair.Key != key && pair.Value.Drift is not null).Reverse().Skip(15).ToArray())
            next[expired.Key] = expired.Value with { RefusedHash = null, Drift = null };
        foreach (var expired in next.OrderByDescending(pair => pair.Value.Drift is not null || pair.Key == key)
            .ThenByDescending(pair => pair.Value.SyncedAt).Skip(256).ToArray()) next.Remove(expired.Key);
        await LocalFiles.Replace(cursorPath, JsonSerializer.Serialize(next, ConnectorSettings.Json), cancellationToken);
        return next;
    }

    static (long Length, DateTime LastWrite) Stamp(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? (file.Length, file.LastWriteTimeUtc) : (-1, default);
    }

    internal static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    sealed record WatchEntry(string Path, string Key, SavedFile? Source, AuctionatorSource? Auctionator)
    {
        public required string Label { get; init; }
        public (Guid CharacterId, string Addon)? BossStats { get; init; }
        public (Guid CharacterId, DetailsOwner Owner)? Details { get; init; }
        public int InputLimit => Details is not null ? DetailsSource.MaxFileBytes : BossStats is not null ? BossAttemptLimits.MaxFileBytes : LocalFiles.SnapshotLimit;

        (long Length, DateTime LastWrite)? _lastStamp;
        DateTimeOffset _lastObservedChange;
        bool _waitingHintShown;
        long _revision;
        DateTimeOffset _recheckAfter;

        public DateTimeOffset RetryAfter { get; private set; }
        public int Failures { get; private set; }

        public bool ShouldSnapshot((long Length, DateTime LastWrite) stamp, long revision)
        {
            var unchanged = _lastStamp == stamp && _revision == revision;
            var reconciliationDue = Source is not null && _recheckAfter <= DateTimeOffset.UtcNow;
            if (unchanged && !reconciliationDue) return false;
            if (Source is not null || stamp.Length >= 0) return true;
            MarkChecked(stamp, revision);
            return false;
        }

        public void MarkChecked((long Length, DateTime LastWrite) stamp, long revision)
        {
            if (_lastStamp != stamp || _revision != revision)
            {
                _lastObservedChange = DateTimeOffset.UtcNow;
                _waitingHintShown = false;
            }
            _lastStamp = stamp;
            _revision = revision;
            _recheckAfter = DateTimeOffset.UtcNow.AddMinutes(1);
            Failures = 0;
        }

        public void ReportWaiting(bool gameAppearsRunning, DateTimeOffset? lastSync, DateTimeOffset now, long revision)
        {
            if (_waitingHintShown || Failures > 0) return;
            if (revision != _revision || now - _lastObservedChange < GameWriteHint.QuietPeriod) return;
            if (_lastStamp is not { Length: > 0 } stamp || stamp.Length > InputLimit) return;
            if (GameWriteHint.For(stamp.LastWrite, lastSync, now, gameAppearsRunning) is not { } hint) return;
            _waitingHintShown = true;
            ConnectorLog.Write($"{Label}: {hint}");
        }

        public void DelayRetry()
        {
            Failures = Math.Min(Failures + 1, 6);
            RetryAfter = DateTimeOffset.UtcNow.AddSeconds(Math.Pow(2, Failures));
            if (Failures < 6) ConnectorLog.Error("A configured source is unavailable or was rejected; sync will retry. Run doctor locally.");
        }
    }
}

internal static class Errors
{
    internal static bool IsExpected(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException or
        HttpRequestException or JsonException or ArgumentException or NotSupportedException or OperationCanceledException;
}
