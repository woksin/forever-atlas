using OpenTelemetry;
using ForeverAtlas.Advisor.Providers.Configuration;

namespace ForeverAtlas.Advisor.Chat.GroundedChat;

// Do not inherit the host's service discovery, automatic retry, or HttpClient logging for paid requests.
internal sealed class AdvisorTransport : IDisposable
{
    readonly HttpClient _client;

    public AdvisorTransport() : this(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        ActivityHeadersPropagator = null,
        ConnectCallback = ProviderDestination.Connect,
        ConnectTimeout = TimeSpan.FromSeconds(5),
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        // Disposal must close an oversized response, not drain unbounded provider data.
        MaxResponseDrainSize = 0,
        MaxResponseHeadersLength = 16
    }) { }

    internal AdvisorTransport(HttpMessageHandler handler) => _client = new(handler);

    public async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken token)
    {
        using var suppressed = SuppressInstrumentationScope.Begin();
        return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
    }

    public void Dispose() => _client.Dispose();
}
