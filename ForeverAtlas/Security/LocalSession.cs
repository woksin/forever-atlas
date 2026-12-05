using System.Globalization;
using System.Security.Cryptography;

namespace ForeverAtlas.Security;

/// <summary>Process-local browser CSRF proof, not a user identity or a device grant.</summary>
internal sealed class LocalSession
{
    const string Header = "X-Forever-Atlas-Request";
    readonly byte[] _localSecret = RandomNumberGenerator.GetBytes(32);
    readonly byte[] _lanSecret = RandomNumberGenerator.GetBytes(32);

    public static bool HasRequestHeader(HttpRequest request) => request.Headers[Header] == "1";

    public bool HasCookie(HttpRequest request, int port, bool lan = false)
    {
        var value = request.Cookies[CookieName(port, lan)];
        if (value is not { Length: 64 } || !value.All(Uri.IsHexDigit)) return false;
        return CryptographicOperations.FixedTimeEquals(lan ? _lanSecret : _localSecret, Convert.FromHexString(value));
    }

    public void IssueCookie(HttpContext http, int port, bool lan = false) => http.Response.Cookies.Append(CookieName(port, lan), Convert.ToHexString(lan ? _lanSecret : _localSecret), new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Secure = http.Request.IsHttps,
        Path = "/"
    });

    static string CookieName(int port, bool lan) =>
        (lan ? "ForeverAtlas.LanSession." : "ForeverAtlas.LocalSession.") + port.ToString(CultureInfo.InvariantCulture);
}
