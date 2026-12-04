using System.Net;
using System.Threading.RateLimiting;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Providers.Configuration;
using Microsoft.AspNetCore.Http.Features;

namespace ForeverAtlas.Advisor;

internal sealed record LocalBoundary(bool Mcp);
internal sealed class PaidRequest { }

internal sealed class AdvisorBoundary(McpGrant? grant, TimeProvider clock) : IDisposable
{
    readonly TokenBucketRateLimiter _mcpBudget = Budget(20, 3);
    readonly TokenBucketRateLimiter _modelBudget = Budget(6, 1);
    readonly FixedWindowRateLimiter _dailyModelBudget = new(new()
    {
        PermitLimit = 60, Window = TimeSpan.FromDays(1), QueueLimit = 0, AutoReplenishment = true
    });
    readonly ConcurrencyLimiter _localRequests = new(new() { PermitLimit = 1, QueueLimit = 0 });
    readonly ConcurrencyLimiter _mcpRequests = new(new() { PermitLimit = 4, QueueLimit = 0 });

    public async Task Invoke(HttpContext http, RequestDelegate next)
    {
        var endpoint = http.GetEndpoint();
        var boundary = endpoint?.Metadata.GetMetadata<LocalBoundary>();
        if (boundary is null) { await next(http); return; }

        http.Response.Headers.CacheControl = "no-store";
        var refusal = CheckBoundary(http, boundary.Mcp);
        if (refusal != 0) { http.Response.StatusCode = refusal; return; }

        using var concurrency = (boundary.Mcp ? _mcpRequests : _localRequests).AttemptAcquire();
        if (!concurrency.IsAcquired)
        {
            http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return;
        }

        var paid = endpoint!.Metadata.GetMetadata<PaidRequest>() is not null;
        using var budget = SelectBudget(boundary.Mcp, paid)?.AttemptAcquire();
        using var daily = paid && budget?.IsAcquired == true ? _dailyModelBudget.AttemptAcquire() : null;
        if (budget?.IsAcquired == false || daily?.IsAcquired == false)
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
        _dailyModelBudget.Dispose();
        _localRequests.Dispose();
        _mcpRequests.Dispose();
    }

    int CheckBoundary(HttpContext http, bool mcp)
    {
        if (!IsDirectLoopback(http)) return StatusCodes.Status403Forbidden;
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

    static int CheckBrowserOrigin(HttpRequest request)
    {
        if (HttpMethods.IsGet(request.Method) && !request.Headers.ContainsKey("Origin")) return 0;
        return string.Equals(request.Headers.Origin.ToString(), $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase)
            ? 0 : StatusCodes.Status403Forbidden;
    }

    static int CheckBody(HttpContext http)
    {
        if (!HttpMethods.IsPost(http.Request.Method)) return 0;
        if (!http.Request.HasJsonContentType()) return StatusCodes.Status415UnsupportedMediaType;

        const int bodyLimit = 12_288;
        if (http.Request.ContentLength > bodyLimit || http.Features.Get<IHttpMaxRequestBodySizeFeature>() is not { IsReadOnly: false } body)
            return StatusCodes.Status413PayloadTooLarge;
        body.MaxRequestBodySize = bodyLimit;
        return 0;
    }

    static bool IsDirectLoopback(HttpContext http) =>
        Loopback(http.Connection.LocalIpAddress) && Loopback(http.Connection.RemoteIpAddress) &&
        ProviderDestination.IsLoopbackHost(http.Request.Host.Host.ToLowerInvariant()) && !HasForwardingHeaders(http.Request);

    static bool HasForwardingHeaders(HttpRequest request) => request.Headers.ContainsKey("Forwarded") ||
        request.Headers.Keys.Any(header => header.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase));

    static bool Loopback(IPAddress? ip) => ip is not null && IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    RateLimiter? SelectBudget(bool mcp, bool paid) => mcp ? _mcpBudget : paid ? _modelBudget : null;

    static TokenBucketRateLimiter Budget(int burst, int perPeriod) => new(new()
    {
        TokenLimit = burst, TokensPerPeriod = perPeriod, ReplenishmentPeriod = TimeSpan.FromSeconds(10), QueueLimit = 0, AutoReplenishment = true
    });
}
