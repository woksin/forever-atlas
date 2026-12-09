namespace ForeverAtlas.Connector;

// ExportAudience: Private. Account-scoped WTF files and restore safety copies stay in the local vault.
internal static class WtfBackupCommand
{
    internal static bool IsRequested(string[] command) => command is ["backup" or "verify" or "restore", ..];

    internal static async Task<int> Run(string[] command, string config, CancellationToken cancellationToken)
    {
        var request = Parse(command);
        if (request is null)
        {
            ConnectorLog.Error("Usage: Connector [--config <file>] backup [--include-settings] | verify <backup-id> | restore <backup-id> --confirm --game-closed [--only <AddonName>]");
            return 2;
        }

        try
        {
            var settings = await ConnectorSettings.Load(Path.GetFullPath(config), cancellationToken);
            var store = new WtfBackupStore(WtfBackupPaths.Vault(settings));
            using var vaultLock = store.Lock();
            if (request is { Verb: "verify", Id: { } verifyId })
            {
                var manifest = await store.Load(verifyId, cancellationToken);
                await store.Verify(manifest, select: null, cancellationToken);
                Console.WriteLine($"Backup {manifest.Id} verified ({manifest.Files.Length} files).");
                return 0;
            }

            var paths = WtfBackupPaths.ForAccount(settings);
            var keep = settings.WtfBackup!.Keep;
            if (request.Id is not null)
                await Restore(store, paths, request, keep, cancellationToken);
            else
            {
                var manifest = await store.Create(paths, paths.Discover(request.IncludeSettings, cancellationToken), safety: false, cancellationToken);
                Console.WriteLine($"Backup {manifest.Id} created ({manifest.Files.Length} files).");
                await store.Prune(manifest, keep, protectedId: null, cancellationToken);
            }
            return 0;
        }
        catch (Exception error) when (error is WtfBackupException or ReadableCleanupCredentialConfig)
        {
            ConnectorLog.Error(error.Message);
            return 1;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            ConnectorLog.Error("WTF backup operation cancelled.");
            return 1;
        }
        catch (Exception error) when (Errors.IsExpected(error))
        {
            ConnectorLog.Error("The WTF backup operation could not finish. Check the private backup directory, configured paths, permissions, available disk space and manifest.");
            return 1;
        }
    }

    static Request? Parse(string[] command) => command switch
    {
        ["backup"] => new("backup"),
        ["backup", "--include-settings"] => new("backup", IncludeSettings: true),
        ["verify", var id] when WtfBackupStore.IsId(id) => new("verify", id),
        ["restore", var id, "--confirm", "--game-closed"] when WtfBackupStore.IsId(id) => new("restore", id),
        ["restore", var id, "--confirm", "--game-closed", "--only", var addon]
            when WtfBackupStore.IsId(id) && !string.IsNullOrWhiteSpace(addon) && !addon.StartsWith('-') &&
                WtfBackupPaths.PathPart(addon + ".lua") => new("restore", id, Addon: addon),
        _ => null
    };

    static async Task Restore(WtfBackupStore store, WtfBackupPaths paths, Request request, int keep, CancellationToken cancellationToken)
    {
        var manifest = await store.Load(request.Id!, cancellationToken);
        if (manifest.Scope != paths.Scope) throw new WtfBackupException("This backup belongs to a different WoW root, install or account.");
        var files = await store.Verify(manifest, request.Includes, cancellationToken);
        if (files.Count == 0) throw new WtfBackupException("No files match this restore. Nothing was changed.");

        // Creating the safety backup checks every target before writing anything in WTF.
        var safety = await store.Create(paths, files.Keys, safety: true, cancellationToken);
        await store.Verify(safety, select: null, cancellationToken);
        Console.WriteLine($"Safety backup {safety.Id} created ({safety.Files.Length} previous files).");
        store.MarkRestoreIncomplete(safety.Id);
        await RestoreFiles(paths, files, safety, cancellationToken);
        Console.WriteLine($"Restored {files.Count} files from backup {manifest.Id}.");
        store.ClearRestoreMarker(safety.Id);
        await store.Prune(safety, keep, protectedId: manifest.Safety ? manifest.Id : null, cancellationToken);
    }

    static async Task RestoreFiles(WtfBackupPaths paths, Dictionary<string, byte[]> files, WtfBackupManifest safety, CancellationToken cancellationToken)
    {
        var previous = safety.Files.ToDictionary(file => file.Path, WtfBackupPaths.Names);
        try
        {
            foreach (var (relative, bytes) in files)
                await Replace(paths, relative, bytes, previous.GetValueOrDefault(relative), cancellationToken);
        }
        catch (Exception error) when (Errors.IsExpected(error) || error is WtfBackupException)
        {
            Console.Error.WriteLine($"Restore did not finish; some files may have been replaced. Keep the game closed and use safety backup {safety.Id} to recover previous files.");
            throw;
        }
    }

    static async Task Replace(WtfBackupPaths paths, string relative, byte[] bytes, WtfBackupFile? original, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = paths.Target(relative);
        var parent = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(parent);
        var temporary = LocalFiles.Confined(parent, $".forever-atlas-wtf-{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            await using (var output = LocalFiles.OpenWrite(temporary, FileMode.CreateNew, FileAccess.Write, FileOptions.Asynchronous))
            {
                created = true;
                await output.WriteAsync(bytes, cancellationToken);
                output.Flush(flushToDisk: true);
            }
            await CheckUnchanged(paths.Target(relative), original, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            LocalFiles.VerifyNoLinks(temporary);
            LocalFiles.VerifyNoLinks(path);
            File.Move(temporary, path, overwrite: original is not null);
            created = false;
        }
        finally
        {
            if (created && WtfBackupPaths.ExistingFile(temporary)) File.Delete(temporary);
        }
    }

    static async Task CheckUnchanged(string path, WtfBackupFile? previous, CancellationToken cancellationToken)
    {
        var exists = WtfBackupPaths.ExistingFile(path);
        if (previous is null && !exists) return;
        if (previous is not null && exists && WtfBackupStore.Matches(previous, await WtfBackupStore.Read(path, (int)previous.Size, cancellationToken))) return;
        throw new WtfBackupException("A WTF file changed after the safety backup. Stop other programs that might be writing to WTF before retrying.");
    }

    sealed record Request(string Verb, string? Id = null, bool IncludeSettings = false, string? Addon = null)
    {
        internal bool Includes(string path) => Addon is null || WtfBackupPaths.IsSavedVariablesFor(path, Addon);
    }
}
