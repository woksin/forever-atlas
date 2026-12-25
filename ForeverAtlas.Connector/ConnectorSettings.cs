using System.Text.Json;

namespace ForeverAtlas.Connector;

internal sealed record ConnectorSettings
{
    const int MaxPlayCharacterLength = 120;
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 16 };

    public Uri? AppUrl { get; init; }
    public Guid WorkspaceId { get; init; }
    public string? ErasureCleanupCredential { get; init; }
    public string[] WowRoots { get; init; } = [];
    public SavedFile[] Sources { get; init; } = [];
    public AuctionatorSource[] AuctionatorSources { get; init; } = [];
    public BossStatsSource[] BossStatsSources { get; init; } = [];
    public DetailsSource[] DetailsSources { get; init; } = [];
    public ApprovedFolder? AddonsInstall { get; init; }
    public AddonLoadoutSource[] AddonLoadoutSources { get; init; } = [];
    public CharacterSettingSource[] CharacterSettingSources { get; init; } = [];
    public MacroAccountSource[] MacroAccountSources { get; init; } = [];
    public CharacterSettingSource[] MacroCharacterSources { get; init; } = [];
    public string? AddonDirectory { get; init; }
    public string? RecommendationsInputRoot { get; init; }
    public RecommendationScope? RecommendationsScope { get; init; }
    public string? AgendaInputRoot { get; init; }
    public RecommendationScope? AgendaScope { get; init; }
    public string? ShoppingInputRoot { get; init; }
    public RecommendationScope? ShoppingScope { get; init; }
    public string? RaidPrepInputRoot { get; init; }
    public RecommendationScope? RaidPrepScope { get; init; }
    public string? SellInputRoot { get; init; }
    public RecommendationScope? SellScope { get; init; }
    public string? SellHintsInputRoot { get; init; }
    public RecommendationScope? SellHintsScope { get; init; }
    public string? CraftQueueInputRoot { get; init; }
    public RecommendationScope? CraftQueueScope { get; init; }
    public string? OpportunityChecklistInputRoot { get; init; }
    public RecommendationScope? OpportunityChecklistScope { get; init; }
    public string? AlsoOnInputRoot { get; init; }
    public RecommendationScope? AlsoOnScope { get; init; }
    public string? TooltipPricesInputRoot { get; init; }
    public RecommendationScope? TooltipPricesScope { get; init; }
    public string? FarmPaceInputRoot { get; init; }
    public RecommendationScope? FarmPaceScope { get; init; }
    public string? LevelSplitsInputRoot { get; init; }
    public RecommendationScope? LevelSplitsScope { get; init; }
    public string? SessionPlanInputRoot { get; init; }
    public RecommendationScope? SessionPlanScope { get; init; }
    public string? RouteInputRoot { get; init; }
    public string? TargetsInputRoot { get; init; }
    public RecommendationScope? TargetsScope { get; init; }
    public string? GoalsInputRoot { get; init; }
    public RecommendationScope? GoalsScope { get; init; }
    public string? MailInputRoot { get; init; }
    public RecommendationScope? MailScope { get; init; }
    public Dictionary<string, string?> CacheRefreshInputs { get; init; } = [];
    public int CacheRefreshMinutes { get; init; } = 10;
    public string? PlayCharacter { get; init; }
    public WtfBackupSettings? WtfBackup { get; init; }

    internal static async Task<ConnectorSettings> Load(string path, CancellationToken cancellationToken)
    {
        await using var file = LocalFiles.OpenRead(path);
        var settings = JsonSerializer.Deserialize<ConnectorSettings>(await LocalFiles.Read(file, 64 * 1024, cancellationToken), Json)
            ?? throw new InvalidDataException("The connector configuration must be a JSON object.");
        if (settings.ErasureCleanupCredential is { Length: > 0 } && !OperatingSystem.IsWindows() &&
            (File.GetUnixFileMode(file.SafeFileHandle) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite)) != 0)
            throw new ReadableCleanupCredentialConfig();
        if (settings.WowRoots is null || settings.WowRoots.Length > 16 || settings.Sources is null || settings.Sources.Length > 16 ||
            settings.WowRoots.Any(string.IsNullOrWhiteSpace) || settings.Sources.Any(source => source is null) ||
            settings.WowRoots.Any(root => !Path.IsPathFullyQualified(root)))
            throw new InvalidDataException("Configure at most 16 explicit sources and absolute WoW roots.");
        if (!ValidAuctionatorSources(settings.AuctionatorSources, settings.WowRoots.Length))
            throw new InvalidDataException("Configure at most 16 uniquely named Auctionator sources with explicit market mappings.");
        settings.ValidateBossStatsSources();
        settings.ValidateDetailsSources();
        settings.ValidateCacheRefresh();
        return settings;
    }

    void ValidateBossStatsSources()
    {
        if (BossStatsSources is not { Length: <= 16 } || BossStatsSources.Any(source => source is null))
            throw new InvalidDataException("Configure at most 16 boss-mod sources.");

        var paths = new HashSet<string>(LocalFiles.PathComparer);
        var targets = new HashSet<(Guid, string)>();
        foreach (var source in BossStatsSources)
        {
            var (path, addon) = source.Resolve(WowRoots);
            if (!paths.Add(path) || !targets.Add((source.CharacterId, addon)))
                throw new InvalidDataException("Use one unique boss-mod file per character and addon.");
        }
    }

    void ValidateDetailsSources()
    {
        if (DetailsSources is not { Length: <= DetailsSource.MaxSources } || DetailsSources.Any(source => source is null))
            throw new InvalidDataException($"Configure at most {DetailsSource.MaxSources} Details! sources.");

        var paths = new HashSet<string>(LocalFiles.PathComparer);
        var targets = new HashSet<Guid>();
        foreach (var source in DetailsSources)
        {
            var (path, _) = source.Resolve(WowRoots);
            if (!paths.Add(path) || !targets.Add(source.CharacterId))
                throw new InvalidDataException("Use one unique Details! file per character.");
        }
    }

    void ValidateCacheRefresh()
    {
        if (CacheRefreshMinutes < 1)
            throw new InvalidDataException("Use a cache refresh interval of at least one minute.");
        if (CacheRefreshInputs is null || !CacheRefreshInputs.Keys.All(GeneratedCaches.Supports))
            throw new InvalidDataException("Use known cache names for refresh inputs.");
        if (PlayCharacter is null) return;
        if (string.IsNullOrWhiteSpace(PlayCharacter) || PlayCharacter.Length > MaxPlayCharacterLength || PlayCharacter.Any(char.IsControl))
            throw new InvalidDataException($"Use a playCharacter name of at most {MaxPlayCharacterLength} characters without control characters.");
        // Two writers would otherwise replace each other's file.
        if (CacheRefreshInputs.Any(input => input.Value is not null && PlayCaches.Writes(input.Key)))
            throw new InvalidDataException("Remove goals, targets, tooltip-prices, farm-pace and level-splits from cacheRefreshInputs, or remove playCharacter.");
    }

    static bool ValidAuctionatorSources(AuctionatorSource[]? sources, int rootCount) =>
        sources is { Length: <= 16 } && sources.All(source => source is not null && source.IsConfigured(rootCount)) &&
        sources.Select(source => source.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == sources.Length;

    internal int SourceCount => Sources.Length + AuctionatorSources.Length + BossStatsSources.Length + DetailsSources.Length;

    internal Uri LocalEndpoint() => AppUrl is { IsAbsoluteUri: true, Scheme: "http" or "https", AbsolutePath: "/", Query.Length: 0, Fragment.Length: 0, UserInfo.Length: 0 } &&
        AppUrl.Host is "127.0.0.1" or "[::1]" && WorkspaceId != Guid.Empty
        ? AppUrl : throw new InvalidDataException("Pair with a loopback IP at the root of the local app and specify a workspace id.");

    internal string AddonsInstallPath()
    {
        if (AddonsInstall is not { } install || install.Root < 0 || install.Root >= WowRoots.Length || install.Path is null)
            throw new InvalidDataException("Approve a WoW install folder with addonsInstall before scanning addons.");
        var root = WowRoots[install.Root];
        if (install.Path.Length == 0)
        {
            LocalFiles.VerifyNoLinks(root);
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        }
        return LocalFiles.Confined(root, install.Path.Replace('\\', '/'));
    }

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

/// <summary>An install folder the user approved: a relative path below one configured WoW root. An empty path is the root itself.</summary>
internal sealed record ApprovedFolder(int Root, string Path);

internal sealed class ReadableCleanupCredentialConfig() : IOException(
    "Connector cleanup key refused: restrict connector.json to your user (for example, chmod 600) and rotate the key if it was exposed.");
