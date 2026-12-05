using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Connector;

internal sealed record WtfBackupFile(string Path, long Size, string Sha256);
internal sealed record WtfBackupManifest(int Schema, string Id, string Scope, bool Safety, WtfBackupFile[] Files);

internal sealed class WtfBackupStore(string vault)
{
    const int Schema = 1;
    const int MaxFiles = 1024;
    const int MaxBytes = 128 * 1024 * 1024;
    const int MaxFileBytes = 32 * 1024 * 1024;
    const int MaxManifestBytes = 4 * 1024 * 1024;
    const int MaxVaultEntries = 256;
    const string TimestampFormat = "yyyyMMdd'T'HHmmssfffffff'Z'";
    const string ManifestName = "manifest.json";
    const string RestoreMarkerPrefix = ".restore-incomplete-";
    static readonly JsonSerializerOptions ManifestJson = new(ConnectorSettings.Json)
    {
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal FileStream Lock()
    {
        var path = LocalFiles.Confined(vault, ".forever-atlas-wtf.lock");
        WtfBackupPaths.ExistingFile(path);
        return LocalFiles.OpenWrite(path, FileMode.OpenOrCreate, FileAccess.ReadWrite);
    }

    internal void MarkRestoreIncomplete(string safetyId)
    {
        using var marker = LocalFiles.OpenWrite(RestoreMarkerPath(safetyId), FileMode.CreateNew, FileAccess.Write);
        marker.Flush(flushToDisk: true);
    }

    internal void ClearRestoreMarker(string safetyId) => File.Delete(RestoreMarkerPath(safetyId));

    internal async Task<WtfBackupManifest> Create(WtfBackupPaths source, IEnumerable<string> paths, bool safety, CancellationToken cancellationToken)
    {
        var selected = paths.Take(MaxFiles + 1).Order(StringComparer.Ordinal).ToArray();
        var names = new HashSet<string>(WtfBackupPaths.Names);
        if (selected.Length > MaxFiles || selected.Any(path => !WtfBackupPaths.IsAllowed(path) || !names.Add(path.Normalize())))
            throw new WtfBackupException("The backup exceeds 1,024 files or contains unsupported or conflicting WTF paths.");

        var id = $"{DateTime.UtcNow.ToString(TimestampFormat, CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}";
        var pending = LocalFiles.Confined(vault, $".pending-{id}");
        var destination = BackupDirectory(id);
        if (Directory.Exists(pending) || File.Exists(pending)) throw new IOException();
        Directory.CreateDirectory(pending);
        var written = new List<string>();
        try
        {
            var files = await WritePayloads(source, selected, safety, pending, written, cancellationToken);
            if (!safety && files.Length == 0) throw new WtfBackupException("No matching WTF files were found; no backup was created.");
            var manifest = new WtfBackupManifest(Schema, id, source.Scope, safety, files);
            await WriteNew(pending, ManifestName, JsonSerializer.SerializeToUtf8Bytes(manifest, ManifestJson), written, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            LocalFiles.VerifyNoLinks(pending);
            LocalFiles.VerifyNoLinks(destination);
            Directory.Move(pending, destination);
            return manifest;
        }
        catch
        {
            // Clean only files created by this invocation, never recursively delete an unexpected entry.
            try { RemoveFiles(pending, written); }
            catch (Exception error) when (Errors.IsExpected(error) || error is WtfBackupException)
            {
                Console.Error.WriteLine("An incomplete .pending backup could not be removed. It cannot be restored.");
            }
            throw;
        }
    }

    static async Task<WtfBackupFile[]> WritePayloads(WtfBackupPaths source, string[] paths, bool safety, string pending, List<string> written, CancellationToken cancellationToken)
    {
        var files = new List<WtfBackupFile>();
        var remaining = MaxBytes;
        foreach (var relative in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (WtfBackupPaths.IsSavedVariablesFor(relative, AtlasPrivateSavedVariables.Assignment)) continue;
            var path = source.Target(relative);
            if (safety && !WtfBackupPaths.ExistingFile(path)) continue;
            var bytes = await Read(path, Math.Min(remaining, MaxFileBytes), cancellationToken);
            // WoW writes both globals to ForeverAtlas.lua. Strip the private one before writing any backup payload.
            if (WtfBackupPaths.IsSavedVariablesFor(relative, "ForeverAtlas"))
                bytes = AtlasPrivateSavedVariables.WithoutHistory(bytes) ??
                    throw new WtfBackupException("Forever Atlas history could not be excluded safely; no backup was created.");
            remaining -= bytes.Length;
            await WriteNew(pending, PayloadName(files.Count), bytes, written, cancellationToken);
            files.Add(new(relative, bytes.Length, Hash(bytes)));
        }
        return files.ToArray();
    }

    internal async Task<WtfBackupManifest> Load(string id, CancellationToken cancellationToken)
    {
        var directory = BackupDirectory(id);
        var bytes = await Read(LocalFiles.Confined(directory, ManifestName), MaxManifestBytes, cancellationToken);
        var manifest = JsonSerializer.Deserialize<WtfBackupManifest>(bytes, ManifestJson);
        if (manifest is not { Schema: Schema, Files.Length: <= MaxFiles } || manifest.Id != id || !IsHash(manifest.Scope) ||
            (!manifest.Safety && manifest.Files.Length == 0))
            throw new WtfBackupException("The backup manifest has an invalid ID, scope or schema.");
        ValidateFiles(manifest.Files);
        return manifest;
    }

    internal async Task<Dictionary<string, byte[]>> Verify(WtfBackupManifest manifest, Func<string, bool>? select, CancellationToken cancellationToken)
    {
        var selected = new Dictionary<string, byte[]>(WtfBackupPaths.Names);
        var directory = BackupDirectory(manifest.Id);
        EnsureLayout(directory, manifest.Files.Length);
        for (var index = 0; index < manifest.Files.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = manifest.Files[index];
            var bytes = await Read(LocalFiles.Confined(directory, PayloadName(index)), (int)file.Size, cancellationToken);
            if (!Matches(file, bytes)) throw new WtfBackupException("A backup file failed its size or SHA-256 check.");
            if (select?.Invoke(file.Path) == true) selected.Add(file.Path, bytes);
        }
        return selected;
    }

    internal async Task Prune(WtfBackupManifest latest, int keep, string? protectedId, CancellationToken cancellationToken)
    {
        try
        {
            var matching = await RetentionCandidates(latest, protectedId, cancellationToken);
            // Reserve space for the newly published backup and, if applicable, the safety backup just restored.
            var keepOther = Math.Max(0, keep - (protectedId is null ? 1 : 2));
            foreach (var old in matching.OrderByDescending(item => item.Id, StringComparer.Ordinal).Skip(keepOther))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var directory = BackupDirectory(old.Id);
                EnsureLayout(directory, old.Count);
                RemoveFiles(directory, Enumerable.Range(0, old.Count).Select(PayloadName).Append(ManifestName));
            }
        }
        catch (Exception error) when (Errors.IsExpected(error) || error is WtfBackupException)
        {
            Console.Error.WriteLine("Backup retention did not finish. Check the backup directory for unexpected or inaccessible entries.");
        }
    }

    async Task<List<(string Id, int Count)>> RetentionCandidates(WtfBackupManifest latest, string? protectedId, CancellationToken cancellationToken)
    {
        LocalFiles.VerifyNoLinks(vault);
        var roots = Directory.EnumerateFileSystemEntries(vault).Take(MaxVaultEntries + 1).ToArray();
        if (roots.Length > MaxVaultEntries) throw new WtfBackupException("The backup directory has too many entries.");
        var names = roots.Select(Path.GetFileName).ToHashSet(WtfBackupPaths.Names);
        var matching = new List<(string Id, int Count)>();
        foreach (var path in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var id = Path.GetFileName(path);
            if (id == latest.Id || id == protectedId || !IsId(id)) continue;
            var manifest = await Load(id, cancellationToken);
            if (manifest.Safety && names.Contains(RestoreMarkerPrefix + id)) continue;
            if (manifest.Scope == latest.Scope && manifest.Safety == latest.Safety) matching.Add((id, manifest.Files.Length));
        }
        return matching;
    }

    internal static bool IsId(string? id) => id is { Length: 56 } && id[23] == '-' &&
        DateTime.TryParseExact(id.AsSpan(0, 23), TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) &&
        id.AsSpan(24).IndexOfAnyExcept("0123456789abcdef") < 0;

    internal static bool Matches(WtfBackupFile file, byte[] bytes) => bytes.LongLength == file.Size && Hash(bytes) == file.Sha256;

    internal static async Task<byte[]> Read(string path, int limit, CancellationToken cancellationToken)
    {
        if (!WtfBackupPaths.ExistingFile(path)) throw new WtfBackupException("A required file is missing.");
        await using var file = LocalFiles.OpenRead(path);
        if (file.Length > limit) throw new WtfBackupException("A file exceeds its expected size or the backup byte limits.");
        return await LocalFiles.Read(file, limit, cancellationToken);
    }

    static void ValidateFiles(IEnumerable<WtfBackupFile> files)
    {
        long total = 0;
        var names = new HashSet<string>(WtfBackupPaths.Names);
        foreach (var file in files)
        {
            if (file is not { Path: { }, Size: >= 0 and <= MaxFileBytes } || !WtfBackupPaths.IsAllowed(file.Path) ||
                !IsHash(file.Sha256) || !names.Add(file.Path.Normalize()) || (total += file.Size) > MaxBytes)
                throw new WtfBackupException("The manifest contains an unsupported, duplicate or oversized WTF file entry.");
        }
    }

    string RestoreMarkerPath(string safetyId)
    {
        if (!IsId(safetyId)) throw new WtfBackupException("Expected a valid safety backup ID.");
        return LocalFiles.Confined(vault, RestoreMarkerPrefix + safetyId);
    }

    string BackupDirectory(string id)
    {
        if (!IsId(id)) throw new WtfBackupException("Specify the exact backup ID printed by the Connector.");
        return LocalFiles.Confined(vault, id);
    }

    static void EnsureLayout(string directory, int count)
    {
        LocalFiles.VerifyNoLinks(directory);
        var expected = new HashSet<string>(Enumerable.Range(0, count).Select(PayloadName).Append(ManifestName), StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFileSystemEntries(directory))
        {
            if (!expected.Remove(Path.GetFileName(path)) || !WtfBackupPaths.ExistingFile(path))
                throw new WtfBackupException("The backup folder contains unexpected entries.");
        }
        if (expected.Count != 0) throw new WtfBackupException("The backup folder is incomplete.");
    }

    static async Task WriteNew(string directory, string name, byte[] bytes, List<string> written, CancellationToken cancellationToken)
    {
        var path = LocalFiles.Confined(directory, name);
        await using var file = LocalFiles.OpenWrite(path, FileMode.CreateNew, FileAccess.Write, FileOptions.Asynchronous);
        written.Add(name);
        await file.WriteAsync(bytes, cancellationToken);
        file.Flush(flushToDisk: true);
    }

    static void RemoveFiles(string directory, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var path = LocalFiles.Confined(directory, name);
            if (WtfBackupPaths.ExistingFile(path)) File.Delete(path);
        }
        LocalFiles.VerifyNoLinks(directory);
        Directory.Delete(directory, recursive: false);
    }

    static string PayloadName(int index) => index.ToString("D4", CultureInfo.InvariantCulture) + ".data";
    static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    static bool IsHash(string? hash) => hash is { Length: 64 } && hash.AsSpan().IndexOfAnyExcept("0123456789ABCDEF") < 0;
}
