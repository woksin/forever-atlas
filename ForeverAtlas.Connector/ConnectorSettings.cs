using System.Text.Json;

namespace ForeverAtlas.Connector;

internal sealed record ConnectorSettings
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 16 };

    public Uri? AppUrl { get; init; }
    public Guid WorkspaceId { get; init; }
    public string[] WowRoots { get; init; } = [];
    public SavedFile[] Sources { get; init; } = [];
    public string? AddonDirectory { get; init; }
    public string? RecommendationsInputRoot { get; init; }
    public RecommendationScope? RecommendationsScope { get; init; }

    internal static async Task<ConnectorSettings> Load(string path, CancellationToken cancellationToken)
    {
        var settings = JsonSerializer.Deserialize<ConnectorSettings>(await LocalFiles.Read(path, 64 * 1024, cancellationToken), Json)
            ?? throw new InvalidDataException("The connector configuration must be a JSON object.");
        if (settings.WowRoots is null || settings.WowRoots.Length > 16 || settings.Sources is null || settings.Sources.Length > 16 ||
            settings.WowRoots.Any(string.IsNullOrWhiteSpace) || settings.Sources.Any(source => source is null) ||
            settings.WowRoots.Any(root => !Path.IsPathFullyQualified(root)))
            throw new InvalidDataException("Configure at most 16 explicit sources and absolute WoW roots.");
        return settings;
    }

    internal Uri LocalEndpoint() => AppUrl is { IsAbsoluteUri: true, Scheme: "http" or "https", AbsolutePath: "/", Query.Length: 0, Fragment.Length: 0, UserInfo.Length: 0 } &&
        AppUrl.Host is "127.0.0.1" or "[::1]" && WorkspaceId != Guid.Empty
        ? AppUrl : throw new InvalidDataException("Pair with a loopback IP at the root of the local app and specify a workspace id.");

    internal string SourcePath(SavedFile source)
    {
        if (string.IsNullOrWhiteSpace(source.Path) || source.Root < 0 || source.Root >= WowRoots.Length)
            throw new InvalidDataException("Select a relative SavedVariables path under a configured WoW root.");
        var parts = source.Path.Split('/', '\\');
        if (parts.Length < 5 || !parts[^5].Equals("WTF", StringComparison.OrdinalIgnoreCase) ||
            !parts[^4].Equals("Account", StringComparison.OrdinalIgnoreCase) ||
            !parts[^2].Equals("SavedVariables", StringComparison.OrdinalIgnoreCase) ||
            parts[^1] is not ("ForeverAtlas.lua" or "AltsForever.lua") ||
            (parts[^1] == "AltsForever.lua" && source.AccountToken.GetValueOrDefault() == Guid.Empty))
            throw new InvalidDataException("Select a supported per-account SavedVariables file and an account token for Alts Forever.");
        return LocalFiles.Confined(WowRoots[source.Root], string.Join(Path.DirectorySeparatorChar, parts));
    }
}

internal sealed record SavedFile(int Root, string Path, Guid? AccountToken);
