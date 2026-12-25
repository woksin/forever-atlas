using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Connector;

/// <summary>The scope an in-memory document must have been made for.</summary>
/// <param name="WorkspaceId">The workspace the document must belong to.</param>
/// <param name="CharacterKey">The character the document must belong to.</param>
/// <param name="Market">The market the document must name, or null to take it from the document. A writer with a fixed market still requires that one.</param>
internal sealed record ExpectedScope(Guid WorkspaceId, string CharacterKey, string? Market = null);

internal sealed record GeneratedAddonFile(string OutputPath, string TableName, string ManifestError, string DocumentError)
{
    const int MaxJsonBytes = 256 * 1024;
    static readonly JsonSerializerOptions _json = new(ConnectorSettings.Json) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    internal async Task<bool> Write<TDocument>(ConnectorSettings settings, string? sourceRoot, string input,
        Func<TDocument?, long, bool> isValid, Func<TDocument, string> render, CancellationToken cancellationToken) where TDocument : class
    {
        if (sourceRoot is null || ConfinedAddonDirectory(settings) is not { } addon)
            throw new InvalidDataException("Configure a JSON input root and your ForeverAtlas addon directory.");
        await RequireDeclaration(addon, cancellationToken);
        var json = await LocalFiles.Read(LocalFiles.Confined(sourceRoot, input), MaxJsonBytes, cancellationToken);
        return await Install(addon, json, isValid, render, cancellationToken);
    }

    internal async Task<bool> Write<TDocument>(ConnectorSettings settings, ReadOnlyMemory<byte> json, ExpectedScope expected,
        Func<TDocument?, Predicate<RecommendationScope?>, long, bool> isValid, Func<TDocument, string> render, CancellationToken cancellationToken) where TDocument : class
    {
        if (ConfinedAddonDirectory(settings) is not { } addon)
            throw new InvalidDataException("Configure your ForeverAtlas addon directory.");
        await RequireDeclaration(addon, cancellationToken);
        if (json.Length > MaxJsonBytes) throw new InvalidDataException("The document exceeds the supported size.");
        return await Install<TDocument>(addon, json,
            (document, now) => isValid(document, scope => MatchesScope(scope, settings.WorkspaceId, expected), now), render, cancellationToken);
    }

    async Task RequireDeclaration(string addon, CancellationToken cancellationToken)
    {
        var toc = LocalFiles.Confined(addon, "ForeverAtlas.toc");
        var manifest = LocalFiles.Utf8.GetString(await LocalFiles.Read(toc, 64 * 1024, cancellationToken));
        if (!manifest.Split('\n').Any(line => line.Trim().Replace('\\', '/') == OutputPath))
            throw new InvalidDataException(ManifestError);
    }

    async Task<bool> Install<TDocument>(string addon, ReadOnlyMemory<byte> json,
        Func<TDocument?, long, bool> isValid, Func<TDocument, string> render, CancellationToken cancellationToken) where TDocument : class
    {
        var document = JsonSerializer.Deserialize<TDocument>(json.Span, _json);
        if (!isValid(document, DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
            throw new InvalidDataException(DocumentError);
        var output = LocalFiles.Confined(addon, OutputPath);
        var content = render(document!);
        if (await HasSameContent(output, content, cancellationToken)) return false;
        await LocalFiles.Replace(output, content, cancellationToken);
        return true;
    }

    static async Task<bool> HasSameContent(string path, string content, CancellationToken cancellationToken)
    {
        try
        {
            await using var file = LocalFiles.OpenRead(path);
            var length = LocalFiles.Utf8.GetByteCount(content);
            if (file.Length != length) return false;
            var existing = await LocalFiles.Read(file, length, cancellationToken);
            return SHA256.HashData(existing).SequenceEqual(SHA256.HashData(LocalFiles.Utf8.GetBytes(content)));
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return false; }
    }

    internal static bool IsCurrent(int schema, long generatedAt, long expiresAt, long now) =>
        schema == 1 && HasCurrentTimestamps(generatedAt, expiresAt, now);

    internal static bool HasCurrentTimestamps(long generatedAt, long expiresAt, long now) =>
        generatedAt > 0 && generatedAt <= now && expiresAt > now && expiresAt <= generatedAt + 7 * 86400;

    internal static bool MatchesScope(RecommendationScope? scope, Guid workspaceId, RecommendationScope? configured) =>
        scope is { WorkspaceId: var workspace, AccountAlias.Length: > 0 and <= 120,
            CharacterKey.Length: > 0 and <= 120, Market.Length: > 0 and <= 120, Build.Length: > 0 and <= 40 } &&
        workspace != Guid.Empty && workspace == workspaceId && scope == configured;

    // Only the app knows the account alias and build, and a market left out here. They must still be present and within the limits.
    static bool MatchesScope(RecommendationScope? scope, Guid workspaceId, ExpectedScope expected) =>
        scope is not null && MatchesScope(scope, workspaceId, scope with
        {
            WorkspaceId = expected.WorkspaceId,
            CharacterKey = expected.CharacterKey,
            Market = expected.Market ?? scope.Market
        });

    internal StringBuilder OpenTable(long generatedAt, long expiresAt, int schema = 1) =>
        new(FormattableString.Invariant($"{TableName} = {{ schema = {schema}, generatedAt = {generatedAt}, expiresAt = {expiresAt},\n"));

    internal StringBuilder OpenTable(long generatedAt, long expiresAt, RecommendationScope scope, int schema = 1) =>
        AppendScope(OpenTable(generatedAt, expiresAt, schema), scope).Append("items = {\n");

    internal static StringBuilder AppendScope(StringBuilder lua, RecommendationScope scope) =>
        lua.Append("  scope = { workspaceId = ").Append(Literal(scope.WorkspaceId.ToString("D")))
            .Append(", accountAlias = ").Append(Literal(scope.AccountAlias))
            .Append(", characterKey = ").Append(Literal(scope.CharacterKey))
            .Append(", market = ").Append(Literal(scope.Market)).Append(", build = ").Append(Literal(scope.Build)).Append(" }, ");

    internal static bool Plain(string? value, int limit)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > limit) return false;
        foreach (var rune in value.EnumerateRunes())
        {
            if (rune.Value == '|' || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
                return false;
        }
        return true;
    }

    internal static string? ConfinedAddonDirectory(ConnectorSettings settings)
    {
        if (settings.AddonDirectory is not { } addon || !Path.IsPathFullyQualified(addon))
            return null;

        var directory = new DirectoryInfo(Path.TrimEndingDirectorySeparator(Path.GetFullPath(addon)));
        if (directory is not { Name: "ForeverAtlas", Parent.Parent.Parent: { Name: var flavor, Parent: not null } })
            return null;

        var relative = Path.Combine(flavor, "Interface", "AddOns", "ForeverAtlas");
        var root = settings.WowRoots.FirstOrDefault(candidate =>
            LocalFiles.PathComparer.Equals(directory.FullName, Path.GetFullPath(relative, candidate)));
        return root is null ? null : LocalFiles.Confined(root, relative);
    }

    internal static string Literal(string value)
    {
        var escaped = new StringBuilder("\"");
        foreach (var octet in LocalFiles.Utf8.GetBytes(value))
        {
            if (octet is (byte)'"' or (byte)'\\') escaped.Append('\\').Append((char)octet);
            else if (octet is < 32 or >= 127) escaped.Append(FormattableString.Invariant($"\\{octet:D3}"));
            else escaped.Append((char)octet);
        }
        return escaped.Append('"').ToString();
    }
}
