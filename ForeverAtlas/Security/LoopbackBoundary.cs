using System.Globalization;
using ForeverAtlas.Advisor;

namespace ForeverAtlas.Security;

/// <summary>Host, browser origin and CSRF policy for the single-user local web app.</summary>
internal sealed class LoopbackBoundary(RequestDelegate next, IWebHostEnvironment environment, IConfiguration configuration, LocalSession session)
{
    static readonly string[] _hosts = ["localhost", "127.0.0.1", "[::1]"];
    readonly int? _publishedPort = configuration.GetValue<int?>("LocalWeb:PublishedPort");

    public async Task InvokeAsync(HttpContext http)
    {
        var request = http.Request;
        var direct = LocalRequest.HasLoopbackPeers(http);
        var port = direct ? http.Connection.LocalPort : _publishedPort ?? http.Connection.LocalPort;
        if (!AllowsHost(request, port))
        {
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        ScheduleSecurityHeaders(http);
        if (!AllowsTransport(request, direct))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        // This metadata is only attached to /mcp when an expiring token grant exists. AdvisorBoundary
        // must still verify the bearer credential and reject Origin. Host and transport checks apply above.
        if (http.GetEndpoint()?.Metadata.GetMetadata<LocalBoundary>() is { Mcp: true })
        {
            await next(http);
            return;
        }

        await HandleBrowserRequest(http, port);
    }

    async Task HandleBrowserRequest(HttpContext http, int port)
    {
        if (environment.IsDevelopment()) http.Features.Set(new DevelopmentBrowserOrigin());
        var kind = Classify(http);
        if (!AllowsBrowserRequest(http.Request, port, kind))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (kind is BrowserRequest.Bootstrap)
        {
            session.IssueCookie(http, port);
            http.Response.Headers.CacheControl = "no-store";
            http.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        await next(http);
    }

    // The container can receive requests via its explicitly configured loopback port mapping.
    // Existing endpoint-specific direct-loopback guards still apply.
    bool AllowsTransport(HttpRequest request, bool direct) =>
        !LocalRequest.HasForwardingHeaders(request) && (direct || _publishedPort is not null);

    bool AllowsBrowserRequest(HttpRequest request, int port, BrowserRequest kind)
    {
        if (kind is BrowserRequest.Read) return true;
        if (!HasOriginProof(request, kind)) return false;
        if (NeedsCustomHeader(kind) && !LocalSession.HasRequestHeader(request)) return false;
        return kind is BrowserRequest.Bootstrap || session.HasCookie(request, port);
    }

    static bool NeedsCustomHeader(BrowserRequest kind) => kind is BrowserRequest.Bootstrap or BrowserRequest.Mutation;

    static bool HasOriginProof(HttpRequest request, BrowserRequest kind) =>
        LocalRequest.IsSameOrigin(request) || (kind is BrowserRequest.EventStream && IsSameOriginEventSource(request));

    // Native EventSource cannot override the document's no-referrer policy and can omit Origin.
    // Only in that case accept the browser's same-origin fetch metadata alongside the session cookie.
    static bool IsSameOriginEventSource(HttpRequest request) =>
        !request.Headers.ContainsKey("Origin") && !request.Headers.ContainsKey("Referer") &&
        request.Headers["Sec-Fetch-Site"] == "same-origin";

    static BrowserRequest Classify(HttpContext http)
    {
        var request = http.Request;
        if (http.WebSockets.IsWebSocketRequest) return BrowserRequest.WebSocket;
        if (HttpMethods.IsGet(request.Method))
        {
            if (request.Path == "/api/local-session") return BrowserRequest.Bootstrap;
            if (IsEventStream(request)) return BrowserRequest.EventStream;
        }
        return HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) ? BrowserRequest.Read : BrowserRequest.Mutation;
    }

    internal static bool AllowsHost(HttpRequest request, int expectedPort)
    {
        if (expectedPort is < 1 or > 65535) return false;
        var authority = request.Host.Value;
        var suffix = ":" + expectedPort.ToString(CultureInfo.InvariantCulture);
        var defaultPort = request.IsHttps ? 443 : 80;
        return _hosts.Any(host => string.Equals(authority, host + suffix, StringComparison.OrdinalIgnoreCase) ||
            (expectedPort == defaultPort && string.Equals(authority, host, StringComparison.OrdinalIgnoreCase)));
    }

    static bool IsEventStream(HttpRequest request) => request.Path.StartsWithSegments("/.cratis/queries/sse") ||
        request.Headers.Accept.SelectMany(value => (value ?? string.Empty).Split(',')).Any(value =>
            string.Equals(value.Split(';', 2)[0].Trim(), "text/event-stream", StringComparison.OrdinalIgnoreCase));

    static void ScheduleSecurityHeaders(HttpContext http) => http.Response.OnStarting(() =>
    {
        SetSecurityHeaders(http);
        return Task.CompletedTask;
    });

    static void SetSecurityHeaders(HttpContext http)
    {
        var request = http.Request;
        var socketScheme = request.IsHttps ? "wss" : "ws";
        var headers = http.Response.Headers;
        // Emotion and component style attributes require inline styles, not inline scripts.
        headers.ContentSecurityPolicy = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'self'; " +
            $"style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' {socketScheme}://{request.Host}; form-action 'self'";
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
    }

    enum BrowserRequest { Read, Bootstrap, Mutation, WebSocket, EventStream }
}

/// <summary>Marks the single configured Vite browser origin as eligible for this request in Development.</summary>
internal sealed class DevelopmentBrowserOrigin
{
    public const string Value = "http://localhost:9000";
}
