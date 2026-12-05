using System.ComponentModel;
using System.Diagnostics;

namespace ForeverAtlas.Connector;

internal static class GameWriteHint
{
    const string NextWrite = "SavedVariables are written on logout or /reload. With sync running, the Connector will check the next write and import supported changes.";
    internal static readonly TimeSpan QuietPeriod = TimeSpan.FromMinutes(1);

    internal static string? For(DateTimeOffset fileWrite, DateTimeOffset? lastSync, DateTimeOffset now, bool gameAppearsRunning)
    {
        if (gameAppearsRunning)
            return $"Waiting for logout or /reload: WoW appears to be running (Windows process-name check) and there is no new SavedVariables write to import. {NextWrite}";
        if (lastSync is not { } sync || fileWrite > sync) return null;
        return now - sync >= QuietPeriod
            ? $"If WoW is open, the Connector may be waiting for logout or /reload: this file is no newer than its last successful Connector activity. That does not confirm the game is running. {NextWrite}"
            : null;
    }

    internal static DateTimeOffset? LatestGameStart()
    {
        if (!OperatingSystem.IsWindows()) return null;

        Process[] processes;
        try { processes = Process.GetProcesses(); }
        catch (Exception error) when (ProcessUnavailable(error)) { return null; }

        DateTimeOffset? latest = null;
        foreach (var process in processes)
        {
            using (process)
            {
                if (GameStart(process) is not { } start) continue;
                if (latest is null || start > latest.Value) latest = start;
            }
        }
        return latest;
    }

    static DateTimeOffset? GameStart(Process process)
    {
        try
        {
            return process.ProcessName.ToUpperInvariant() is "WOW" or "WOW-64" or "WOWCLASSIC" or "WOWCLASSICT" or "WOWFOREVER"
                ? new DateTimeOffset(process.StartTime) : null;
        }
        catch (Exception error) when (ProcessUnavailable(error)) { return null; }
    }

    static bool ProcessUnavailable(Exception error) =>
        error is Win32Exception or InvalidOperationException or NotSupportedException or UnauthorizedAccessException;
}
