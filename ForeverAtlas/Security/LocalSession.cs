using System.Globalization;
using System.Security.Cryptography;

namespace ForeverAtlas.Security;

/// <summary>A process-local browser credential, not a user identity or a grant to remote clients.</summary>
internal sealed class LocalSession
{
    const string Header = "X-Forever-Atlas-Request";
    readonly byte[] _secret = RandomNumberGenerator.GetBytes(32);

    public static bool HasRequestHeader(HttpRequest request) => request.Headers[Header] == "1";

    public bool HasCookie(HttpRequest request, int port)
    {
        var value = request.Cookies[CookieName(port)];
        if (value is not { Length: 64 } || !value.All(Uri.IsHexDigit)) return false;
        return CryptographicOperations.FixedTimeEquals(_secret, Convert.FromHexString(value));
    }

    public void IssueCookie(HttpContext http, int port) => http.Response.Cookies.Append(CookieName(port), Convert.ToHexString(_secret), new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Secure = http.Request.IsHttps,
        Path = "/"
    });

    static string CookieName(int port) => "ForeverAtlas.LocalSession." + port.ToString(CultureInfo.InvariantCulture);
}
