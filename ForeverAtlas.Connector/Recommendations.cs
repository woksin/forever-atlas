using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Connector;

internal sealed record RecommendationDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, RecommendationItem[] Items);
internal sealed record RecommendationScope(Guid WorkspaceId, string AccountAlias, string CharacterKey, string Market, string Build);
internal sealed record RecommendationItem(int ItemId, string Title, string? Note, long? Copper, string? ReasonCode);

internal static class Recommendations
{
    static readonly JsonSerializerOptions Json = new(ConnectorSettings.Json) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    internal static async Task Write(ConnectorSettings settings, string input, CancellationToken cancellationToken)
    {
        if (settings.RecommendationsInputRoot is not { } sourceRoot || ConfinedAddonDirectory(settings) is not { } addon)
            throw new InvalidDataException("Configure a JSON input root and your ForeverAtlas addon directory.");
        var toc = LocalFiles.Confined(addon, "ForeverAtlas.toc");
        var manifest = LocalFiles.Utf8.GetString(await LocalFiles.Read(toc, 64 * 1024, cancellationToken));
        if (!manifest.Split('\n').Any(line => line.Trim().Replace('\\', '/') == "Generated/Recommendations.lua"))
            throw new InvalidDataException("The Forever Atlas manifest does not declare the generated recommendations file.");
        var document = JsonSerializer.Deserialize<RecommendationDocument>(
            await LocalFiles.Read(LocalFiles.Confined(sourceRoot, input), 256 * 1024, cancellationToken), Json);
        if (!IsValid(document, settings, DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
            throw new InvalidDataException("Use a current schema-1 document matching the configured recommendation scope and limits.");
        await LocalFiles.Replace(LocalFiles.Confined(addon, "Generated/Recommendations.lua"), Render(document!), cancellationToken);
    }

    static string? ConfinedAddonDirectory(ConnectorSettings settings)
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

    static bool IsValid(RecommendationDocument? document, ConnectorSettings settings, long now) =>
        document is { Schema: 1, Items.Length: <= 200 } && document.GeneratedAt > 0 && document.GeneratedAt <= now &&
        document.ExpiresAt > now && document.ExpiresAt <= document.GeneratedAt + 7 * 86400 &&
        document.Scope is { WorkspaceId: var workspace, AccountAlias.Length: > 0 and <= 120,
            CharacterKey.Length: > 0 and <= 120, Market.Length: > 0 and <= 120, Build.Length: > 0 and <= 40 } &&
        workspace != Guid.Empty && workspace == settings.WorkspaceId && document.Scope == settings.RecommendationsScope &&
        document.Items.All(ValidItem);

    static bool ValidItem(RecommendationItem item) => item is { ItemId: > 0, Title.Length: > 0 and <= 180 } &&
        item.Note?.Length is null or <= 600 && item.Copper is null or >= 0 and <= 9007199254740991 &&
        (item.ReasonCode is null || (item.ReasonCode.Length is > 0 and <= 32 &&
            item.ReasonCode.All(value => char.IsAsciiLetterOrDigit(value) || value is '-' or '_')));

    static string Render(RecommendationDocument document)
    {
        var scope = document.Scope;
        var lua = new StringBuilder(FormattableString.Invariant($"ForeverAtlasRecommendations = {{ schema = 1, generatedAt = {document.GeneratedAt}, expiresAt = {document.ExpiresAt},\n"));
        lua.Append("  scope = { workspaceId = ").Append(Literal(scope.WorkspaceId.ToString("D")))
            .Append(", accountAlias = ").Append(Literal(scope.AccountAlias))
            .Append(", characterKey = ").Append(Literal(scope.CharacterKey))
            .Append(", market = ").Append(Literal(scope.Market)).Append(", build = ").Append(Literal(scope.Build)).Append(" }, items = {\n");
        foreach (var item in document.Items)
        {
            lua.Append(FormattableString.Invariant($"  {{ itemId = {item.ItemId}, title = {Literal(item.Title)}"));
            if (item.Note is not null) lua.Append(", note = ").Append(Literal(item.Note));
            if (item.Copper is { } copper) lua.Append(FormattableString.Invariant($", copper = {copper}"));
            if (item.ReasonCode is not null) lua.Append(", reasonCode = ").Append(Literal(item.ReasonCode));
            lua.Append(" },\n");
        }
        return lua.Append("} }\n").ToString();
    }

    static string Literal(string value)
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
