using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using ForeverAtlas.Market.Sources.Health;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>The queue is reconstructed from health after restart; no player data or request is copied into a job.</summary>
internal sealed record RefreshRetry(ProviderId Provider, SourceHealth[] Pending, DateTimeOffset? NextRetryAt, DateTimeOffset ManualRetryAt)
{
    internal static DateTimeOffset? ManualRetryAtFor(IEnumerable<SourceHealth> rows) =>
        rows.Max(row => (DateTimeOffset?)row.LastAttemptAt) + RefreshAllowance.MinimumInterval;

    internal static RefreshRetry? For(SourceDescriptor source, SourceHealth[] health)
    {
        // Automatic traffic is permitted only for the configured online snapshot adapter, never fixtures or imports.
        if (source.Id.Value != AuctionHouseTkProvider.Id || !source.Policy.Enabled) return null;
        var rows = health.Where(row => row.ProviderId == source.Id).ToArray();
        var failures = new SourceOutages(rows).Failures;
        if (failures.Length == 0) return null;

        var latestAttempt = rows.Max(row => row.LastAttemptAt);
        var manualAt = latestAttempt + RefreshAllowance.MinimumInterval;
        // No scoped request can succeed until a permanent discovery failure has been addressed.
        if (failures.Any(row => row.MarketKey == MarketKey.NotSet && !IsTransient(row)))
            return new(source.Id, [], null, manualAt);

        var pending = failures.Where(IsTransient).ToArray();
        if (pending.Length == 0) return new(source.Id, [], null, manualAt);
        var retries = pending.Max(row => row.ConsecutiveFailures);
        var delay = RefreshAllowance.MinimumInterval * (1 << Math.Clamp(retries - 1, 0, 3));
        return new(source.Id, pending, latestAttempt + delay, manualAt);
    }

    static bool IsTransient(SourceHealth row) => row.LastFailureClass is FailureClasses.Unavailable or FailureClasses.RateLimited;
}
