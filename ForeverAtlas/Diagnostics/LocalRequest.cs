using System.Net;

namespace ForeverAtlas.Diagnostics;

/// <summary>
/// Diagnostics are served to the local machine only.
/// </summary>
internal static class LocalRequest
{
    public static bool IsLoopback(HttpContext http) =>
        (http.Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || http.Request.Host.Host is "127.0.0.1" or "[::1]" or "::1") &&
        http.Connection.RemoteIpAddress is { } client &&
        (IPAddress.IsLoopback(client) || (client.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(client.MapToIPv4())));
}
