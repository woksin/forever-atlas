using System.Globalization;
using ForeverAtlas.Advisor;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security.Pairing;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using Microsoft.AspNetCore.Connections.Features;

namespace ForeverAtlas.Security;

/// <summary>Host, browser origin and CSRF policy for the single-user local web app.</summary>
internal sealed class LoopbackBoundary(RequestDelegate next, IWebHostEnvironment environment, IConfiguration configuration, LocalSession session, DevicePairing pairing, TimeProvider clock)
{
    static readonly string[] _hosts = ["localhost", "127.0.0.1", "[::1]"];
    static readonly TimeSpan _maxExpiryTimerInterval = TimeSpan.FromDays(30);
    readonly int? _publishedPort = configuration.GetValue<int?>("LocalWeb:PublishedPort");

    public Task InvokeAsync(HttpContext http)
    {
        // Classify by the physical listener, never by a caller-selected Host or forwarding header.
        var lan = pairing.Access;
        var onLanListener = lan is not null && http.Connection.LocalPort == lan.Port;
        if (!AllowsExportAudience(http, onLanListener))
        {
            ScheduleSecurityHeaders(http);
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return onLanListener ? HandleLanRequest(http, lan!) : HandleLoopbackRequest(http);
    }

    static bool AllowsExportAudience(HttpContext http, bool onLanListener)
    {
        // A permissive action annotation cannot override a private controller or route group.
        var audiences = http.GetEndpoint()?.Metadata.GetOrderedMetadata<ExportAudienceAttribute>();
        if (audiences is null || audiences.All(marker => marker.Audience == ExportAudience.Shareable)) return true;
        http.Response.Headers.CacheControl = "no-store";
        // Enabled MCP serves non-browser clients that send neither Origin nor Referer; AdvisorBoundary
        // rejects any Origin and requires the expiring bearer grant, which is its CSRF defence.
        var mcp = http.GetEndpoint()?.Metadata.GetMetadata<LocalBoundary>() is { Mcp: true };
        return audiences.All(marker => marker.Audience is ExportAudience.Private or ExportAudience.Shareable) &&
            !onLanListener && LocalRequest.IsDirectLoopback(http) && (mcp || HasPrivateExportOrigin(http.Request));
    }

    internal static bool HasPrivateExportOrigin(HttpRequest request) => LocalRequest.IsSameOrigin(request) ||
        ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) && IsSameOriginReadWithoutReferrer(request));

    async Task HandleLoopbackRequest(HttpContext http)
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

        // Only enabled MCP has this metadata. Host, transport and export checks apply above;
        // AdvisorBoundary still rejects Origin and requires the expiring bearer grant.
        if (http.GetEndpoint()?.Metadata.GetMetadata<LocalBoundary>() is { Mcp: true })
        {
            await next(http);
            return;
        }

        if (http.GetEndpoint()?.Metadata.GetMetadata<ConnectorErasure>() is not null)
        {
            http.Response.Headers.CacheControl = "no-store";
            if (ConnectorErasure.Allows(http)) await next(http);
            else http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var pairingRefusal = LoopbackPairingRefusal(http);
        if (pairingRefusal != 0)
        {
            http.Response.StatusCode = pairingRefusal;
            return;
        }

        if (environment.IsDevelopment()) http.Features.Set(new DevelopmentBrowserOrigin());
        await HandleBrowserRequest(http, port, Classify(http), lan: false);
    }

    static int LoopbackPairingRefusal(HttpContext http)
    {
        if (IsPairingExchange(http)) return StatusCodes.Status404NotFound;
        if (!IsPairingManagement(http)) return 0;
        http.Response.Headers.CacheControl = "no-store";
        return LocalRequest.IsDirectLoopback(http) ? 0 : StatusCodes.Status403Forbidden;
    }

    async Task HandleLanRequest(HttpContext http, LanAccess lan)
    {
        var request = http.Request;
        var refusal = LanAuthorityRefusal(http, lan);
        if (refusal != 0)
        {
            http.Response.StatusCode = refusal;
            return;
        }

        ScheduleSecurityHeaders(http);
        // Never cache LAN responses; a reload must consult the current device registry.
        http.Response.OnStarting(() =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });
        if (!pairing.Enabled || !AllowsLanTransport(http))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var kind = Classify(http);
        if (IsPairingExchange(http))
        {
            await HandlePairingExchange(http, kind);
            return;
        }

        if (pairing.Authenticate(PairingProtocol.ReadCookie(request, lan.Port)) is { } device)
        {
            await HandlePairedDevice(http, lan.Port, kind, device);
            return;
        }

        if (kind is BrowserRequest.Read && IsPairingShell(http)) await next(http);
        else http.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }

    static int LanAuthorityRefusal(HttpContext http, LanAccess lan)
    {
        if (http.Features.Get<ITlsHandshakeFeature>() is null && !lan.AllowInsecureLan) return StatusCodes.Status403Forbidden;
        var request = http.Request;
        return request.Scheme == lan.Scheme && MatchesAuthority(request, lan.Port, lan.Host)
            ? 0
            : StatusCodes.Status400BadRequest;
    }

    static bool AllowsLanTransport(HttpContext http) => !LocalRequest.HasForwardingHeaders(http.Request) &&
        !IsPairingManagement(http) && http.GetEndpoint()?.Metadata.GetMetadata<LocalBoundary>() is null &&
        http.GetEndpoint()?.Metadata.GetMetadata<OwnerOnly>() is null && http.GetEndpoint()?.Metadata.GetMetadata<ConnectorErasure>() is null;

    static bool IsPairingManagement(HttpContext http) => http.Request.Path.StartsWithSegments(PairingProtocol.ManagementPath);

    static bool IsPairingExchange(HttpContext http) => http.GetEndpoint()?.Metadata.GetMetadata<PairingExchange>() is not null;

    async Task HandlePairingExchange(HttpContext http, BrowserRequest kind)
    {
        var request = http.Request;
        if (kind is BrowserRequest.Mutation && HasOriginProof(request, kind) && LocalSession.HasRequestHeader(request)) await next(http);
        else http.Response.StatusCode = StatusCodes.Status403Forbidden;
    }

    async Task HandlePairedDevice(HttpContext http, int port, BrowserRequest kind, PairedDeviceGrant device)
    {
        using var revoked = device.Revoked.Register(http.Abort);
        if (device.Revoked.IsCancellationRequested) return;

        var now = clock.GetUtcNow();
        var remaining = device.ExpiresAt - (now > device.AuthenticatedAt ? now : device.AuthenticatedAt);
        if (remaining <= TimeSpan.Zero)
        {
            ExpireConnection(http, device.ExpiresAt);
            return;
        }

        using var requestEnded = new CancellationTokenSource();
        var expiry = AbortAtExpiry(http, device.ExpiresAt, remaining, requestEnded.Token);
        try { await HandleBrowserRequest(http, port, kind, lan: true); }
        finally
        {
            requestEnded.Cancel();
            await expiry;
        }
    }

    async Task AbortAtExpiry(HttpContext http, DateTimeOffset deadline, TimeSpan lifetime, CancellationToken requestEnded)
    {
        var start = clock.GetTimestamp();
        var remaining = lifetime;
        try
        {
            // Task.Delay owns the TimeProvider timer; bound each wait to its supported range.
            while (remaining > _maxExpiryTimerInterval)
            {
                await Task.Delay(_maxExpiryTimerInterval, clock, requestEnded);
                remaining = lifetime - clock.GetElapsedTime(start);
            }
            if (remaining > TimeSpan.Zero)
                await Task.Delay(TimeSpan.FromMilliseconds(Math.Ceiling(remaining.TotalMilliseconds)), clock, requestEnded);
            if (!requestEnded.IsCancellationRequested) ExpireConnection(http, deadline);
        }
        catch (OperationCanceledException) when (requestEnded.IsCancellationRequested) { }
    }

    void ExpireConnection(HttpContext http, DateTimeOffset deadline)
    {
        try { pairing.ObserveConnectionExpiry(deadline); }
        finally { http.Abort(); }
    }

    static bool IsPairingShell(HttpContext http)
    {
        var path = http.Request.Path;
        var endpoint = http.GetEndpoint();
        return endpoint is null
            ? path == "/index.html" || path == "/favicon.svg" || path.StartsWithSegments("/assets")
            : endpoint.Metadata.GetMetadata<PairingShell>() is not null && !IsReservedPath(path);
    }

    static bool IsReservedPath(PathString path) => path.StartsWithSegments("/api") || path.StartsWithSegments("/.cratis") ||
        path.StartsWithSegments("/swagger");

    async Task HandleBrowserRequest(HttpContext http, int port, BrowserRequest kind, bool lan)
    {
        if (!AllowsBrowserRequest(http.Request, port, kind, lan))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (kind is BrowserRequest.Bootstrap)
        {
            session.IssueCookie(http, port, lan);
            if (!lan && LocalRequest.IsDirectLoopback(http)) http.Response.Headers["X-Forever-Atlas-Loopback"] = "1";
            if (!lan && !LocalRequest.IsDirectLoopback(http) && _publishedPort is not null)
                http.Response.Headers["X-Forever-Atlas-Owner-Mode"] = "host-code";
            http.Response.Headers.CacheControl = "no-store";
            http.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        if (!TryMarkBrowserAccess(http, port, lan))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (kind is BrowserRequest.Mutation) http.Features.Set(new AuthorizedBrowserMutation());
        await next(http);
    }

    bool TryMarkBrowserAccess(HttpContext http, int port, bool lan)
    {
        var owner = !lan && session.HasCookie(http.Request, port) && LocalRequest.IsSameOrigin(http.Request, requireOrigin: false) &&
            LocalSession.HasRequestHeader(http.Request);
        if (http.GetEndpoint()?.Metadata.GetMetadata<OwnerOnly>() is not null)
        {
            http.Response.Headers.CacheControl = "no-store";
            if (!owner) return false;
        }
        if (owner) http.Features.Set(new OwnerBrowserRequest());
        if (!lan) http.Features.Set(new LoopbackListenerRequest());
        return true;
    }

    // The container can receive requests via its explicitly configured loopback port mapping.
    // Existing endpoint-specific direct-loopback guards still apply.
    bool AllowsTransport(HttpRequest request, bool direct) =>
        !LocalRequest.HasForwardingHeaders(request) && (direct || _publishedPort is not null);

    bool AllowsBrowserRequest(HttpRequest request, int port, BrowserRequest kind, bool lan)
    {
        if (kind is BrowserRequest.Read) return true;
        if (!HasOriginProof(request, kind)) return false;
        if (NeedsCustomHeader(kind) && !LocalSession.HasRequestHeader(request)) return false;
        return kind is BrowserRequest.Bootstrap || session.HasCookie(request, port, lan);
    }

    static bool NeedsCustomHeader(BrowserRequest kind) => kind is BrowserRequest.Bootstrap or BrowserRequest.Mutation;

    static bool HasOriginProof(HttpRequest request, BrowserRequest kind) =>
        LocalRequest.IsSameOrigin(request) || (kind is BrowserRequest.EventStream && IsSameOriginReadWithoutReferrer(request));

    // Browser reads can omit both headers under the document's no-referrer policy; accept exact
    // same-origin fetch metadata only when neither header is present, never after a mismatch.
    static bool IsSameOriginReadWithoutReferrer(HttpRequest request) =>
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

    internal static bool AllowsHost(HttpRequest request, int expectedPort) => _hosts.Any(host => MatchesAuthority(request, expectedPort, host));

    static bool MatchesAuthority(HttpRequest request, int expectedPort, string host)
    {
        if (expectedPort is < 1 or > 65535) return false;
        var authority = request.Host.Value;
        var suffix = ":" + expectedPort.ToString(CultureInfo.InvariantCulture);
        var defaultPort = request.IsHttps ? 443 : 80;
        return string.Equals(authority, host + suffix, StringComparison.OrdinalIgnoreCase) ||
            (expectedPort == defaultPort && string.Equals(authority, host, StringComparison.OrdinalIgnoreCase));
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

/// <summary>Marks a mutation admitted by the local or paired browser session and CSRF checks.</summary>
internal sealed class AuthorizedBrowserMutation { }

/// <summary>Marks a browser request with owner session and origin proof.</summary>
internal sealed class OwnerBrowserRequest { }

/// <summary>Marks a browser request admitted on the non-LAN listener.</summary>
internal sealed class LoopbackListenerRequest { }
