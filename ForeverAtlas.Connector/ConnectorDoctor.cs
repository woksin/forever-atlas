namespace ForeverAtlas.Connector;

internal static class ConnectorDoctor
{
    internal static async Task<int> Run(ConnectorSettings settings, string cursorPath, CancellationToken cancellationToken)
    {
        var paired = ReportPairing(settings);
        if (settings.AddonsInstall is not null)
        {
            try { OwnAddonInstall.Print(await OwnAddonInstall.Check(settings, settings.AddonsInstallPath(), cancellationToken)); }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error)) { OwnAddonInstall.Print(["scan-incomplete"]); }
        }
        var cursor = await ReadCursor(cursorPath, cancellationToken);
        var count = settings.Sources.Length + settings.AuctionatorSources.Length;
        ConnectorLog.Write($"Configured sources: {count}.");
        if (count == 0)
        {
            ConnectorLog.Write("Use discover to find the local installation and configure at least one SavedVariables source.");
            return 1;
        }

        var context = new CheckContext(paired, cursor, GameWriteHint.LatestGameStart());
        var healthy = paired && cursor is not null;
        for (var index = 0; index < settings.Sources.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = settings.Sources[index];
            var check = new SourceCheck($"Source {index + 1}", () => settings.SourcePath(source),
                path => Synchronization.Key(settings, source, path), $"import --dry-run {index + 1}");
            healthy &= ReportSource(check, context);
        }
        for (var index = 0; index < settings.AuctionatorSources.Length; index++)
        {
            var source = settings.AuctionatorSources[index];
            cancellationToken.ThrowIfCancellationRequested();
            var check = new SourceCheck($"Auctionator {index + 1} (unverified-0)", () => source.PathUnder(settings.WowRoots),
                path => Synchronization.AuctionatorKey(settings, source, path), "auctionator --dry-run <mapping-name>");
            healthy &= ReportSource(check, context);
        }
        return healthy ? 0 : 1;
    }

    static bool ReportPairing(ConnectorSettings settings)
    {
        try { _ = settings.LocalEndpoint(); }
        catch (InvalidDataException)
        {
            ConnectorLog.Write("Local pairing: missing or invalid. Set a loopback app URL and a workspace ID in the Connector configuration.");
            return false;
        }
        ConnectorLog.Write("Local pairing: configured (app reachability not checked).");
        return true;
    }

    static async Task<Dictionary<string, CursorEntry>?> ReadCursor(string path, CancellationToken cancellationToken)
    {
        try { return await Synchronization.LoadCursor(path, cancellationToken); }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            ConnectorLog.Write("Local sync history is unreadable. Check access to the Connector cursor beside the configuration and retry.");
            return null;
        }
    }

    static bool ReportSource(SourceCheck source, CheckContext context)
    {
        var history = context.Paired ? context.Cursor : null;
        string path;
        DateTimeOffset? lastSync;
        try
        {
            path = source.Path();
            lastSync = history?.GetValueOrDefault(source.Key(path))?.SyncedAt;
        }
        catch (Exception error) when (Errors.IsExpected(error))
        {
            ConnectorLog.Write($"{source.Label}: last successful Connector activity: unknown. {ResolveProblem(error)}");
            return false;
        }

        ConnectorLog.Write($"{source.Label}: last successful Connector activity: {lastSync?.ToString("O") ?? (history is null ? "unknown" : "never")}.");
        var (lastWrite, issue) = SourceFileCheck.Probe(path);
        var account = SourceFileCheck.AccountDirectory(path);
        if (SourceFileCheck.RealmFolderNote(account) is { } realmNote) ConnectorLog.Write($"  {realmNote}");
        if (lastWrite is not { } written)
        {
            ConnectorLog.Write($"  {issue}");
            return false;
        }

        ReportFreshness(account, written, lastSync, context.GameStartedAt);
        if (context.Paired) ConnectorLog.Write($"  With the app open, use {source.Preview} to preview the current file, or run sync to watch for the next write.");
        return true;
    }

    static string ResolveProblem(Exception error) => error is UnauthorizedAccessException or IOException
        ? "SavedVariables path is unreadable or locked. Check permissions and retry when the game has finished saving."
        : "Source path is invalid or not safe to access. Use discover and check the configured relative path.";

    static void ReportFreshness(string account, DateTimeOffset written, DateTimeOffset? lastSync, DateTimeOffset? gameStartedAt)
    {
        ConnectorLog.Write($"  SavedVariables is available; last modified: {written:O}.");
        if (SourceFileCheck.AccountSettingsWrite(account) is { } playMarker)
        {
            if (written < playMarker)
                ConnectorLog.Write($"  SavedVariables predates an account settings write ({playMarker:O}), a clue of more recent play, not a recorded play time. Log in with the addon enabled, then log out or use /reload.");
        }
        else if (gameStartedAt is null)
            ConnectorLog.Write("  Last play is unknown: no usable account settings time or game-process signal.");
        if (GameWriteHint.For(written, lastSync, DateTimeOffset.UtcNow, gameAppearsRunning: written < gameStartedAt) is { } hint)
            ConnectorLog.Write($"  {hint}");
    }

    sealed record SourceCheck(string Label, Func<string> Path, Func<string, string> Key, string Preview);
    sealed record CheckContext(bool Paired, Dictionary<string, CursorEntry>? Cursor, DateTimeOffset? GameStartedAt);
}
