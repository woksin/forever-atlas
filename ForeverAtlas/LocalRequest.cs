using System.Net;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Security;
using Microsoft.AspNetCore.Http.Features;

namespace ForeverAtlas;

/// <summary>
/// Identifies direct loopback requests without trusting proxy-provided addresses.
/// </summary>
internal static class LocalRequest
{
    // Compose/bridge ingress from the host's loopback is unverified; do not treat a bridge address as loopback.
    public static bool IsDirectLoopback(HttpContext http) => HasLoopbackPeers(http) &&
        ProviderDestination.IsLoopbackHost(http.Request.Host.Host.ToLowerInvariant()) && !HasForwardingHeaders(http.Request);

    internal static bool HasLoopbackPeers(HttpContext http) =>
        Loopback(http.Connection.LocalIpAddress) && Loopback(http.Connection.RemoteIpAddress);

    // An explicit Origin takes precedence, even when malformed or "null". A Referer is a fallback,
    // never a second chance for a mismatched Origin. Normal same-origin reads can omit both.
    public static bool IsSameOrigin(HttpRequest request, bool requireOrigin = true)
    {
        if (!HasBrowserFetchContext(request)) return false;
        if (request.Headers.TryGetValue("Origin", out var origin))
            return origin.Count == 1 && MatchesOrigin(request, origin.ToString());
        if (!request.Headers.TryGetValue("Referer", out var referer)) return !requireOrigin;
        return referer.Count == 1 && MatchesReferer(request, referer.ToString());
    }

    static bool HasBrowserFetchContext(HttpRequest request) =>
        request.Headers["Sec-Fetch-Site"].ToString() is "" or "same-origin" or "none";

    static bool MatchesReferer(HttpRequest request, string referer)
    {
        if (referer.Contains(',') || !Uri.TryCreate(referer, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0) return false;
        return MatchesOrigin(request, uri.GetLeftPart(UriPartial.Authority));
    }

    static bool MatchesOrigin(HttpRequest request, string origin)
    {
        var host = request.Host;
        var port = host.Port;
        var defaultPort = request.IsHttps ? 443 : 80;
        var authority = port == defaultPort ? host.Host : host.Value;
        return string.Equals(origin, $"{request.Scheme}://{authority}", StringComparison.OrdinalIgnoreCase) ||
            (request.HttpContext.Features.Get<DevelopmentBrowserOrigin>() is not null &&
                string.Equals(origin, DevelopmentBrowserOrigin.Value, StringComparison.OrdinalIgnoreCase));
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

    internal static bool HasForwardingHeaders(HttpRequest request) => request.Headers.ContainsKey("Forwarded") ||
        request.Headers.Keys.Any(header => header.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase));

    static bool Loopback(IPAddress? ip) => ip is not null && IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);
}
