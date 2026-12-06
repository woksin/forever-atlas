using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Workspaces.Workspace.Erasure;

internal sealed class OwnerCode(TimeProvider clock)
{
    internal const string Path = "/data/erasure/owner-code";
    const string Cookie = "fa-owner-erasure";
    const int AttemptLimit = 5;
    static readonly TimeSpan _lifetime = TimeSpan.FromMinutes(10);
    PendingCode? _pending;
    string? _session;
    Guid _sessionWorkspace;
    DateTimeOffset _sessionExpires;
    readonly object _gate = new();

    internal bool Issue(Guid workspace)
    {
        lock (_gate)
        {
            // There is one host-code file. Its window survives a consumed or exhausted code,
            // so neither reissuing nor switching workspace can replenish the attempt budget.
            if (_pending is { } pending && clock.GetElapsedTime(pending.IssuedAt) < _lifetime)
                return pending.Workspace == workspace && pending.Attempts > 0;
            if (!OperatingSystem.IsLinux()) throw new IOException("Host proof storage is unavailable.");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            File.Delete(Path);
            var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
            using (var stream = new FileStream(Path, new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
            }))
            using (var writer = new StreamWriter(stream)) writer.WriteLine(secret);
            _pending = new(workspace, Encoding.ASCII.GetBytes(secret), clock.GetTimestamp(), AttemptLimit);
            return true;
        }
    }

    internal bool Consume(Guid workspace, string? candidate, HttpContext http)
    {
        lock (_gate)
        {
            if (_pending is not { } pending || pending.Workspace != workspace || pending.Attempts == 0) return false;
            if (clock.GetElapsedTime(pending.IssuedAt) >= _lifetime)
            {
                _pending = null;
                File.Delete(Path);
                return false;
            }
            if (candidate?.Length != 12 || !CryptographicOperations.FixedTimeEquals(pending.Value, Encoding.ASCII.GetBytes(candidate)))
            {
                var attempts = pending.Attempts - 1;
                _pending = attempts == 0
                    ? pending with { Attempts = 0, Value = [], IssuedAt = clock.GetTimestamp() }
                    : pending with { Attempts = attempts };
                if (attempts == 0) File.Delete(Path);
                return false;
            }
            _pending = pending with { Value = [], Attempts = 0 };
            File.Delete(Path);
            _session = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _sessionWorkspace = workspace;
            _sessionExpires = clock.GetUtcNow() + _lifetime;
            http.Response.Cookies.Append(Cookie, _session, new()
            {
                HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = http.Request.IsHttps,
                MaxAge = _lifetime, Path = "/api/workspaces"
            });
            return true;
        }
    }

    internal bool HasStatusGrant(Guid workspace, HttpRequest request)
    {
        lock (_gate)
            return _sessionWorkspace == workspace && _session is not null && clock.GetUtcNow() < _sessionExpires &&
                request.Cookies.TryGetValue(Cookie, out var token) && token.Length == _session.Length &&
                CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(_session), Encoding.ASCII.GetBytes(token));
    }

    sealed record PendingCode(Guid Workspace, byte[] Value, long IssuedAt, int Attempts);
}
