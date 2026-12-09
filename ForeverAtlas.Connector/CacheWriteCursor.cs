using System.Security.Cryptography;
using System.Text.Json;

namespace ForeverAtlas.Connector;

internal sealed record CacheWriteCursor(string ScopeHash, DateTimeOffset WrittenAt)
{
    internal static async Task Record(ConnectorSettings settings, string cursorPath, string name, CancellationToken cancellationToken)
    {
        try
        {
            var entry = new CacheWriteCursor(ScopeFor(settings), DateTimeOffset.UtcNow);
            await LocalFiles.Replace(PathFor(cursorPath, name), JsonSerializer.Serialize(entry, ConnectorSettings.Json), cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            ConnectorLog.Error($"Cache {name} written, but its local write time could not be saved.");
        }
    }

    internal static async Task<string> LastWrite(ConnectorSettings settings, string cursorPath, string name, CancellationToken cancellationToken)
    {
        try
        {
            var path = PathFor(cursorPath, name);
            LocalFiles.VerifyNoLinks(path);
            if (!File.Exists(path)) return "never";
            var bytes = await LocalFiles.Read(path, 1024, cancellationToken);
            var entry = JsonSerializer.Deserialize<CacheWriteCursor>(bytes, ConnectorSettings.Json);
            if (entry is not { ScopeHash.Length: > 0 }) return "unavailable";
            if (entry.WrittenAt == default) return "unavailable";
            return entry.ScopeHash == ScopeFor(settings) ? entry.WrittenAt.ToString("O") : "never";
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error)) { return "unavailable"; }
    }

    internal static async Task RemoveForWorkspace(ConnectorSettings settings, string cursorPath, string name, CancellationToken token)
    {
        var path = PathFor(cursorPath, name);
        if (!LocalFiles.ExistsForCleanup(path)) return;
        var entry = JsonSerializer.Deserialize<CacheWriteCursor>(await LocalFiles.Read(path, 1024, token), ConnectorSettings.Json);
        if (entry?.ScopeHash is not { Length: 64 } scope || !scope.All(Uri.IsHexDigit))
            throw new InvalidDataException("The cache cursor scope could not be verified.");
        if (string.Equals(scope, ScopeFor(settings), StringComparison.OrdinalIgnoreCase)) LocalFiles.DeleteAndVerify(path);
    }

    // Separate checkpoints avoid overwriting import progress or the times of other cache writers.
    static string PathFor(string cursorPath, string name) => $"{cursorPath}.{name}";

    static string ScopeFor(ConnectorSettings settings) => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
    {
        AppUrl = settings.AppUrl?.OriginalString,
        settings.WorkspaceId,
        settings.AddonDirectory
    }, ConnectorSettings.Json)));
}
