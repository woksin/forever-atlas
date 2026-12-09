using System.Net;
using System.Net.Sockets;

namespace ForeverAtlas.Advisor.Providers.Configuration;

internal sealed record ProviderDestination(ProviderHost Host, int Port, bool Local)
{
    public string Authority => new UriBuilder(Local ? "http" : "https", Host.Value, Port).Uri.Authority;

    public Uri Address(AiProviderKind kind) => new UriBuilder(Local ? "http" : "https", Host.Value, Port, kind switch
    {
        AiProviderKind.Ollama => "/api/chat",
        AiProviderKind.Anthropic => "/v1/messages",
        _ => "/v1/chat/completions"
    }).Uri;

    public static ProviderDestination? Parse(AiProviderKind kind, string? origin)
    {
        if (kind == AiProviderKind.Anthropic && string.IsNullOrWhiteSpace(origin)) origin = "https://api.anthropic.com";
        if (kind == AiProviderKind.OpenAiCompatible && string.IsNullOrWhiteSpace(origin)) origin = "https://api.openai.com";
        if (kind == AiProviderKind.Ollama && string.IsNullOrWhiteSpace(origin)) origin = "http://127.0.0.1:11434";
        if (kind == AiProviderKind.LocalOpenAiCompatible && string.IsNullOrWhiteSpace(origin)) origin = "http://127.0.0.1:1234";
        if (!Enum.IsDefined(kind) || origin is null || origin.Length > 250 || origin.Any(c =>
                !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-' or '/' or ':' or '[' or ']')) ||
            !Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.AbsolutePath != "/" || uri.Port <= 0)
        {
            return null;
        }

        var host = uri.IdnHost;
        if (IsLocal(kind))
        {
            return uri.Scheme == "http" && IsLoopbackHost(host) ? new(new(host), uri.Port, true) : null;
        }

        if (uri.Scheme != "https" || uri.Port != 443 || Uri.CheckHostName(host) != UriHostNameType.Dns ||
            !host.Contains('.') || host.EndsWith('.') || host.EndsWith(".localhost", StringComparison.Ordinal) || host.EndsWith(".local", StringComparison.Ordinal)) return null;
        if (kind == AiProviderKind.Anthropic && host != "api.anthropic.com") return null;
        return new(new(host), uri.Port, false);
    }

    public static bool IsLocal(AiProviderKind kind) => kind is AiProviderKind.Ollama or AiProviderKind.LocalOpenAiCompatible;

    // Ollama's explicit cloud tags delegate inference to a remote provider.
    public static bool IsLocalModel(string model) => !model.EndsWith(":cloud", StringComparison.OrdinalIgnoreCase) &&
        !model.EndsWith("-cloud", StringComparison.OrdinalIgnoreCase);

    public static bool IsLoopbackHost(string host) => host is "localhost" or "127.0.0.1" or "::1" or "[::1]";

    // Pin the approved address at connect time, preserving the request hostname for TLS/SNI.
    public static async ValueTask<Stream> Connect(SocketsHttpConnectionContext connection, CancellationToken cancellationToken)
    {
        var endpoint = connection.DnsEndPoint;
        var loopback = IsLoopbackHost(endpoint.Host);
        if (loopback != (connection.InitialRequestMessage.RequestUri?.Scheme == "http")) throw new HttpRequestException();
        IPAddress[] addresses = loopback
            ? [endpoint.Host is "::1" or "[::1]" ? IPAddress.IPv6Loopback : IPAddress.Loopback]
            : await Dns.GetHostAddressesAsync(endpoint.Host, cancellationToken);
        if (addresses.Length == 0 || (!loopback && addresses.Any(ip => !IsPublic(ip)))) throw new HttpRequestException();

        foreach (var ip in addresses)
        {
            var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(ip, endpoint.Port, cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException) { socket.Dispose(); }
            catch { socket.Dispose(); throw; }
        }

        throw new HttpRequestException();
    }

    static bool IsPublic(IPAddress ip)
    {
        var octets = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            // Global unicast only; exclude transition, IETF special-purpose and documentation space.
            return (octets[0] & 0xe0) == 0x20 && !(octets[0] == 0x20 && octets[1] == 0x02) &&
                !(octets[0] == 0x20 && octets[1] == 0x01 && (octets[2] < 2 || (octets[2] == 0x0d && octets[3] == 0xb8))) &&
                !(octets[0] == 0x3f && octets[1] == 0xff);
        }

        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var (a, b, c) = (octets[0], octets[1], octets[2]);
        return a is > 0 and < 224 and not (10 or 127) && ((a, b, c) switch
        {
            (100, >= 64 and <= 127, _) or (169, 254, _) or (172, >= 16 and <= 31, _) or (192, 168, _) or
            (192, 0, 0 or 2) or (192, 88, 99) or (198, 18 or 19, _) or (198, 51, 100) or (203, 0, 113) => false,
            _ => true
        });
    }
}
