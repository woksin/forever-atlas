using System.Threading.RateLimiting;

namespace ForeverAtlas.Advisor;

internal sealed class AdvisorBudget : IDisposable
{
    readonly FixedWindowRateLimiter _limiter = new(new()
    {
        PermitLimit = 60, Window = TimeSpan.FromDays(1), QueueLimit = 0, AutoReplenishment = true
    });

    public int RemainingToday => (int)_limiter.GetStatistics()!.CurrentAvailablePermits;

    public RateLimitLease AttemptAcquire() => _limiter.AttemptAcquire();

    public void Dispose() => _limiter.Dispose();
}
