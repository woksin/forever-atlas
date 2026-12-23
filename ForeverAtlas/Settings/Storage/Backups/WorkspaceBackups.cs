// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Settings.Storage.Backups;

public sealed class WorkspaceBackups(IConfiguration configuration, IServiceScopeFactory scopes, TimeProvider clock)
{
    enum Trigger { Startup, Prepare, Scheduled }

    readonly SemaphoreSlim _gate = new(1);
    string? _failure;

    internal Task<bool> CheckStartup(string version, CancellationToken token) => WithVault(async (points, ct) =>
    {
        var last = points.LastVersion;
        if (last == version) return false;
        if (last is not null)
        {
            var preferences = points.Preferences;
            if (!preferences.BeforeUpdate) return false;
            if (!(await Capture(points, preferences, Trigger.Startup, ct)).Success)
            {
                points.RecordFailure("startup", ct);
                return false;
            }
        }
        return true;
    }, token, failure: "startup");

    internal Task CommitStartup(string version, CancellationToken token) => WithVault((points, ct) =>
    {
        if (points.Failure == "startup") points.ClearFailure();
        points.RememberVersion(version, ct);
        return Task.FromResult(true);
    }, token, failure: "startup");

    internal Task<bool> Prepare(CancellationToken token) => WithVault(async (points, ct) =>
    {
        var preferences = points.Preferences;
        if (!preferences.BeforeUpdate) return false;
        var (success, _) = await Capture(points, preferences, Trigger.Prepare, ct);
        if (success && points.Failure == "prepare") points.ClearFailure();
        if (!success && points.Failure != "startup") points.RecordFailure("prepare", ct);
        return success;
    }, token, failure: "prepare");

    internal Task Tick(CancellationToken token) => WithVault(async (points, ct) =>
    {
        var preferences = points.Preferences;
        if (!preferences.Enabled) return true;
        var (success, attempted) = await Capture(points, preferences, Trigger.Scheduled, ct);
        var previous = points.Failure;
        if (attempted && success && previous == "scheduled") points.ClearFailure();
        else if (!success && previous is null) points.RecordFailure("scheduled", ct);
        return success;
    }, token, failure: "scheduled");

    async Task<(bool Success, bool Attempted)> Capture(RestorePoints points, BackupPreferences preferences, Trigger trigger, CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var (source, workspaces) = trigger is Trigger.Startup
            ? await ChronicleStart.Read(limit => List(scope.ServiceProvider, true, limit), clock, token)
            : await List(scope.ServiceProvider, false, token);
        var success = true;
        var attempted = false;
        foreach (var workspace in workspaces)
        {
            token.ThrowIfCancellationRequested();
            if (trigger is Trigger.Scheduled && !IsDue(points.LastAttempt(workspace), preferences.IntervalDays)) continue;
            switch (await CapturePoint(source, points, workspace, preferences.KeepLast, token))
            {
                case true: attempted = true; break;
                case false: attempted = true; success = false; break;
            }
        }
        return (success, attempted);
    }

    static async Task<(BackupSource Source, Guid[] Workspaces)> List(IServiceProvider services, bool beforeStartup, CancellationToken token)
    {
        var source = await BackupSource.Resolve(services, token, beforeStartup);
        return (source, await source.Workspaces(token));
    }

    bool IsDue(DateTimeOffset? last, int intervalDays) => last is null || clock.GetUtcNow() - last.Value >= TimeSpan.FromDays(intervalDays);

    async Task<bool?> CapturePoint(BackupSource source, RestorePoints points, Guid workspace, int keep, CancellationToken token)
    {
        byte[]? bytes;
        try { bytes = await source.Capture(workspace, token); }
        catch (Exception) when (!token.IsCancellationRequested) { bytes = null; }

        // A deletion can start during the export. The erasure repair takes this same vault lock, so a
        // file cannot outlive a completed repair even if the barrier is set just after this check.
        if (await source.IsRetired(workspace).WaitAsync(token)) return null;
        try { points.Record(workspace, clock.GetUtcNow(), bytes, keep, token); }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            bytes = null;
            // Even the failure receipt may be unwritable. Never log the exception or backup data.
            try { points.Record(workspace, clock.GetUtcNow(), null, keep, token); }
            catch (Exception) when (!token.IsCancellationRequested) { }
        }
        return bytes is not null;
    }

    internal Task<BackupOverview> Overview(CancellationToken token) => WithVault(async (points, ct) =>
    {
        var list = points.List();
        if (list.Length == 0) return new BackupOverview(points.Preferences, [], VisibleFailure(points));
        await using var scope = scopes.CreateAsyncScope();
        var source = await BackupSource.Resolve(scope.ServiceProvider, ct);
        var visible = new List<RestorePoint>();
        foreach (var group in list.GroupBy(point => point.Workspace))
            if (!await source.IsRetired(group.Key).WaitAsync(ct)) visible.AddRange(group);
        return new BackupOverview(points.Preferences, [.. visible.OrderByDescending(point => point.Time)], VisibleFailure(points));
    }, token);

    string? VisibleFailure(RestorePoints points) => points.Failure is "startup" ? "startup" : _failure ?? points.Failure;

    internal Task<bool> SetPreferences(BackupPreferences settings, CancellationToken token) => WithVault((points, ct) =>
    {
        points.SetPreferences(settings, ct);
        return Task.FromResult(true);
    }, token);

    internal Task<byte[]?> Download(Guid workspace, Guid id, CancellationToken token) => WithVault(async (points, ct) =>
    {
        await using var scope = scopes.CreateAsyncScope();
        var source = await BackupSource.Resolve(scope.ServiceProvider, ct);
        if (await source.IsRetired(workspace).WaitAsync(ct)) return null;
        return points.Download(workspace, id, WorkspaceImportFile.MaxBytes);
    }, token);

    internal Task Erase(Guid workspace, CancellationToken token) => WithVault((points, _) =>
    {
        points.Erase(workspace);
        return Task.FromResult(true);
    }, token);

    async Task<T> WithVault<T>(Func<RestorePoints, CancellationToken, Task<T>> action, CancellationToken token, string? failure = null)
    {
        var entered = false;
        try
        {
            await _gate.WaitAsync(token);
            entered = true;
            using var directory = BackupDirectory.Open(configuration);
            var points = new RestorePoints(directory);
            try
            {
                var result = await action(points, token);
                if (failure is not null && _failure == failure) _failure = null;
                return result;
            }
            catch when (failure is not null)
            {
                PersistFailure(points, failure);
                throw;
            }
        }
        catch (Exception) when (failure is not null)
        {
            // Privacy: never send exceptions, filenames, database content or backup bytes to telemetry.
            if (_failure is null || failure == "startup") _failure = failure;
            return default!;
        }
        finally { if (entered) _gate.Release(); }
    }

    // An operation may have timed out. Still try to record a small, generic receipt without masking a prior failure.
    static void PersistFailure(RestorePoints points, string failure)
    {
        try
        {
            if (failure == "startup" || points.Failure is null) points.RecordFailure(failure, CancellationToken.None);
        }
        catch { } // The vault may be unwritable; WithVault retains a code in memory as a fallback.
    }
}
