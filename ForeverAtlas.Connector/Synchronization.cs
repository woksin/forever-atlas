using System.Security.Cryptography;
using System.Text.Json;

namespace ForeverAtlas.Connector;

internal sealed record CursorEntry(string Hash, DateTimeOffset SyncedAt);

internal sealed class Synchronization(ConnectorSettings settings, string cursorPath, AppClient app)
{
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

    internal static async Task<(string Hash, string Text)> Snapshot(string path, CancellationToken cancellationToken)
    {
        var stamp = Stamp(path);
        await Task.Delay(TimeSpan.FromMilliseconds(650), cancellationToken);
        if (Stamp(path) != stamp) throw new IOException("Waiting for a stable SavedVariables snapshot.");
        var bytes = await LocalFiles.Read(path, LocalFiles.SnapshotLimit, cancellationToken);
        var hash = Hash(bytes);
        await Task.Delay(TimeSpan.FromMilliseconds(350), cancellationToken);
        if (Stamp(path) != stamp || Hash(await LocalFiles.Read(path, LocalFiles.SnapshotLimit, cancellationToken)) != hash)
            throw new IOException("Waiting for a stable SavedVariables snapshot.");
        return (hash, LocalFiles.Utf8.GetString(bytes).TrimStart('\uFEFF'));
    }

    internal async Task Watch(CancellationToken cancellationToken)
    {
        if (settings.Sources.Length == 0) throw new InvalidDataException("Configure at least one source before syncing.");
        LocalFiles.VerifyNoLinks(cursorPath + ".lock");
        using var exclusive = new FileStream(cursorPath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var cursor = await LoadCursor(cursorPath, cancellationToken);
        var watch = settings.Sources.Select(source => new WatchEntry(source, settings.SourcePath(source), Key(source))).ToArray();
        using var changes = new SourceChanges(watch.Select(entry => entry.Path));
        while (!cancellationToken.IsCancellationRequested)
        {
            foreach (var entry in watch)
            {
                if (entry.RetryAfter <= DateTimeOffset.UtcNow)
                    cursor = await Refresh(entry, changes.Revision(entry.Path), cursor, cancellationToken);
            }
            await changes.Wait(watch.Any(entry => entry.Failures > 0) ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(1), cancellationToken);
        }
    }

    async Task<Dictionary<string, CursorEntry>> Refresh(WatchEntry entry, long revision,
        Dictionary<string, CursorEntry> cursor, CancellationToken cancellationToken)
    {
        try
        {
            LocalFiles.VerifyNoLinks(entry.Path);
            var stamp = Stamp(entry.Path);
            if (entry.IsFresh(stamp, revision)) return cursor;
            var snapshot = await Snapshot(entry.Path, cancellationToken);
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

    async Task<Dictionary<string, CursorEntry>> Submit(WatchEntry entry, (string Hash, string Text) snapshot,
        Dictionary<string, CursorEntry> cursor, CancellationToken cancellationToken)
    {
        var preview = await app.Preview(snapshot.Text, entry.Source.AccountToken, cancellationToken);
        await app.Import(preview, cancellationToken);
        var next = new Dictionary<string, CursorEntry>(cursor) { [entry.Key] = new(snapshot.Hash, DateTimeOffset.UtcNow) };
        foreach (var expired in next.OrderByDescending(pair => pair.Value.SyncedAt).Skip(256).ToArray()) next.Remove(expired.Key);
        await LocalFiles.Replace(cursorPath, JsonSerializer.Serialize(next, ConnectorSettings.Json), cancellationToken);
        Console.WriteLine("SavedVariables sync completed.");
        return next;
    }

    static (long Length, DateTime LastWrite) Stamp(string path)
    {
        var file = new FileInfo(path);
        return (file.Length, file.LastWriteTimeUtc);
    }

    static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    sealed record WatchEntry(SavedFile Source, string Path, string Key)
    {
        (long, DateTime)? _lastStamp;
        long _revision;
        DateTimeOffset _recheckAfter;

        public DateTimeOffset RetryAfter { get; private set; }
        public int Failures { get; private set; }

        public bool IsFresh((long, DateTime) stamp, long revision) =>
            _lastStamp == stamp && _revision == revision && _recheckAfter > DateTimeOffset.UtcNow;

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
