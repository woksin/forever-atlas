using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace ForeverAtlas.Settings.Blizzard.Profile;

// Process-local, one pending authorization for the local owner. Serialize start, callback, unlink and erasure.
internal sealed class ProfileFlow(TimeProvider clock, ProfileSecrets secrets) : IDisposable
{
    const string CookieName = "ForeverAtlas.BlizzardFlow";
    static readonly TimeSpan _lifetime = TimeSpan.FromMinutes(5);
    PendingLink? _pending;

    internal SemaphoreSlim Gate { get; } = new(1, 1);

    internal string Begin(Guid workspace, HttpContext http, BlizzardConfiguration config)
    {
        var link = new PendingLink(workspace, RandomValue(), RandomValue(), RandomValue(), clock.GetUtcNow() + _lifetime);
        _pending = link;
        http.Response.Cookies.Append(CookieName, link.BrowserNonce, Cookie(http.Request.IsHttps, _lifetime));
        return QueryHelpers.AddQueryString(BlizzardConfiguration.AuthorizationEndpoint.AbsoluteUri, new Dictionary<string, string?>
        {
            ["client_id"] = config.ClientId,
            ["redirect_uri"] = config.Redirect!.AbsoluteUri,
            ["response_type"] = "code",
            ["scope"] = BlizzardConfiguration.ProfileScope,
            ["state"] = link.State,
            ["code_challenge_method"] = "S256",
            ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(link.Verifier)))
        });
    }

    internal PendingLink? Take(HttpContext http)
    {
        if (_pending is not { } pending) return null;
        if (pending.ExpiresAt <= clock.GetUtcNow())
        {
            _pending = null;
            return null;
        }
        if (!Matches(pending.State, SingleQuery(http.Request, "state")) ||
            !Matches(pending.BrowserNonce, http.Request.Cookies[CookieName])) return null;
        _pending = null; // A refusal or failed exchange consumes this state too.
        http.Response.Cookies.Delete(CookieName, Cookie(http.Request.IsHttps, null));
        return pending;
    }

    internal void Unlink(Guid workspace)
    {
        if (_pending?.Workspace == workspace) _pending = null;
        secrets.Remove(workspace);
        if (secrets.Exists(workspace)) throw new IOException();
    }

    internal async Task RemoveWorkspace(Guid workspace, CancellationToken token = default)
    {
        await Gate.WaitAsync(token);
        try
        {
            Unlink(workspace);
        }
        catch (Exception error) when (BlizzardFiles.IsStorageFailure(error))
        {
            // Do not propagate file names or protected material into a failed observer delivery.
            throw new IOException("Could not remove the local Blizzard profile credential.");
        }
        finally { Gate.Release(); }
    }

    public void Dispose() => Gate.Dispose();

    internal static string? SingleQuery(HttpRequest request, string key) =>
        request.Query.TryGetValue(key, out var values) && values.Count == 1 ? values[0] : null;

    static string RandomValue() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    static bool Matches(string expected, string? supplied) => supplied?.Length == expected.Length &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied!));

    static CookieOptions Cookie(bool secure, TimeSpan? maxAge) => new()
    {
        Path = BlizzardConfiguration.CallbackPath, HttpOnly = true, Secure = secure, SameSite = SameSiteMode.Lax, MaxAge = maxAge
    };
}

internal sealed class PendingLink(Guid workspace, string state, string browserNonce, string verifier, DateTimeOffset expiresAt)
{
    internal Guid Workspace { get; } = workspace;
    internal string State { get; } = state;
    internal string BrowserNonce { get; } = browserNonce;
    internal string Verifier { get; } = verifier;
    internal DateTimeOffset ExpiresAt { get; } = expiresAt;
}
