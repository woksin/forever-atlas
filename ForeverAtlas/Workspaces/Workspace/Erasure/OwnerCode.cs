using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Workspaces.Workspace.Erasure;

internal sealed class OwnerCode(TimeProvider clock)
{
    internal const string Path = "/data/erasure/owner-code";
    const string Cookie = "fa-owner-erasure";
    static readonly TimeSpan _lifetime = TimeSpan.FromMinutes(10);
    byte[]? _code;
    DateTimeOffset _expires;
    string? _session;
    DateTimeOffset _sessionExpires;
    readonly object _gate = new();

    internal void Issue()
    {
        lock (_gate)
        {
            if (_code is not null && clock.GetUtcNow() < _expires) return;
            if (!OperatingSystem.IsLinux()) throw new IOException("Host proof storage is unavailable.");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            File.Delete(Path);
            var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
            using var stream = new FileStream(Path, new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
            });
            using var writer = new StreamWriter(stream);
            writer.WriteLine(secret);
            _code = Encoding.ASCII.GetBytes(secret);
            _expires = clock.GetUtcNow() + _lifetime;
        }
    }

    internal bool Consume(string? candidate, HttpContext http)
    {
        lock (_gate)
        {
            if (_code is null || clock.GetUtcNow() >= _expires)
            {
                _code = null;
                File.Delete(Path);
                return false;
            }
            if (candidate?.Length != 12 || !CryptographicOperations.FixedTimeEquals(_code, Encoding.ASCII.GetBytes(candidate))) return false;
            File.Delete(Path);
            _code = null;
            _session = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _sessionExpires = clock.GetUtcNow() + _lifetime;
            http.Response.Cookies.Append(Cookie, _session, new()
            {
                HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = http.Request.IsHttps,
                MaxAge = _lifetime, Path = "/api/workspaces"
            });
            return true;
        }
    }

    internal bool HasStatusGrant(HttpRequest request)
    {
        lock (_gate)
            return _session is not null && clock.GetUtcNow() < _sessionExpires &&
                request.Cookies.TryGetValue(Cookie, out var token) && token.Length == _session.Length &&
                CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(_session), Encoding.ASCII.GetBytes(token));
    }
}
