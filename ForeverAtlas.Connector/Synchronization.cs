using System.Security.Cryptography;
using System.Text.Json;

namespace ForeverAtlas.Connector;

internal sealed record CursorEntry(string Hash, DateTimeOffset SyncedAt);
internal sealed record StableSnapshot(string Hash, string Text, DateTimeOffset FileModifiedAt);

internal sealed class Synchronization(ConnectorSettings settings, string cursorPath, AppClient app)
{
    readonly GeneratedCaches _caches = new(settings, cursorPath);

    internal static async Task<Dictionary<string, CursorEntry>> LoadCursor(string cursorPath, CancellationToken cancellationToken)
    {
        LocalFiles.VerifyNoLinks(cursorPath);
        if (!File.Exists(cursorPath)) return [];
        return JsonSerializer.Deserialize<Dictionary<string, CursorEntry>>(
            await LocalFiles.Read(cursorPath, 256 * 1024, cancellationToken), ConnectorSettings.Json)
            ?? throw new InvalidDataException("The local cursor is invalid.");
    }

    internal string Key(SavedFile source) => Hash(LocalFiles.Utf8.GetBytes(
        $"{settings.LocalEndpoint()}\n{settings.WorkspaceId:N}\n{source.AccountToken:N}\n{settings.SourcePath(source)}"));

    internal string AuctionatorKey(AuctionatorSource source, string path) => Hash(JsonSerializer.SerializeToUtf8Bytes(new
    {
        kind = "auctionator",
        endpoint = settings.LocalEndpoint(),
        settings.WorkspaceId,
        path = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path,
        mapping = source.Mapping()
    }, ConnectorSettings.Json));

    internal static async Task<StableSnapshot> Snapshot(string path, CancellationToken cancellationToken)
    {
        var stamp = Stamp(path);
        if (stamp.Length < 0) throw new FileNotFoundException("Waiting for a SavedVariables file.");
        await Task.Delay(TimeSpan.FromMilliseconds(650), cancellationToken);
        if (Stamp(path) != stamp) throw new IOException("Waiting for a stable SavedVariables snapshot.");
        var bytes = await LocalFiles.Read(path, LocalFiles.SnapshotLimit, cancellationToken);
        var hash = Hash(bytes);
        await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken);
        if (Stamp(path) != stamp || Hash(await LocalFiles.Read(path, LocalFiles.SnapshotLimit, cancellationToken)) != hash)
            throw new IOException("Waiting for a stable SavedVariables snapshot.");
        return new(hash, LocalFiles.Utf8.GetString(bytes).TrimStart('\uFEFF'), new DateTimeOffset(stamp.LastWrite));
    }

    internal async Task Watch(CancellationToken cancellationToken)
    {
        if (settings.Sources.Length + settings.AuctionatorSources.Length == 0)
            throw new InvalidDataException("Configure at least one source before syncing.");
        LocalFiles.VerifyNoLinks(cursorPath + ".lock");
        using var exclusive = new FileStream(cursorPath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var cursor = await LoadCursor(cursorPath, cancellationToken);
        var watch = settings.Sources.Select(source => new WatchEntry(settings.SourcePath(source), Key(source), source, null))
            .Concat(settings.AuctionatorSources.Select(source =>
            {
                var path = source.PathUnder(settings.WowRoots);
                var entry = new WatchEntry(path, AuctionatorKey(source, path), null, source);
                // An existing file is not a new write just because the Connector started.
                entry.MarkChecked(Stamp(path), 0);
                return entry;
            })).ToArray();
        using var changes = new SourceChanges(watch.Select(entry => (entry.Path, entry.Auctionator is null)));
        while (!cancellationToken.IsCancellationRequested)
        {
            foreach (var entry in watch)
            {
                if (entry.RetryAfter <= DateTimeOffset.UtcNow)
                    cursor = await Refresh(entry, changes, cursor, cancellationToken);
            }
            await _caches.RefreshIfDue(app, cancellationToken);
            var wait = watch.Any(entry => entry.Failures > 0) ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(1);
            await changes.Wait(_caches.LimitWait(wait), cancellationToken);
        }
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

            var snapshot = await Snapshot(entry.Path, cancellationToken);
            // A new notification during the quiet period also invalidates a snapshot with unchanged metadata.
            if (entry.Auctionator is not null && changes.Revision(entry.Path) != revision) return cursor;
            if (!cursor.TryGetValue(entry.Key, out var previous) || previous.Hash != snapshot.Hash)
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
            Console.WriteLine($"Auctionator {auctionator.Name} (unverified format): {outcome.GetProperty("items").GetInt32()} asks imported.");
        }
        else
        {
            var preview = await app.Preview(snapshot.Text, entry.Source!.AccountToken, cancellationToken);
            await app.Import(preview, cancellationToken);
        }

        var next = new Dictionary<string, CursorEntry>(cursor) { [entry.Key] = new(snapshot.Hash, DateTimeOffset.UtcNow) };
        foreach (var expired in next.OrderByDescending(pair => pair.Value.SyncedAt).Skip(256).ToArray()) next.Remove(expired.Key);
        await LocalFiles.Replace(cursorPath, JsonSerializer.Serialize(next, ConnectorSettings.Json), cancellationToken);
        if (entry.Auctionator is null) Console.WriteLine("SavedVariables sync completed.");
        await _caches.Refresh(app, cancellationToken);
        return next;
    }

    static (long Length, DateTime LastWrite) Stamp(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? (file.Length, file.LastWriteTimeUtc) : (-1, default);
    }

    static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    sealed record WatchEntry(string Path, string Key, SavedFile? Source, AuctionatorSource? Auctionator)
    {
        (long, DateTime)? _lastStamp;
        long _revision;
        DateTimeOffset _recheckAfter;

        public DateTimeOffset RetryAfter { get; private set; }
        public int Failures { get; private set; }

        public bool ShouldSnapshot((long Length, DateTime LastWrite) stamp, long revision)
        {
            var unchanged = _lastStamp == stamp && _revision == revision;
            var reconciliationDue = Auctionator is null && _recheckAfter <= DateTimeOffset.UtcNow;
            if (unchanged && !reconciliationDue) return false;
            if (Auctionator is null || stamp.Length >= 0) return true;
            MarkChecked(stamp, revision);
            return false;
        }

        public void MarkChecked((long, DateTime) stamp, long revision)
        {
            _lastStamp = stamp;
            _revision = revision;
            _recheckAfter = DateTimeOffset.UtcNow.AddMinutes(1);
            Failures = 0;
        }

        public void DelayRetry()
        {
            Failures = Math.Min(Failures + 1, 6);
            RetryAfter = DateTimeOffset.UtcNow.AddSeconds(Math.Pow(2, Failures));
            if (Failures < 6) Console.Error.WriteLine("A configured source is unavailable or was rejected; sync will retry. Run doctor locally.");
        }
    }
}

internal static class Errors
{
    internal static bool IsExpected(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException or
        HttpRequestException or JsonException or ArgumentException or NotSupportedException or OperationCanceledException;
}
