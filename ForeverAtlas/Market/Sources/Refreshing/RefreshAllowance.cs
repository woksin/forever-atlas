namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>One external refresh at a time, with at least an hour between requests for the same feed.</summary>
internal sealed class RefreshAllowance(TimeProvider clock)
{
    internal static readonly TimeSpan MinimumInterval = TimeSpan.FromHours(1);

    DateTimeOffset _next;
    int _inProgress;

    internal IDisposable? TryStart()
    {
        if (Interlocked.CompareExchange(ref _inProgress, 1, 0) != 0) return null;
        var now = clock.GetUtcNow();
        if (now < _next)
        {
            End();
            return null;
        }

        _next = now + MinimumInterval;
        return new Lease(this);
    }

    void End() => Volatile.Write(ref _inProgress, 0);

    sealed class Lease(RefreshAllowance allowance) : IDisposable
    {
        public void Dispose() => allowance.End();
    }
}
