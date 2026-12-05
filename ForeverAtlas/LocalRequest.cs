using System.Net;
using ForeverAtlas.Advisor.Providers.Configuration;
using Microsoft.AspNetCore.Http.Features;

namespace ForeverAtlas;

/// <summary>
/// Identifies direct loopback requests without trusting proxy-provided addresses.
/// </summary>
internal static class LocalRequest
{
    // Compose/bridge ingress from the host's loopback is unverified; do not treat a bridge address as loopback.
    public static bool IsDirectLoopback(HttpContext http) =>
        Loopback(http.Connection.LocalIpAddress) && Loopback(http.Connection.RemoteIpAddress) &&
        ProviderDestination.IsLoopbackHost(http.Request.Host.Host.ToLowerInvariant()) && !HasForwardingHeaders(http.Request);

    // Browser mutations require Origin; same-origin reads may legitimately omit it.
    public static bool IsSameOrigin(HttpRequest request, bool requireOrigin = true)
    {
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site.Length > 0 && site is not ("same-origin" or "none")) return false;
        if (!requireOrigin && !request.Headers.ContainsKey("Origin")) return true;
        return string.Equals(request.Headers.Origin.ToString(), $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Requires a JSON body no larger than <paramref name="limit"/> and makes the server stop reading past it.
    /// Call before the body is read. Returns 0 when accepted, otherwise the status to refuse with.
    /// </summary>
    public static int LimitJsonBody(HttpContext http, long limit)
    {
        if (!http.Request.HasJsonContentType()) return StatusCodes.Status415UnsupportedMediaType;
        if (http.Request.ContentLength > limit || http.Features.Get<IHttpMaxRequestBodySizeFeature>() is not { IsReadOnly: false } body)
            return StatusCodes.Status413PayloadTooLarge;
        body.MaxRequestBodySize = limit;
        return 0;
    }

    static bool HasForwardingHeaders(HttpRequest request) => request.Headers.ContainsKey("Forwarded") ||
        request.Headers.Keys.Any(header => header.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase));

    static bool Loopback(IPAddress? ip) => ip is not null && IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);
}
