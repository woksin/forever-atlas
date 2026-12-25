using System.Diagnostics;

namespace ForeverAtlas.Connector;

internal sealed class GeneratedCaches(ConnectorSettings settings, string cursorPath)
{
    static readonly Dictionary<string, Func<ConnectorSettings, string, CancellationToken, Task<bool>>> _writers = new(StringComparer.Ordinal)
    {
        ["agenda"] = Agenda.Write,
        ["also-on"] = AlsoOn.Write,
        ["craft-queue"] = CraftQueue.Write,
        ["farm-pace"] = FarmPace.Write,
        ["level-splits"] = LevelSplits.Write,
        ["goals"] = Goals.Write,
        ["mail"] = Mail.Write,
        ["raidprep"] = RaidPrep.Write,
        ["recommendations"] = Recommendations.Write,
        ["route"] = Route.Write,
        ["sell"] = Sell.Write,
        ["sell-hints"] = SellHints.Write,
        ["session-plan"] = SessionPlan.Write,
        ["shopping"] = Shopping.Write,
        ["targets"] = Targets.Write,
        ["tooltip-prices"] = TooltipPrices.Write,
        ["opportunity-checklist"] = OpportunityChecklist.Write
    };

    readonly (string Name, string Input)[] _enabled = settings.CacheRefreshInputs
        .Where(input => input.Value is not null).Select(input => (input.Key, input.Value!)).ToArray();
    readonly Stopwatch _sinceRefresh = new();
    readonly TimeSpan _interval = TimeSpan.FromMinutes(settings.CacheRefreshMinutes);
    readonly PlayCaches _play = new(settings, cursorPath);
    readonly Stopwatch _sincePlay = new();

    internal static IEnumerable<string> Names => _writers.Keys.Order(StringComparer.Ordinal);
    internal static bool Supports(string name) => _writers.ContainsKey(name);

    internal TimeSpan LimitWait(TimeSpan maxWait)
    {
        if (_enabled.Length > 0) maxWait = LimitWait(maxWait, _sinceRefresh);
        return settings.PlayCharacter is null ? maxWait : LimitWait(maxWait, _sincePlay);
    }

    TimeSpan LimitWait(TimeSpan maxWait, Stopwatch since)
    {
        var remaining = _interval - since.Elapsed;
        return remaining <= TimeSpan.Zero ? TimeSpan.Zero : remaining < maxWait ? remaining : maxWait;
    }

    internal async Task RefreshIfDue(AppClient app, CancellationToken cancellationToken)
    {
        if (IsDue(_sinceRefresh)) await Refresh(app, cancellationToken);
        // Only the interval starts this one, not an import, so a failure cannot repeat faster.
        if (settings.PlayCharacter is not { } character || !IsDue(_sincePlay)) return;
        await _play.Write(app, character, cancellationToken);
        _sincePlay.Restart();
    }

    bool IsDue(Stopwatch since) => !since.IsRunning || since.Elapsed >= _interval;

    internal async Task Refresh(AppClient app, CancellationToken cancellationToken)
    {
        if (_enabled.Length == 0) return;
        var canRefresh = await HasNonDemoWorkspace(app, cancellationToken);
        foreach (var (name, input) in _enabled)
        {
            if (canRefresh) await TryWrite(name, input, cancellationToken);
            else ConnectorLog.Error($"Cache {name} not refreshed: the paired non-demo workspace could not be confirmed.");
        }
        _sinceRefresh.Restart();
    }

    static async Task<bool> HasNonDemoWorkspace(AppClient app, CancellationToken cancellationToken)
    {
        try { return await app.HasNonDemoWorkspace(cancellationToken); }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error)) { return false; }
    }

    async Task TryWrite(string name, string input, CancellationToken cancellationToken)
    {
        try { await Write(name, input, cancellationToken); }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            ConnectorLog.Error($"Cache {name} not refreshed: check its export, scope and addon settings.");
        }
    }

    internal async Task Write(string name, string input, CancellationToken cancellationToken)
    {
        if (await _writers[name](settings, input, cancellationToken))
            await CacheWriteCursor.Record(settings, cursorPath, name, cancellationToken);
    }
}
