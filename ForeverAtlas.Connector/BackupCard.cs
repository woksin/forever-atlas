using System.Globalization;

namespace ForeverAtlas.Connector;

/// <summary>Private card input. Only returned by the explicit local command, never sent by the Connector.</summary>
internal static class BackupCard
{
    const int MaximumPathLength = 4096;

    internal static BackupCardSnapshot Read(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        if (settings.WorkspaceId == Guid.Empty)
            throw new InvalidDataException("Set the workspace ID in the Connector configuration before preparing its backup card.");

        var sources = settings.Sources.Select(source => (Func<string>)(() => settings.SourcePath(source)))
            .Concat(settings.AuctionatorSources.Select(source => (Func<string>)(() => source.PathUnder(settings.WowRoots))));
        var folders = new Dictionary<string, BackupCardFolder>(LocalFiles.PathComparer);
        var files = sources.Select((source, index) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ReadSource(source, index + 1, folders);
        }).ToArray();
        return new(1, settings.WorkspaceId, DateTimeOffset.UtcNow, [.. folders.Values], files);
    }

    static BackupCardFile ReadSource(Func<string> source, int number, Dictionary<string, BackupCardFolder> folders)
    {
        string path;
        string folder;
        try
        {
            path = source();
            // Both approved source layouts end in WTF/Account/<account>/SavedVariables/<file>.
            folder = Path.GetFullPath(Path.Combine(path, "..", "..", "..", ".."));
            if (path.Length > MaximumPathLength || path.Any(character => char.IsControl(character) || char.GetUnicodeCategory(character) == UnicodeCategory.Format))
                return new(number, null, null, null, null);
        }
        catch (Exception error) when (Errors.IsExpected(error)) { return new(number, null, null, null, null); }

        if (!folders.TryGetValue(folder, out var wtf))
        {
            wtf = new(folder, FolderWrite(folder));
            folders.Add(folder, wtf);
        }
        try
        {
            LocalFiles.VerifyNoLinks(path);
            var file = new FileInfo(path);
            if (file.Exists && (file.Attributes & (FileAttributes.Device | FileAttributes.ReparsePoint)) == 0)
                return new(number, path, wtf.Path, file.Length, ValidTime(file.LastWriteTimeUtc));
        }
        catch (Exception error) when (Errors.IsExpected(error)) { }
        return new(number, path, wtf.Path, null, null);
    }

    static DateTimeOffset? FolderWrite(string folder)
    {
        try { return Discovery.SafeDirectory(folder) ? ValidTime(Directory.GetLastWriteTimeUtc(folder)) : null; }
        catch (Exception error) when (Errors.IsExpected(error)) { return null; }
    }

    static DateTimeOffset? ValidTime(DateTime utc) => utc > DateTime.UnixEpoch && utc <= DateTime.UtcNow ? new DateTimeOffset(utc) : null;
}

internal sealed record BackupCardSnapshot(int Schema, Guid WorkspaceId, DateTimeOffset ScannedAt, BackupCardFolder[] Folders, BackupCardFile[] Files);
internal sealed record BackupCardFolder(string Path, DateTimeOffset? LastWrite);
internal sealed record BackupCardFile(int Number, string? Path, string? Folder, long? SizeBytes, DateTimeOffset? LastWrite);
