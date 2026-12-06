using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace ForeverAtlas.Settings.Blizzard;

/// <summary>Fixed-destination, bounded transport. Never return a provider body or error to a caller.</summary>
public sealed class BlizzardClient(BlizzardConfiguration configuration, TimeProvider clock) : IDisposable
{
    const int TokenLimit = 16 * 1024;
    const int ProfileLimit = 512 * 1024;
    static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(4);
    readonly HttpClient _http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false, UseCookies = false, UseProxy = false, ActivityHeadersPropagator = null,
        MaxResponseHeadersLength = 16, MaxResponseDrainSize = 0, ConnectTimeout = TimeSpan.FromSeconds(3),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    });

    internal Task<ProviderReply<BlizzardAccess>> ClientCredentials(CancellationToken token) =>
        Exchange(new() { ["grant_type"] = "client_credentials" }, profile: false, token);

    internal Task<ProviderReply<BlizzardAccess>> ExchangeCode(string code, string verifier, CancellationToken token) =>
        Exchange(new()
        {
            ["grant_type"] = "authorization_code", ["code"] = code, ["code_verifier"] = verifier,
            ["redirect_uri"] = configuration.Redirect!.AbsoluteUri
        }, profile: true, token);

    internal Task<ProviderReply<object>> CheckCatalog(string path, string space, BlizzardAccess access, CancellationToken token) =>
        Send(ApiRequest(path, space, access), 0, _ => (object)true, token);

    internal Task<ProviderReply<ProfileCharacter[]>> FetchProfile(BlizzardAccess access, CancellationToken token) =>
        Send(ApiRequest("/profile/user/wow", configuration.ProfileNamespace, access), ProfileLimit,
            root => Profile.ProfileSuggestions.Read(root, configuration), token);

    public void Dispose() => _http.Dispose();

    Task<ProviderReply<BlizzardAccess>> Exchange(Dictionary<string, string> fields, bool profile, CancellationToken token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, BlizzardConfiguration.TokenEndpoint) { Content = new FormUrlEncodedContent(fields) };
        var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{configuration.ClientId}:{configuration.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        return Send(request, TokenLimit, root => ParseAccess(root, profile), token);
    }

    HttpRequestMessage ApiRequest(string path, string space, BlizzardAccess access)
    {
        var url = QueryHelpers.AddQueryString($"https://{configuration.ApiHost}{path}", "namespace", space);
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access.Token);
        return request;
    }

    async Task<ProviderReply<T>> Send<T>(HttpRequestMessage request, int limit, Func<JsonElement, T?> parse, CancellationToken token) where T : class
    {
        using var message = request;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(_requestTimeout);
        int? status = null;
        try
        {
            using var response = await _http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, budget.Token);
            status = (int)response.StatusCode / 100;
            if (!response.IsSuccessStatusCode) return new(status);
            if (limit == 0) return new(status, parse(default)); // Catalog checks inspect headers only; never drain a body.
            if (response.Content.Headers.ContentLength > limit) return new(status);
            await using var body = await response.Content.ReadAsStreamAsync(budget.Token);
            var bytes = new byte[limit + 1];
            var length = await body.ReadAtLeastAsync(bytes, bytes.Length, throwIfEndOfStream: false, budget.Token);
            if (length > limit) return new(status);
            using var json = JsonDocument.Parse(bytes.AsMemory(0, length), new JsonDocumentOptions { MaxDepth = 24 });
            return new(status, parse(json.RootElement));
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException ||
            (error is OperationCanceledException && !token.IsCancellationRequested))
        {
            return new(status);
        }
    }

    BlizzardAccess? ParseAccess(JsonElement root, bool profile)
    {
        var access = Text(root, "access_token");
        if (!BlizzardAccess.ValidToken(access) || !string.Equals(Text(root, "token_type"), "Bearer", StringComparison.OrdinalIgnoreCase) ||
            Number(root, "expires_in") is not (>= 1 and <= 7_776_000) ||
            (profile && Property(root, "scope").ValueKind != JsonValueKind.Undefined && Text(root, "scope") != BlizzardConfiguration.ProfileScope))
            return null;
        return new(access!, clock.GetUtcNow().AddSeconds(Number(root, "expires_in")));
    }

    internal static JsonElement Property(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) ? property : default;

    internal static string? Text(JsonElement value, string name) => Property(value, name) is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;

    internal static int Number(JsonElement value, string name) =>
        Property(value, name) is { ValueKind: JsonValueKind.Number } number && number.TryGetInt32(out var result) ? result : 0;
}

internal sealed record ProviderReply<T>(int? StatusClass, T? Value = null) where T : class;

// Not a positional record: a generated ToString must not include the credential.
internal sealed class BlizzardAccess(string token, DateTimeOffset expiresAt)
{
    public string Token { get; } = token;
    public DateTimeOffset ExpiresAt { get; } = expiresAt;

    internal static bool ValidToken(string? value) => value is { Length: > 0 and <= 4096 } && value.All(c =>
        char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or '~' or '+' or '/' or '=');
}

internal sealed record ProfileCharacter(string Name, int Level);
