using System.Collections.Concurrent;

namespace ForeverAtlas.Connector;

internal sealed class SourceChanges : IDisposable
{
    readonly ConcurrentDictionary<string, long> _revisions = new(LocalFiles.PathComparer);
    readonly List<FileSystemWatcher> _watchers = [];
    readonly SemaphoreSlim _pending = new(0, 1);

    internal SourceChanges(IEnumerable<(string Path, bool ReviseOnError)> sources)
    {
        foreach (var group in sources.GroupBy(source => source.Path, LocalFiles.PathComparer))
            Watch(group.Key, group.Any(source => source.ReviseOnError));
    }

    internal long Revision(string path) => _revisions.GetValueOrDefault(path);

    internal Task<bool> Wait(TimeSpan timeout, CancellationToken cancellationToken) => _pending.WaitAsync(timeout, cancellationToken);

    void Watch(string path, bool reviseOnError)
    {
        FileSystemWatcher? watcher = null;
        try
        {
            var folder = Path.GetDirectoryName(path)!;
            LocalFiles.VerifyNoLinks(folder);
            if (!Directory.Exists(folder)) return;
            watcher = new(folder, Path.GetFileName(path)) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite };
            watcher.Changed += (_, _) => Wake(path);
            watcher.Created += (_, _) => Wake(path);
            watcher.Deleted += (_, _) => Wake(path);
            watcher.Renamed += (_, _) => Wake(path);
            watcher.Error += (_, _) => Signal(path, reviseOnError);
            watcher.EnableRaisingEvents = true;
            _watchers.Add(watcher);
        }
        catch (Exception error) when (Errors.IsExpected(error))
        {
            // Startup on a missing folder or unsupported filesystem falls back to the periodic scan.
            watcher?.Dispose();
        }
    }

    void Wake(string path) => Signal(path, true);

    void Signal(string path, bool revise)
    {
        if (revise) _revisions.AddOrUpdate(path, 1, (_, revision) => revision + 1);
        try { _pending.Release(); }
        catch (SemaphoreFullException) { }
        catch (ObjectDisposedException) { }
    }

    public void Dispose()
    {
        foreach (var watcher in _watchers) watcher.Dispose();
        _pending.Dispose();
    }
}
