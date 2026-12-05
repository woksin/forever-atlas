using System.Threading.RateLimiting;
using ForeverAtlas.Advisor.Mcp.Loopback;

namespace ForeverAtlas.Advisor;

internal sealed record LocalBoundary(bool Mcp);
internal sealed class PaidRequest { }
internal sealed record AdvisorSettingsWrite(bool StopsSends = false);

internal sealed class AdvisorBoundary(McpGrant? grant, TimeProvider clock) : IDisposable
{
    readonly TokenBucketRateLimiter _mcpBudget = Budget(20, 3);
    readonly TokenBucketRateLimiter _modelBudget = Budget(6, 1);
    readonly ConcurrencyLimiter _localRequests = new(new() { PermitLimit = 1, QueueLimit = 0 });
    readonly ConcurrencyLimiter _settingsWrites = new(new() { PermitLimit = 1, QueueLimit = 0 });
    readonly ConcurrencyLimiter _mcpRequests = new(new() { PermitLimit = 4, QueueLimit = 0 });

    public async Task Invoke(HttpContext http, RequestDelegate next)
    {
        var endpoint = http.GetEndpoint();
        var boundary = endpoint?.Metadata.GetMetadata<LocalBoundary>();
        if (boundary is null) { await next(http); return; }

        http.Response.Headers.CacheControl = "no-store";
        var refusal = CheckBoundary(http, boundary.Mcp);
        if (refusal != 0) { http.Response.StatusCode = refusal; return; }

        var settingsWrite = endpoint!.Metadata.GetMetadata<AdvisorSettingsWrite>();
        using var write = settingsWrite is not null ? _settingsWrites.AttemptAcquire() : null;
        // Stop writes must not wait for the request they are cancelling. Do serialize them with other settings writes.
        using var concurrency = settingsWrite?.StopsSends == true ? null : (boundary.Mcp ? _mcpRequests : _localRequests).AttemptAcquire();
        if (write?.IsAcquired == false || concurrency?.IsAcquired == false)
        {
            http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return;
        }

        var paid = endpoint.Metadata.GetMetadata<PaidRequest>() is not null;
        using var budget = SelectBudget(boundary.Mcp, paid)?.AttemptAcquire();
        if (budget?.IsAcquired == false)
        {
            http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return;
        }

        await next(http);
    }

    public void Dispose()
    {
        _mcpBudget.Dispose();
        _modelBudget.Dispose();
        _localRequests.Dispose();
        _settingsWrites.Dispose();
        _mcpRequests.Dispose();
    }

    int CheckBoundary(HttpContext http, bool mcp)
    {
        if (!LocalRequest.IsDirectLoopback(http)) return StatusCodes.Status403Forbidden;
        var refusal = mcp ? CheckMcpGrant(http) : CheckBrowserOrigin(http.Request);
        return refusal != 0 ? refusal : CheckBody(http);
    }

    int CheckMcpGrant(HttpContext http)
    {
        if (http.Request.Headers.ContainsKey("Origin")) return StatusCodes.Status403Forbidden;
        if (grant is null || !grant.Allows(http.Request, clock))
        {
            http.Response.Headers.WWWAuthenticate = "Bearer";
            return StatusCodes.Status401Unauthorized;
        }

        http.Features.Set(grant);
        return 0;
    }

    static int CheckBrowserOrigin(HttpRequest request) =>
        LocalRequest.IsSameOrigin(request, requireOrigin: !HttpMethods.IsGet(request.Method)) ? 0 : StatusCodes.Status403Forbidden;

    static int CheckBody(HttpContext http)
    {
        const int bodyLimit = 12_288;
        return HttpMethods.IsPost(http.Request.Method) ? LocalRequest.LimitJsonBody(http, bodyLimit) : 0;
    }

    RateLimiter? SelectBudget(bool mcp, bool paid) => mcp ? _mcpBudget : paid ? _modelBudget : null;

    static TokenBucketRateLimiter Budget(int burst, int perPeriod) => new(new()
    {
        TokenLimit = burst, TokensPerPeriod = perPeriod, ReplenishmentPeriod = TimeSpan.FromSeconds(10), QueueLimit = 0, AutoReplenishment = true
    });
}
