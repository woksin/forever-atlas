namespace ForeverAtlas.Connector;

internal sealed class ConnectorBackground(string config)
{
    static readonly TimeSpan PauseCheckInterval = TimeSpan.FromSeconds(2);
    internal string PausePath { get; } = config + ".watch-paused";

    internal bool IsPaused()
    {
        if (!LocalFiles.ExistsForCleanup(PausePath)) return false;
        try
        {
            using var marker = LocalFiles.OpenRead(PausePath);
            if (marker.Length != 0) throw new BackgroundCommandError("Connector pause marker is invalid.");
            return true;
        }
        catch (FileNotFoundException) { return false; } // Resume removed the marker during the check.
    }

    internal async Task SetPaused(bool paused, CancellationToken cancellationToken)
    {
        LoginPathPolicy.Verify(PausePath, requireUserOwner: true);
        if (paused)
        {
            if (!IsPaused()) await LocalFiles.Replace(PausePath, "", cancellationToken, userOnly: true);
            ConnectorLog.Write("Background watch paused. Work already in progress may finish. Use resume to continue.");
        }
        else
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsPaused()) LocalFiles.DeleteAndVerify(PausePath);
            ConnectorLog.Write("Background watch is allowed to sync. This does not start a stopped watcher.");
        }
    }

    internal static Task WaitWhilePaused(CancellationToken cancellationToken) => Task.Delay(PauseCheckInterval, cancellationToken);

    internal static async Task<bool> CheckErasure(WorkspaceErasureCleanup erasure, string cursorPath, CancellationToken cancellationToken)
    {
        while (true)
        {
            try { return await erasure.StopIfErased(cursorPath, cancellationToken); }
            catch (CleanupCheckUnavailable) when (!cancellationToken.IsCancellationRequested)
            {
                ConnectorLog.Error("Background watch is waiting for the local app. Sync is suspended until cleanup status can be checked.");
                await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
            }
        }
    }

    internal async Task Report(bool usesDefaultConfig, CancellationToken cancellationToken)
    {
        try
        {
            ConnectorLog.Write(IsPaused()
                ? "Background watch: paused (run resume to continue)."
                : "Background watch: allowed to sync (not a running-process check; run pause to suspend).");
        }
        catch (Exception error) when (Errors.IsExpected(error))
        {
            ConnectorLog.Write("Background watch: pause state unavailable. Check the pause file beside the Connector configuration.");
        }
        if (!usesDefaultConfig) return;
        try
        {
            var enabled = await ConnectorLoginItem.IsInstalled(cancellationToken);
            ConnectorLog.Write(enabled ? "Start at login: registered (subject to OS settings)." : "Start at login: not registered.");
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            ConnectorLog.Write("Start at login: unavailable. Check the local login-item folder and permissions.");
        }
    }

    internal static async Task ChangeLoginItem(string config, bool usesDefaultConfig, bool enable, CancellationToken cancellationToken)
    {
        if (!usesDefaultConfig) throw new BackgroundCommandError("Start at login uses the default Connector configuration only.");
        if (enable)
        {
            await ConnectorLoginItem.Enable(config, cancellationToken);
            ConnectorLog.Write("Connector registered for the next login. This does not start a watcher now.");
        }
        else
        {
            await ConnectorLoginItem.Disable(cancellationToken);
            ConnectorLog.Write("Connector login item removed. Use pause to suspend an already running background watcher.");
        }
    }
}

internal sealed class BackgroundCommandError(string message) : IOException(message);
